using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using PcStore.Bench;
using PcStore.Interaction;
using PcStore.Parts;
using PcStore.Player;
using PcStore.Shop;
using PcStoreModMenu.AutoCheckout;
using PcStoreModMenu.Ui;
using UnityEngine;

namespace PcStoreModMenu.AutoScrew
{
    public sealed class AutoScrewFeature : IModFeature
    {
        private const string Section = "AutoScrew";

        // A request the room owner drops or refuses is retried after this long, so refusals never spam.
        private const float RetrySeconds = 5f;

        private readonly ConfigEntry<bool> screwIn;
        private readonly ConfigEntry<bool> unscrew;
        private readonly List<SlotInfo> slots = new List<SlotInfo>();
        private readonly Dictionary<int, Request> awaiting = new Dictionary<int, Request>();

        private readonly AccessTools.FieldRef<PlayerController, BenchInteractor> benchOf;
        private readonly AccessTools.FieldRef<BenchInteractor, PcAssembly> assemblyOf;
        private readonly AccessTools.FieldRef<BenchInteractor, BenchMode> modeOf;
        private readonly AccessTools.FieldRef<BenchInteractor, int> focusOf;
        private readonly AccessTools.FieldRef<BenchInteractor, bool> holdingOf;
        private readonly AccessTools.FieldRef<BenchInteractor, BenchInventory> inventoryOf;
        private readonly bool ready;

        private ActionGate gate = new ActionGate(RetrySeconds);
        private PcAssembly lastAssembly;
        private int screwsTurned;

        public AutoScrewFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Turn screws and standoffs at the PC bench for you.");
            screwIn = config.Bind(
                Section,
                "ScrewIn",
                true,
                "Install mode: screw parts and motherboard standoffs in."
            );
            unscrew = config.Bind(Section, "Unscrew", true, "Remove mode: unscrew the part you select.");

            try
            {
                benchOf = AccessTools.FieldRefAccess<PlayerController, BenchInteractor>("benchInteractor");
                assemblyOf = AccessTools.FieldRefAccess<BenchInteractor, PcAssembly>("assembly");
                modeOf = AccessTools.FieldRefAccess<BenchInteractor, BenchMode>("mode");
                focusOf = AccessTools.FieldRefAccess<BenchInteractor, int>("focusSlotId");
                holdingOf = AccessTools.FieldRefAccess<BenchInteractor, bool>("holding");
                inventoryOf = AccessTools.FieldRefAccess<BenchInteractor, BenchInventory>("inventory");
                ready = true;
            }
            catch (Exception e)
            {
                ModMenuPlugin.Log.LogWarning("Auto Screw: the game's bench code changed; it is off: " + e);
            }
        }

        public string Title => "Auto Screw";

        public string Description => "Turn screws and motherboard standoffs at the PC bench for you.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            if (!ready) return;

            var career = StoreCareer.Instance;
            var player = career != null ? career.LocalPlayer : null;
            if (player == null || !player.InBenchMode) return;

            var bench = benchOf(player);
            if (bench == null || holdingOf(bench)) return;

            var assembly = assemblyOf(bench);
            if (assembly == null || !assembly.IsDocumentReady || assembly.Runner == null) return;

            Track(assembly);

            BenchMode mode = modeOf(bench);
            if (mode == BenchMode.Install && screwIn.Value)
            {
                ScrewIn(assembly, inventoryOf(bench));
            }
            else if (mode == BenchMode.Remove && unscrew.Value)
            {
                Unscrew(assembly, focusOf(bench));
            }
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("At the PC bench");
            sheet.Toggle("Screw parts and standoffs in", () => screwIn.Value, value => screwIn.Value = value);
            sheet.Toggle("Unscrew the selected part", () => unscrew.Value, value => unscrew.Value = value);
            sheet.Info("Screws turned", () => screwsTurned.ToString());
            sheet.Hint("Auto screw status", StatusText, 150f);
        }

        private string StatusText()
        {
            if (!ready) return "Unavailable: the game's bench code changed. See the BepInEx log.";

            return "Install mode: installed parts get their screws, and holding a motherboard fits its standoffs "
                + "(a different model first takes the old standoffs out). Remove mode: the part you select loses "
                + "its screws; Remove mode selects a lone closed side panel by itself, so it opens at once. "
                + "Standoffs are never removed in Remove mode.";
        }

        private void ScrewIn(PcAssembly assembly, BenchInventory inventory)
        {
            var board = HeldMotherboard(assembly, inventory);

            // A request handled on this machine (host or solo) bumps the document version at once, and the next
            // read of Slots recomposes the very list being walked.
            slots.Clear();
            slots.AddRange(assembly.Slots);
            foreach (var slot in slots)
            {
                if (assembly.GetInstalledPartId(slot.Id) != 0)
                {
                    int fitted = assembly.GetFastenerMask(slot.Id);
                    foreach (int index in FastenerMask.Missing(slot.FullPostFastenerMask, fitted))
                    {
                        Send(assembly, slot.Id, index, FastenerPhase.PostInstall, true);
                    }

                    continue;
                }

                bool standoffSlot = slot.Category == PartCategory.Motherboard && slot.PreFastenerCount > 0;
                if (board == null || !standoffSlot) continue;

                PrepareStandoffs(assembly, slot, board);
            }
        }

        // The case's standoffs follow one motherboard model. Holding another model, the game only switches the
        // layout once no standoff is left, so the old ones come out first; the new ones go in after the switch.
        private void PrepareStandoffs(PcAssembly assembly, SlotInfo slot, MotherboardDefinition board)
        {
            if (assembly.MountingBoardPartId == board.partId)
            {
                int fitted = assembly.GetPreFastenerMask(slot.Id);
                foreach (int index in FastenerMask.Missing(slot.FullPreFastenerMask, fitted))
                {
                    Send(assembly, slot.Id, index, FastenerPhase.PreInstall, true);
                }

                return;
            }

            if (!LayoutCanSwitch(assembly, slot, board)) return;

            for (int index = 0; index < slot.PreFastenerCount; index++)
            {
                if (assembly.GetFastenerProgress(slot.Id, index, FastenerPhase.PreInstall) > 0f)
                {
                    Send(assembly, slot.Id, index, FastenerPhase.PreInstall, false);
                }
            }
        }

        private void Unscrew(PcAssembly assembly, int focusSlotId)
        {
            if (focusSlotId < 0 || !assembly.TryGetSlot(focusSlotId, out var slot)) return;
            if (assembly.GetInstalledPartId(slot.Id) == 0) return;

            for (int index = 0; index < slot.PostFastenerCount; index++)
            {
                if (assembly.GetFastenerProgress(slot.Id, index, FastenerPhase.PostInstall) > 0f)
                {
                    Send(assembly, slot.Id, index, FastenerPhase.PostInstall, false);
                }
            }
        }

        // The game's own conditions for switching the layout (ValidateMountingBoard), apart from the standoffs
        // still in: otherwise the old standoffs would come out and nothing would replace them.
        private static bool LayoutCanSwitch(PcAssembly assembly, SlotInfo slot, MotherboardDefinition board)
        {
            if (board.visualPrefab == null || board.mountingHoles == null) return false;
            if (board.mountingHoles.Length < 1 || board.mountingHoles.Length > 16) return false;
            if (!ReleaseRules.AllowsPart(assembly.WorkshopLedger, board)) return false;

            return FitRules.CheckFit(board, in slot, assembly, out _);
        }

        private static MotherboardDefinition HeldMotherboard(PcAssembly assembly, BenchInventory inventory)
        {
            if (inventory == null || !inventory.TryGetSelected(out var item)) return null;
            if (item.IsTool || item.IsPanel || assembly.Catalog == null) return null;

            return assembly.Catalog.GetOrNull(item.PartId) as MotherboardDefinition;
        }

        // Per-machine state; also counts the screws whose requests have actually landed.
        private void Track(PcAssembly assembly)
        {
            if (assembly != lastAssembly)
            {
                lastAssembly = assembly;
                gate = new ActionGate(RetrySeconds);
                awaiting.Clear();
                return;
            }

            List<int> landed = null;
            foreach (var pair in awaiting)
            {
                var request = pair.Value;
                float progress = assembly.GetFastenerProgress(request.SlotId, request.Index, request.Phase);
                bool done = request.Fitted ? progress >= 1f : progress <= 0f;
                if (!done) continue;

                landed = landed ?? new List<int>();
                landed.Add(pair.Key);
            }

            if (landed == null) return;

            foreach (int key in landed)
            {
                awaiting.Remove(key);
                screwsTurned++;
            }
        }

        private void Send(PcAssembly assembly, int slotId, int index, FastenerPhase phase, bool fitted)
        {
            int key = (slotId << 6) | ((int)phase << 5) | index;

            // The slot's own mask, not the machine's version: another change replicating first must not let the
            // same screw be sent twice, which the room owner would refuse with red text.
            int state = phase == FastenerPhase.PreInstall
                ? assembly.GetPreFastenerMask(slotId)
                : assembly.GetFastenerMask(slotId);
            float now = Time.unscaledTime;
            if (!gate.CanAct(key, state, now)) return;
            var me = assembly.Runner.LocalPlayer;
            if (!assembly.ValidateFastener(slotId, index, phase, fitted, me, out _)) return;

            gate.Sent(key, state, now);
            awaiting[key] = new Request(slotId, index, phase, fitted);
            assembly.RequestSetFastener(slotId, index, phase, fitted);
        }

        private readonly struct Request
        {
            public Request(int slotId, int index, FastenerPhase phase, bool fitted)
            {
                SlotId = slotId;
                Index = index;
                Phase = phase;
                Fitted = fitted;
            }

            public int SlotId { get; }

            public int Index { get; }

            public FastenerPhase Phase { get; }

            public bool Fitted { get; }
        }
    }
}

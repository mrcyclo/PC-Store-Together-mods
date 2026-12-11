using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Fusion;
using PcStore.Economy;
using PcStore.World;
using PcStoreModMenu.Ui;
using UnityEngine;

namespace PcStoreModMenu.AutoCheckout
{
    public sealed class AutoCheckoutFeature : IModFeature
    {
        private const string Section = "AutoCheckout";
        private const float WaitSeconds = 2f;

        // Giving change waits for the register's change count to move, not for Version, so a slow client never
        // sends a second piece for the same amount. The long timeout only unsticks a request the host dropped.
        private const float ChangeWaitSeconds = 10f;

        private readonly ConfigEntry<bool> autoAccept;
        private readonly ConfigEntry<bool> autoCash;
        private readonly ConfigEntry<bool> autoCard;
        private readonly ActionGate gate = new ActionGate(WaitSeconds);
        private readonly ActionGate changeGate = new ActionGate(ChangeWaitSeconds);
        private readonly HashSet<int> actedOn = new HashSet<int>();
        private readonly HashSet<int> accepted = new HashSet<int>();
        private readonly Dictionary<int, int> customerByRegister = new Dictionary<int, int>();
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Dictionary<CheckoutRegister, Action<string>> listening =
            new Dictionary<CheckoutRegister, Action<string>>();

        private int salesFinished;
        private string lastRefusal;

        public AutoCheckoutFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Finish sales at your register after the last scan.");
            autoAccept = config.Bind(Section, "AutoAccept", true, "Press Cash or Card once every item is scanned.");
            autoCash = config.Bind(Section, "AutoCash", true, "Give change for cash payments and complete the sale.");
            autoCard = config.Bind(Section, "AutoCard", true, "Enter the card amount and complete the sale.");
        }

        public string Title => "Auto Checkout";

        public string Description => "Finish sales at your register after the last scan: choose cash or card, give change, enter the card amount.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            float now = Time.unscaledTime;
            foreach (var register in CheckoutRegister.All())
            {
                if (!TryGetLocal(register, out var local)) continue;

                int key = unchecked((int)register.Object.Id.Raw);
                TrackCustomer(register, key);
                if (!IsMine(register, local)) continue;

                Listen(register);
                CountFinished(register, key);

                // Read before acting: on the host a request applies at once and bumps Version.
                int version = register.Version;
                if (!gate.CanAct(key, version, now)) continue;

                if (Step(register, key, local, now))
                {
                    actedOn.Add(key);
                    lastRefusal = null;
                }

                gate.Sent(key, version, now);
            }
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("After the last scan");
            sheet.Toggle("Choose Cash or Card", () => autoAccept.Value, value => autoAccept.Value = value);
            sheet.Toggle("Give change for cash", () => autoCash.Value, value => autoCash.Value = value);
            sheet.Toggle("Enter the card amount", () => autoCard.Value, value => autoCard.Value = value);
            sheet.Hint("Auto checkout status", StatusText, 88f);
        }

        private string StatusText()
        {
            string status = "Works at the register you are serving, while you stand behind the counter. "
                + $"Sales finished this session: {salesFinished}.";

            if (lastRefusal != null)
            {
                status += "\nLast refusal: " + lastRefusal;
            }

            return status;
        }

        private static bool TryGetLocal(CheckoutRegister register, out PlayerRef local)
        {
            local = PlayerRef.None;
            if (register == null || !register.IsReady || register.Runner == null) return false;

            local = register.Runner.LocalPlayer;
            return local != PlayerRef.None;
        }

        // The cashier is the local player, or nobody yet (repair and custom PC customers, or after the game freed
        // the till because the player stepped away) while the local player stands behind this counter.
        private static bool IsMine(CheckoutRegister register, PlayerRef local)
        {
            if (!register.IsServing || register.StaffServing) return false;

            bool unclaimed = register.Cashier == PlayerRef.None && register.CanWorkSale(local);
            return register.Cashier == local || unclaimed;
        }

        // Per-sale state starts over when the register serves a different customer (or none).
        private void TrackCustomer(CheckoutRegister register, int key)
        {
            int customer = register.IsServing ? register.CustomerId : 0;
            if (customerByRegister.TryGetValue(key, out var known) && known == customer) return;

            customerByRegister[key] = customer;
            actedOn.Remove(key);
            accepted.Remove(key);
            changeGate.Forget(key);
            lastRefusal = null;
        }

        private void CountFinished(CheckoutRegister register, int key)
        {
            if (register.Phase != CheckoutPhase.Completing || !actedOn.Remove(key)) return;

            salesFinished++;
        }

        // Sends at most one request. Returns true when a request was sent.
        private bool Step(CheckoutRegister register, int key, PlayerRef local, float now)
        {
            switch (register.Phase)
            {
                case CheckoutPhase.AwaitingPayment when autoAccept.Value:
                    return Accept(register, key, local);
                case CheckoutPhase.CountingChange when autoCash.Value:
                    return GiveChange(register, key, local, now);
                case CheckoutPhase.CardEntry when autoCard.Value:
                    return EnterCard(register, local);
                default:
                    return false;
            }
        }

        // Once per customer: if the player backs out of the card terminal, the sale is theirs to finish.
        private bool Accept(CheckoutRegister register, int key, PlayerRef local)
        {
            if (accepted.Contains(key)) return false;
            if (!Allowed(register.ValidateAccept(local, out var reason), reason)) return false;

            register.RequestAcceptPayment();
            Sent(register, "pressed " + register.Payment);
            accepted.Add(key);
            return true;
        }

        private bool EnterCard(CheckoutRegister register, PlayerRef local)
        {
            int total = register.TotalCents;
            if (!Allowed(register.ValidateCardTotal(total, local, out var reason), reason)) return false;

            register.RequestCardTotal(total);
            Sent(register, $"entered card total {total}");
            return true;
        }

        private bool GiveChange(CheckoutRegister register, int key, PlayerRef local, float now)
        {
            int changeCount = register.ChangeCount;
            if (!changeGate.CanAct(key, changeCount, now)) return false;

            int remaining = register.ChangeOwedCents - register.ChangeGivenCents;
            if (remaining <= 0)
            {
                if (!Allowed(register.ValidateConfirmCash(local, out var confirmReason), confirmReason)) return false;

                register.RequestConfirmCash();
                Sent(register, "confirmed cash");
                return true;
            }

            LoadPieces(register);
            string refusal = null;

            bool CanGive(int denomination)
            {
                bool ok = register.ValidateGiveChange(denomination, local, out var reason);
                if (!ok && refusal == null)
                {
                    refusal = reason;
                }

                return ok;
            }

            int id = ChangePlanner.NextPiece(remaining, pieces, CanGive);

            if (id == 0)
            {
                Refused(
                    refusal != null
                        ? CheckoutRegister.ReasonText(refusal)
                        : "No note or coin fits the change owed."
                );
                return false;
            }

            changeGate.Sent(key, changeCount, now);
            register.RequestGiveChange(id);
            Sent(register, $"gave change piece {id} ({remaining} still owed)");
            return true;
        }

        private bool Allowed(bool valid, string reason)
        {
            if (!valid)
            {
                Refused(CheckoutRegister.ReasonText(reason));
            }

            return valid;
        }

        private void Refused(string text)
        {
            if (text == lastRefusal) return;

            lastRefusal = text;
            ModMenuPlugin.Log.LogInfo("Auto Checkout: refused locally: " + text);
        }

        private static void Sent(CheckoutRegister register, string request)
        {
            string side = register.HasStateAuthority ? "applied here" : "sent to the room owner";
            ModMenuPlugin.Log.LogInfo(
                $"Auto Checkout: {request} ({side}; phase {register.Phase}, version {register.Version})"
            );
        }

        // Rejections from the room owner arrive as this event on the requesting player's machine.
        private void Listen(CheckoutRegister register)
        {
            if (listening.ContainsKey(register)) return;

            void OnRejected(string text)
            {
                lastRefusal = text;
                ModMenuPlugin.Log.LogInfo($"Auto Checkout: register rejected a request in phase {register.Phase}: {text}");
            }

            listening[register] = OnRejected;
            register.Rejected += OnRejected;
        }

        private void LoadPieces(CheckoutRegister register)
        {
            pieces.Clear();
            var currency = register.Currency;
            if (currency == null || currency.Denominations == null) return;

            foreach (var denomination in currency.Denominations)
            {
                if (denomination != null && denomination.valueCents > 0)
                {
                    pieces.Add(new Piece(denomination.denominationId, denomination.valueCents));
                }
            }
        }
    }
}

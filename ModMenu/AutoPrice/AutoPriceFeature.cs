using System.Collections.Generic;
using BepInEx.Configuration;
using PcStore.Localization;
using PcStore.Parts;
using PcStore.Shop;
using PcStore.World;
using UnityEngine;

namespace PcStoreModMenu.AutoPrice
{
    public sealed class AutoPriceFeature : IModFeature
    {
        private const string Section = "AutoPrice";
        private const float ScanIntervalSeconds = 1f;
        private const float PendingTimeoutSeconds = 5f;
        private const int MarkupStep = 5;
        private const int PreviewBaseCents = 12000;
        private const string PriceListFull = "price.full";

        private readonly ConfigEntry<int> markupPercent;
        private readonly ConfigEntry<bool> roundUp;
        private readonly PendingRequests pending = new PendingRequests(PendingTimeoutSeconds);
        private readonly List<PartDefinition> onShelves = new List<PartDefinition>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly Dictionary<int, int> slots = new Dictionary<int, int>();

        private ShopProgress shop;
        private float nextScan;
        private bool paused;
        private string markupText;
        private int unpricedCount;
        private string lastReason;
        private string lastApply;

        public AutoPriceFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true, "Price unpriced products on shelves automatically.");
            markupPercent = config.Bind(
                Section,
                "MarkupPercent",
                0,
                new ConfigDescription(
                    "Percent added to the market price.",
                    new AcceptableValueRange<int>(PriceRule.MinMarkup, PriceRule.MaxMarkup)
                )
            );
            roundUp = config.Bind(Section, "RoundUp", false, "Round prices up to a whole dollar.");

            markupText = markupPercent.Value.ToString();
            markupPercent.SettingChanged += (sender, args) => Unpause();
            roundUp.SettingChanged += (sender, args) => Unpause();
        }

        public string Title => "Auto Price";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            float now = Time.unscaledTime;
            if (now < nextScan) return;

            nextScan = now + ScanIntervalSeconds;
            if (!TryGetShop()) return;

            CollectOnShelves();
            pending.Resolve(shop.HasCustomPrice);
            unpricedCount = 0;
            foreach (var product in onShelves)
            {
                if (!shop.HasCustomPrice(product.partId))
                {
                    unpricedCount++;
                }
            }

            if (paused) return;

            foreach (var product in onShelves)
            {
                if (shop.HasCustomPrice(product.partId) || pending.IsPending(product.partId, now)) continue;

                TryRequest(product, now);
                if (paused) return;
            }
        }

        public void DrawSettings()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Markup %", GUILayout.Width(80f));
            if (GUILayout.Button("-" + MarkupStep, GUILayout.Width(40f)))
            {
                SetMarkup(markupPercent.Value - MarkupStep);
            }

            string typed = GUILayout.TextField(markupText, 5, GUILayout.Width(60f));
            if (typed != markupText)
            {
                markupText = typed;
                if (int.TryParse(typed, out var value))
                {
                    markupPercent.Value = Mathf.Clamp(value, PriceRule.MinMarkup, PriceRule.MaxMarkup);
                }
            }

            if (GUILayout.Button("+" + MarkupStep, GUILayout.Width(40f)))
            {
                SetMarkup(markupPercent.Value + MarkupStep);
            }

            GUILayout.EndHorizontal();

            roundUp.Value = GUILayout.Toggle(roundUp.Value, " Round up to a whole dollar");

            int example = PriceRule.Compute(PreviewBaseCents, markupPercent.Value, roundUp.Value);
            GUILayout.Label($"Example: {CommerceText.Money(PreviewBaseCents)} -> {CommerceText.Money(example)}");

            if (GUILayout.Button("Apply to all products on shelves"))
            {
                ApplyToAll();
            }

            GUILayout.Label(StatusText());
        }

        private void SetMarkup(int value)
        {
            markupPercent.Value = Mathf.Clamp(value, PriceRule.MinMarkup, PriceRule.MaxMarkup);
            markupText = markupPercent.Value.ToString();
        }

        private string StatusText()
        {
            if (shop == null) return "Waiting for the shop to load.";

            string status = $"On shelves: {onShelves.Count} products, {unpricedCount} without a price.";
            if (lastApply != null)
            {
                status += "\n" + lastApply;
            }

            if (paused)
            {
                status += "\nPaused: the shop's price list is full. Change a setting or press Apply to retry.";
            }
            else if (lastReason != null)
            {
                status += "\nLast refusal: " + lastReason;
            }

            return status;
        }

        private void ApplyToAll()
        {
            if (!TryGetShop()) return;

            Unpause();
            CollectOnShelves();
            float now = Time.unscaledTime;
            int sent = 0;
            foreach (var product in onShelves)
            {
                int cents = RulePrice(product);
                if (shop.TryGetPrice(product.partId, out var current) && current == cents) continue;
                if (TryRequest(product, now))
                {
                    sent++;
                }

                if (paused) break;
            }

            lastApply = $"Apply: {sent} prices changed.";
        }

        // Returns true when a request was sent. A full price list sets paused so callers stop this round.
        private bool TryRequest(PartDefinition product, float now)
        {
            int cents = RulePrice(product);
            if (!shop.ValidateSetPrice(product.partId, cents, out var reason))
            {
                lastReason = Loc.ResolvePriceMessage(reason);
                paused = reason == PriceListFull;
                pending.Mark(product.partId, now);
                return false;
            }

            shop.RequestSetPrice(product.partId, cents);
            pending.Mark(product.partId, now);
            return true;
        }

        private int RulePrice(PartDefinition product)
        {
            return PriceRule.Compute(product.basePrice, markupPercent.Value, roundUp.Value);
        }

        private void Unpause()
        {
            paused = false;
            lastReason = null;
        }

        private bool TryGetShop()
        {
            var career = StoreCareer.Instance;
            var current = career != null ? career.Shop : null;
            if (current != shop)
            {
                Attach(current);
            }

            return shop != null && shop.IsReady && shop.Seeded;
        }

        private void Attach(ShopProgress next)
        {
            if (shop != null)
            {
                shop.PurchaseRejected -= OnRejected;
            }

            shop = next;
            pending.Clear();
            onShelves.Clear();
            unpricedCount = 0;
            lastApply = null;
            Unpause();
            if (shop != null)
            {
                shop.PurchaseRejected += OnRejected;
            }
        }

        private void OnRejected(string message)
        {
            if (pending.Count > 0)
            {
                lastReason = message;
            }
        }

        private void CollectOnShelves()
        {
            onShelves.Clear();
            seen.Clear();
            var catalog = shop.Parts;
            if (catalog == null) return;

            foreach (var shelf in ShelfUnit.All())
            {
                if (shelf == null) continue;

                // Slot value packs (partId << 8) | unit count.
                shelf.ReadSlots(slots);
                foreach (var packed in slots.Values)
                {
                    int partId = packed >> 8;
                    if ((packed & 0xFF) == 0 || !seen.Add(partId)) continue;

                    var product = catalog.GetOrNull(partId);
                    if (product != null && product.IsSellable)
                    {
                        onShelves.Add(product);
                    }
                }
            }
        }
    }
}

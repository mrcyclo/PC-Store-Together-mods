using System.Collections.Generic;
using BepInEx.Configuration;
using PcStore.Localization;
using PcStore.Parts;
using PcStore.Shop;
using PcStore.World;
using PcStoreModMenu.Ui;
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
        private int unpricedCount;
        private string lastReason;
        private string lastApply;

        public AutoPriceFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Price unpriced products on shelves automatically.");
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

            Enabled.SettingChanged += (sender, args) => Unpause();
            markupPercent.SettingChanged += (sender, args) => Unpause();
            roundUp.SettingChanged += (sender, args) => Unpause();
        }

        public string Title => "Auto Price";

        public string Description => "Give products on your shelves a price automatically, using the same options as the price tag.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            float now = Time.unscaledTime;
            if (now < nextScan || !TryGetShop()) return;

            Scan(now);
            if (paused) return;

            foreach (var product in onShelves)
            {
                if (shop.HasCustomPrice(product.partId) || pending.IsPending(product.partId, now)) continue;

                TryRequest(product, now);
                if (paused) return;
            }
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("Pricing rule");
            sheet.Slider(
                "Markup over market price",
                PriceRule.MinMarkup,
                PriceRule.MaxMarkup,
                MarkupStep,
                () => markupPercent.Value,
                value => markupPercent.Value = value,
                value => (value > 0 ? "+" : "") + value + "%"
            );
            sheet.Toggle("Round up to a whole dollar", () => roundUp.Value, value => roundUp.Value = value);
            sheet.Info("Example", ExampleText);

            sheet.Heading("Products on shelves");
            sheet.ActionRow("Apply", ShelfText, "Apply to all", ApplyToAll);
            sheet.Hint("Auto price status", StatusText, 88f);
        }

        private string ExampleText()
        {
            int example = PriceRule.Compute(PreviewBaseCents, markupPercent.Value, roundUp.Value);
            return $"{CommerceText.Money(PreviewBaseCents)}  >  {CommerceText.Money(example)}";
        }

        private string ShelfText()
        {
            if (!ScanIfDue()) return "Waiting for the shop to load";

            return $"{onShelves.Count} products, {unpricedCount} without a price";
        }

        private string StatusText()
        {
            var lines = new List<string>
            {
                "New products get a price automatically. Apply to all also changes prices you set yourself.",
            };

            if (lastApply != null)
            {
                lines.Add(lastApply);
            }

            if (paused)
            {
                lines.Add("Paused: the shop's price list is full. Change a setting or press Apply to all to retry.");
            }
            else if (lastReason != null)
            {
                lines.Add("Last refusal: " + lastReason);
            }

            return string.Join("\n", lines);
        }

        private void ApplyToAll()
        {
            if (!ScanIfDue(force: true)) return;

            Unpause();
            float now = Time.unscaledTime;
            int sent = 0;
            int refused = 0;
            foreach (var product in onShelves)
            {
                int cents = RulePrice(product);
                if (shop.TryGetPrice(product.partId, out var current) && current == cents) continue;

                // Keep going when the list is full: products that already have a price can still change.
                if (TryRequest(product, now))
                {
                    sent++;
                }
                else
                {
                    refused++;
                }
            }

            lastApply = refused == 0
                ? $"Apply to all: {sent} prices changed."
                : $"Apply to all: {sent} prices changed, {refused} refused.";
        }

        // Returns true when a request was sent. A full price list sets paused so the automatic scan stops.
        // A refused product is not marked pending, so the next scan (one second later) checks it again.
        private bool TryRequest(PartDefinition product, float now)
        {
            int cents = RulePrice(product);
            if (!shop.ValidateSetPrice(product.partId, cents, out var reason))
            {
                lastReason = Loc.ResolvePriceMessage(reason);
                paused |= reason == PriceListFull;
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

        // Rescans the shelves at most once per interval. Returns false while the shop is not usable.
        private bool ScanIfDue(bool force = false)
        {
            if (!TryGetShop()) return false;

            float now = Time.unscaledTime;
            if (force || now >= nextScan)
            {
                Scan(now);
            }

            return true;
        }

        private void Scan(float now)
        {
            nextScan = now + ScanIntervalSeconds;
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
            nextScan = 0f;
            lastApply = null;
            Unpause();

            if (shop != null)
            {
                shop.PurchaseRejected += OnRejected;
            }
        }

        // The event is shared with stock orders and other purchases; only count it while a price request is fresh.
        private void OnRejected(string message)
        {
            pending.Resolve(shop.HasCustomPrice);
            if (!pending.AnyPending(Time.unscaledTime)) return;

            lastReason = message;
            paused |= message == Loc.ResolvePriceMessage(PriceListFull);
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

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
        private const float WaitSeconds = 1f;

        private readonly ConfigEntry<bool> autoAccept;
        private readonly ConfigEntry<bool> autoCash;
        private readonly ConfigEntry<bool> autoCard;
        private readonly ActionGate gate = new ActionGate(WaitSeconds);
        private readonly HashSet<int> actedOn = new HashSet<int>();
        private readonly List<Piece> pieces = new List<Piece>();

        private int salesFinished;
        private string lastRefusal;

        public AutoCheckoutFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true, "Finish sales at your register after the last scan.");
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
                if (!IsMine(register, out var local)) continue;

                int key = unchecked((int)register.Object.Id.Raw);
                CountFinished(register, key);
                if (!gate.CanAct(key, register.Version, now)) continue;

                if (Step(register, local))
                {
                    actedOn.Add(key);
                }

                gate.Sent(key, register.Version, now);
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

        private static bool IsMine(CheckoutRegister register, out PlayerRef local)
        {
            local = PlayerRef.None;
            if (register == null || !register.IsReady || register.Runner == null) return false;

            local = register.Runner.LocalPlayer;
            bool servedByMe = register.IsServing && !register.StaffServing && register.Cashier == local;
            return local != PlayerRef.None && servedByMe;
        }

        private void CountFinished(CheckoutRegister register, int key)
        {
            if (register.Phase != CheckoutPhase.Completing || !actedOn.Remove(key)) return;

            salesFinished++;
            lastRefusal = null;
        }

        // Sends at most one request. Returns true when a request was sent.
        private bool Step(CheckoutRegister register, PlayerRef local)
        {
            switch (register.Phase)
            {
                case CheckoutPhase.AwaitingPayment when autoAccept.Value:
                    return Accept(register, local);
                case CheckoutPhase.CountingChange when autoCash.Value:
                    return GiveChange(register, local);
                case CheckoutPhase.CardEntry when autoCard.Value:
                    return EnterCard(register, local);
                default:
                    return false;
            }
        }

        private bool Accept(CheckoutRegister register, PlayerRef local)
        {
            if (!Allowed(register.ValidateAccept(local, out var reason), reason)) return false;

            register.RequestAcceptPayment();
            return true;
        }

        private bool EnterCard(CheckoutRegister register, PlayerRef local)
        {
            int total = register.TotalCents;
            if (!Allowed(register.ValidateCardTotal(total, local, out var reason), reason)) return false;

            register.RequestCardTotal(total);
            return true;
        }

        private bool GiveChange(CheckoutRegister register, PlayerRef local)
        {
            int remaining = register.ChangeOwedCents - register.ChangeGivenCents;
            if (remaining <= 0)
            {
                if (!Allowed(register.ValidateConfirmCash(local, out var confirmReason), confirmReason)) return false;

                register.RequestConfirmCash();
                return true;
            }

            LoadPieces(register);
            string refusal = null;
            int id = ChangePlanner.NextPiece(remaining, pieces, denomination =>
            {
                bool ok = register.ValidateGiveChange(denomination, local, out var reason);
                if (!ok && refusal == null)
                {
                    refusal = reason;
                }

                return ok;
            });

            if (id == 0)
            {
                lastRefusal = refusal != null
                    ? CheckoutRegister.ReasonText(refusal)
                    : "No note or coin fits the change owed.";
                return false;
            }

            register.RequestGiveChange(id);
            return true;
        }

        private bool Allowed(bool valid, string reason)
        {
            if (!valid)
            {
                lastRefusal = CheckoutRegister.ReasonText(reason);
            }

            return valid;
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

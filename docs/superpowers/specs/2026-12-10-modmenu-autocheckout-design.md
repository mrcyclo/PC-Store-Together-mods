# Mod Menu: Auto Checkout - Design

## Intent
At the checkout counter the player scans each item, presses Cash or Card on the register screen, then
either counts out change note by note or types the total on the card terminal, and presses Complete.
Only scanning needs judgment; the rest is repetitive. Auto Checkout does everything after the last scan.

## Goals
- A new Mod Menu feature "Auto Checkout" (its own tab), off by default (switch it on in the menu), with three switches, all on by
  default:
  - **Choose Cash or Card** once every item is scanned (the step the user explicitly asked to automate).
  - **Give change** for cash payments, then complete the sale.
  - **Enter the card amount** for card payments, which completes the sale.
- Only registers where the local player is the cashier (`Cashier == Runner.LocalPlayer`, not staff-served).
- Works in co-op as host or client: every action uses the game's own public request methods, which validate
  locally and send an RPC to the host.
- Never gives more change than owed, so the shop never loses money to the mod.

## Non-goals
- Scanning items (the player still scans).
- Staff cashiers, other players' sales, repair and custom-PC payments are not special-cased: the game's
  validation decides; the mod reports refusals.
- Gamepad and translation (same as the rest of the menu).

## Anti-goals
- Overpaying change because a request was sent twice before the state replicated.
- Popping the game's red refusal toast every frame (the game shows one whenever a `Request*` fails
  validation).

## How the game works (decompiled `PcStore.World.CheckoutRegister`)
- `Phase`: `Idle`, `Scanning`, `AwaitingPayment` (all scanned), `CountingChange` (cash accepted),
  `CardEntry` (card accepted), `Completing`. `Payment` is `PaymentMethod.Cash` or `Card` (decided by the customer).
- `Cashier` is set by the first scan; `StaffServing` marks a staff-run sale; `Version` increments on every
  state change. All are networked; read them only when `IsReady`.
- Public validate + request pairs (validate first to avoid the toast that `Guard` raises on failure):
  - `ValidateAccept` / `RequestAcceptPayment()` -> `CountingChange` or `CardEntry`.
  - `ValidateGiveChange(denominationId)` / `RequestGiveChange(denominationId)` adds one note or coin.
    Refuses when the coin (100) or note (50) limit is reached or the till cannot fund it.
  - `ValidateConfirmCash` / `RequestConfirmCash()` completes when `ChangeGivenCents >= ChangeOwedCents`.
  - `ValidateCardTotal(cents)` / `RequestCardTotal(cents)` completes when cents equals `TotalCents`.
- Denominations: `Currency.Denominations` (`denominationId`, `valueCents`, `isCoin`).
- The game's own staff cashier (`MasterStaffStep`, host only) does the same steps: largest denomination that
  fits the remaining change and passes validation, one per step.
- Refusal text: `CheckoutRegister.ReasonText(reason)`.

## Approaches considered
1. **Poll registers and call the public request methods (chosen).** Same path as the player's own clicks,
   so it is validated by the host and works for clients.
2. **Reuse `MasterStaffStep` by marking the sale staff-served.** Host only, changes who the game thinks served
   the sale (staff stats, cashier claim), and bypasses player validation.
3. **Harmony patches on the register UI** (simulate button clicks). Ties the mod to UI internals that change
   more often than the request API.

## Design
- `AutoCheckoutFeature : IModFeature` in `ModMenu/AutoCheckout/`, config section `AutoCheckout`:
  `Enabled`, `AutoAccept`, `AutoCash`, `AutoCard` (all true).
- Each frame, for each `CheckoutRegister.All()` that is ready, serving, not staff-served and has
  `Cashier == Runner.LocalPlayer`, decide one action by phase:
  - `AwaitingPayment` + AutoAccept: accept.
  - `CountingChange` + AutoCash: remaining = owed - given; if 0 confirm, else give the next
    piece chosen by `ChangePlanner` (largest denomination <= remaining that passes `ValidateGiveChange`).
  - `CardEntry` + AutoCard: card total = `TotalCents`.
- One action in flight per register: after sending, wait until that register's `Version` changes or 1 second
  passes (unscaled), then decide again from fresh state. This is the guard against double change.
- A refused validation is not sent; its reason is shown in the menu and that register is skipped until its
  `Version` changes.
- Menu tab rows: the three switches and a status hint (last completed sale or last refusal).

## Left to the builder
- Exact menu wording. Status text English.

## Revision 1: review fixes (2026-12-10)
- The gate records `Version` read before acting (the host applies requests immediately), and waits up to
  2 seconds otherwise.
- Giving change waits for `ChangeCount` to move (10 second escape only for a dropped request) instead of
  `Version` or a short timeout, because the host does not check for overpaid change.
- Cash or Card is pressed at most once per customer, so backing out of the card terminal is respected.
- Registers with no cashier yet count as the player's when `CanWorkSale(local)` passes (repair and custom PC
  customers, or after the game frees the till when the player steps away).
- Per-sale state (accepted, counted, last refusal) resets when the register's customer changes.

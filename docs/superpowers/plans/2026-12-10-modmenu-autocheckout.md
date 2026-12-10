# Auto Checkout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Mod Menu feature that finishes a checkout after the last scan: presses Cash or Card, gives exact
change and completes, or enters the card total.

**Architecture:** `AutoCheckoutFeature` polls `CheckoutRegister.All()` each frame and, per register the local
player is cashier of, sends at most one game request (`RequestAcceptPayment`, `RequestGiveChange`,
`RequestConfirmCash`, `RequestCardTotal`) after validating it, then waits for the register's `Version` to
change. Change selection and the wait gate are pure classes with tests.

**Tech Stack:** as the existing ModMenu (C# netstandard2.1, BepInEx 5, uGUI through `SettingsSheet`, xUnit).

**Spec:** `docs/superpowers/specs/2026-12-10-modmenu-autocheckout-design.md`

## Global Constraints

- CLAUDE.md rules; commit prefix `ModMenu: `; no em dash; English UI text.
- Config section `AutoCheckout`: `Enabled`, `AutoAccept`, `AutoCash`, `AutoCard`, all default `true`.
- Act only on registers with `IsReady && IsServing && !StaffServing && Cashier == Runner.LocalPlayer`.
- Always call the matching `Validate*` first; never call a `Request*` whose validation fails.
- One request in flight per register; wait for `Version` to change or 1 s unscaled time.
- Never choose a denomination whose value exceeds the remaining change.

## Review Focus

1. Client in co-op: `Version` replicates later than the request; the gate must hold until it changes, so no
   second piece of change is sent for the same remaining amount (Task 1 tests the gate; Task 2 uses it).
2. Till cannot fund the next note but a smaller one fits: the planner tries smaller pieces before giving up
   (Task 1 test).
3. Change owed is 0 (customer paid exact cash): confirm immediately, give nothing.
4. The player walks away from behind the counter mid-sale: validation refuses with "stand behind"; the mod
   shows it and resumes when the player returns, without toast spam.
5. Register leaves the scene or the shop unloads: dictionary entries for destroyed registers must not throw.

---

### Task 1: Pure change planner and action gate

**Files:**
- Create: `ModMenu/AutoCheckout/ChangePlanner.cs`, `ModMenu/AutoCheckout/ActionGate.cs`
- Modify: `tests/ModMenu.Tests/ModMenu.Tests.csproj` (link both files)
- Create: `tests/ModMenu.Tests/ChangePlannerTests.cs`, `tests/ModMenu.Tests/ActionGateTests.cs`

**Interfaces:**
- Produces:
  - `internal readonly struct Piece { public Piece(int id, int valueCents); public int Id { get; } public int ValueCents { get; } }`
  - `internal static class ChangePlanner { public static int NextPiece(int remainingCents, IReadOnlyList<Piece> pieces, Func<int, bool> canGive); }`
    returns the id of the largest piece with value <= remaining for which `canGive(id)` is true, or 0 when
    none (also 0 when remaining <= 0). Ties on value keep catalog order.
  - `internal sealed class ActionGate { public ActionGate(float timeoutSeconds); public bool CanAct(int key, int version, float now); public void Sent(int key, int version, float now); public void Forget(int key); }`
    `CanAct` is true when nothing was sent for the key, or the version differs from the one recorded at send,
    or `now - sentAt >= timeout`.

- [ ] **Step 1: Write failing tests**

```csharp
var usd = new[] { new Piece(1, 1), new Piece(2, 5), new Piece(3, 25), new Piece(4, 100), new Piece(5, 500), new Piece(6, 2000) };
Assert.Equal(6, ChangePlanner.NextPiece(2600, usd, id => true));
Assert.Equal(5, ChangePlanner.NextPiece(1999, usd, id => true));
Assert.Equal(1, ChangePlanner.NextPiece(1, usd, id => true));
Assert.Equal(0, ChangePlanner.NextPiece(0, usd, id => true));
Assert.Equal(0, ChangePlanner.NextPiece(-5, usd, id => true));
Assert.Equal(5, ChangePlanner.NextPiece(2600, usd, id => id != 6));   // falls back to a smaller piece
Assert.Equal(0, ChangePlanner.NextPiece(2600, usd, id => false));
Assert.Equal(4, ChangePlanner.NextPiece(150, new[] { new Piece(6, 2000), new Piece(4, 100) }, id => true)); // unsorted input

var gate = new ActionGate(1f);
Assert.True(gate.CanAct(7, 10, 0f));
gate.Sent(7, 10, 0f);
Assert.False(gate.CanAct(7, 10, 0.5f));   // same version, waiting
Assert.True(gate.CanAct(7, 11, 0.5f));    // state changed
Assert.True(gate.CanAct(7, 10, 1f));      // timed out
Assert.True(gate.CanAct(8, 10, 0.5f));    // other register
gate.Forget(7);
Assert.True(gate.CanAct(7, 10, 0.5f));
```

- [ ] **Step 2: Run `dotnet test tests/ModMenu.Tests`; expect compile failure (types missing).**
- [ ] **Step 3: Implement both classes** (namespace `PcStoreModMenu.AutoCheckout`; no UnityEngine use).
- [ ] **Step 4: Run `dotnet test tests/ModMenu.Tests`; expect all pass.**
- [ ] **Step 5: Commit** `ModMenu: add change planner and action gate with tests`

### Task 2: Auto Checkout feature

**Files:**
- Create: `ModMenu/AutoCheckout/AutoCheckoutFeature.cs`
- Modify: `ModMenu/Plugin.cs` (register after Auto Price)

**Interfaces:**
- Consumes: `ChangePlanner`, `Piece`, `ActionGate` (Task 1); `IModFeature`, `SettingsSheet` (existing).
- Produces: `public sealed class AutoCheckoutFeature : IModFeature { public AutoCheckoutFeature(ConfigFile config); }`

Behavior:
- Title `Auto Checkout`; description `Finish sales at your register after the last scan: choose cash or card, give change, enter the card amount.`
- `Tick` (every frame): for each register passing the Global Constraints filter, key = `register.GetInstanceID()`,
  if `gate.CanAct(key, register.Version, now)` then `Step(register)`; a sent request calls `gate.Sent`.
- `Step` by `Phase`:
  - `AwaitingPayment` and AutoAccept: `ValidateAccept(local)` then `RequestAcceptPayment()`.
  - `CountingChange` and AutoCash: remaining = `ChangeOwedCents - ChangeGivenCents`; if <= 0,
    `ValidateConfirmCash` then `RequestConfirmCash()`; else build pieces from `Currency.Denominations`
    (skip null / non-positive), `id = ChangePlanner.NextPiece(remaining, pieces, d => register.ValidateGiveChange(d, local, out _))`;
    if `id != 0` `RequestGiveChange(id)`, else record a refusal from `ValidateGiveChange` of the smallest piece
    (or "No note or coin fits the change owed").
  - `CardEntry` and AutoCard: `ValidateCardTotal(TotalCents, local)` then `RequestCardTotal(TotalCents)`.
  - On a failed validation: store `CheckoutRegister.ReasonText(reason)` as the last refusal and call
    `gate.Sent(key, version, now)` so it is retried only when the register changes or after 1 s.
- Count completed sales: when a register this feature acted on moves to `Completing`, increment a counter and
  record the time (status "Sales finished this session: N").
- Settings rows: Toggle `Choose Cash or Card after the last scan` (AutoAccept), Toggle `Give change for cash`
  (AutoCash), Toggle `Enter the card amount` (AutoCard), Hint with the session count and last refusal.
- Skip null registers; a register destroyed between frames is just absent from `All()`.

- [ ] **Step 1: Implement and register.**
- [ ] **Step 2: Build with `ModMenu\build.bat`: 0 errors. `dotnet test tests/ModMenu.Tests` passes.**
- [ ] **Step 3: Commit** `ModMenu: add Auto Checkout feature`

### Task 3: Documentation

- Modify `ModMenu/README.md` (new "Auto Checkout" section: what it does after the last scan, the three
  switches, co-op note, never overpays change, stand behind the counter) and the root `README.md` row.
- Commit `ModMenu: document Auto Checkout`

### Task 4: Review

- Fresh reviewer on the whole range against this plan and spec, including the Review Focus; fix findings
  (Critical/Important always; Minor too, as the user asked for no known bugs before testing).

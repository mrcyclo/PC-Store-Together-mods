# Mod Menu with Auto Price Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new BepInEx mod `ModMenu` that opens an in-game menu with F1 and ships one feature, Auto Price,
which prices unpriced products on shelves automatically and can re-price everything on demand.

**Architecture:** The plugin creates one persistent `MenuHost` MonoBehaviour that handles input, player UI
capture, the IMGUI window and per-frame ticks of registered `IModFeature`s. Auto Price polls shelves once a
second and calls the game's own `ShopProgress.RequestSetPrice`, so co-op sync and validation stay the game's.
Price math and request de-duplication are pure classes with unit tests.

**Tech Stack:** C# (`netstandard2.1`), BepInEx 5 (`BaseUnityPlugin`, `ConfigFile`), Unity IMGUI,
Unity Input System, xUnit on `net10.0` for the pure classes.

**Spec:** `docs/superpowers/specs/2026-12-10-modmenu-autoprice-design.md`

## Global Constraints

- Repo rules in `CLAUDE.md` apply (C# style, no em dash, English, commit prefix `ModMenu: `).
- Assembly `PCStoreModMenu`, namespace `PcStoreModMenu`, GUID `pcstore.together.modmenu`,
  name `PC Store Together - Mod Menu`, version `1.0.0` (in both `Plugin.cs` and `.csproj`).
- Install folder `BepInEx/plugins/PCStoreModMenu/`. Config file is BepInEx's default for the GUID.
- Menu key is F1 (`Keyboard.current.f1Key`), Esc closes. Menu text is English.
- Never write game files; prices only through `ShopProgress.RequestSetPrice`.
- Price rule: `basePrice + basePrice * markup / 100` (64-bit, integer division truncating toward zero, like the
  game's quick chips), clamp to `1..100_000_000`; if Round up, ceil to whole dollars and clamp to
  `100..100_000_000` (same as `PricePanel.RoundUpCents`).
- Markup range `-50..500`, default `0`; Round up default `false`; Auto Price enabled by default.
- Scan interval 1 second of unscaled time; a pending request expires after 5 seconds.

## Review Focus

1. Opening the menu while another game UI is up (price dialog, terminal, bench, card entry, settings):
   F1 is ignored, so the two never fight over the cursor or Esc.
2. Leaving to the main menu or the local player object being replaced while the menu is open: the menu
   closes, UI capture is released, and nothing throws when `StoreCareer.Instance` or `Shop` is null.
3. Co-op client (not host), and two players both running the mod: requests go through the RPC like a manual
   price change; auto mode only touches unpriced products, so different rules never overwrite each other.
4. Price list full (256 entries) or a product that is not sellable: no repeated requests every second; the
   menu shows the reason and auto requests pause until a setting changes.
5. An exception inside a feature tick: logged once (not every frame), the menu keeps working.

Items 1, 2 and 5 are pinned by Task 3's in-game checks, 3 and 4 by Task 4's; the pure parts of 4 (no repeat
within 5 seconds) by Task 1's tests.

---

### Task 1: Pure price logic with tests

**Files:**
- Create: `ModMenu/AutoPrice/PriceRule.cs`
- Create: `ModMenu/AutoPrice/PendingRequests.cs`
- Create: `tests/ModMenu.Tests/ModMenu.Tests.csproj` (net10.0, xunit, `<Compile Include>` links to the two files
  above; it does not reference the mod project, so no game DLLs are needed)
- Create: `tests/ModMenu.Tests/PriceRuleTests.cs`, `tests/ModMenu.Tests/PendingRequestsTests.cs`

The tests live outside `ModMenu/` so the mod project's default compile glob does not pick them up.

**Interfaces:**
- Produces:
  - `internal static class PriceRule { public const int MinMarkup = -50; public const int MaxMarkup = 500;
    public static int Compute(int baseCents, int markupPercent, bool roundUp); }`
  - `internal sealed class PendingRequests { public PendingRequests(float timeoutSeconds);
    public int Count { get; } public bool IsPending(int partId, float now); public void Mark(int partId, float now);
    public void Resolve(Func<int, bool> isDone); public void Clear(); }`
  - Make both visible to the test assembly with `[assembly: InternalsVisibleTo("ModMenu.Tests")]` in
    `PriceRule.cs`, or make them `public`; pick one and keep it consistent.

- [ ] **Step 1: Write the failing tests**

```csharp
// PriceRuleTests
Assert.Equal(13200, PriceRule.Compute(12000, 10, false));
Assert.Equal(1999, PriceRule.Compute(1999, 0, false));
Assert.Equal(1000, PriceRule.Compute(1999, -50, false));      // -999.5 truncates to -999
Assert.Equal(2000, PriceRule.Compute(1999, 0, true));
Assert.Equal(100, PriceRule.Compute(50, 0, true));            // round up never below $1
Assert.Equal(1, PriceRule.Compute(0, 20, false));             // missing base price still valid
Assert.Equal(100_000_000, PriceRule.Compute(99_999_999, 500, false));
Assert.Equal(100_000_000, PriceRule.Compute(int.MaxValue, 500, true)); // no overflow

// PendingRequestsTests (timeout 5)
var p = new PendingRequests(5f);
p.Mark(42, 0f);
Assert.True(p.IsPending(42, 4.9f));
Assert.False(p.IsPending(42, 5f));        // expired, may be requested again
Assert.False(p.IsPending(7, 0f));
p.Mark(7, 1f);
p.Resolve(id => id == 7);
Assert.Equal(1, p.Count);
Assert.False(p.IsPending(7, 1f));
p.Clear();
Assert.Equal(0, p.Count);
```

- [ ] **Step 2: Run, expect compile failure**

Run: `dotnet test tests/ModMenu.Tests`
Expected: FAIL, `PriceRule` / `PendingRequests` not found.

- [ ] **Step 3: Implement `PriceRule.Compute` and `PendingRequests`** per the Interfaces block and the price
  rule in Global Constraints. `Compute` does not clamp the markup; callers pass an in-range value.
  `PendingRequests` stores `partId -> markedAt` in a `Dictionary<int, float>`.

- [ ] **Step 4: Run, expect pass**

Run: `dotnet test tests/ModMenu.Tests`
Expected: all tests pass.

- [ ] **Step 5: Commit** `ModMenu: add price rule and pending request tracker with tests`

### Task 2: Project scaffold

**Files:**
- Create: `ModMenu/PCStoreModMenu.csproj`: copy of `VietHoa/PCStoreVietHoa.csproj` with assembly/namespace/version
  from Global Constraints, no embedded resource, no TextMeshPro, plus references (all `Private=false`, same
  `..\..\PC Store Simulator Together_Data\Managed\` path): `Fusion.Runtime`, `Fusion.Common`,
  `Unity.InputSystem`, `UnityEngine.IMGUIModule`.
- Create: `ModMenu/build.bat`: same as `VietHoa/build.bat`, folder `PCStoreModMenu`, copies only the DLL. CRLF.
- Create: `ModMenu/Plugin.cs`: `[BepInPlugin]` class `ModMenuPlugin` with `internal static ManualLogSource Log`
  and an empty `Awake` that logs `Loaded`.

- [ ] **Step 1: Build**

Run: `cmd //c "ModMenu\\build.bat"`
Expected: build succeeds with 0 errors; `BepInEx\plugins\PCStoreModMenu\PCStoreModMenu.dll` exists.

- [ ] **Step 2: Commit** `ModMenu: add project and build script`

### Task 3: Menu host

**Files:**
- Create: `ModMenu/IModFeature.cs`
- Create: `ModMenu/MenuHost.cs`
- Modify: `ModMenu/Plugin.cs` (create the host in `Awake`)

**Interfaces:**
- Produces:
  - `public interface IModFeature { string Title { get; } ConfigEntry<bool> Enabled { get; } void Tick(); void DrawSettings(); }`
  - `public sealed class MenuHost : MonoBehaviour { public static MenuHost Create(IReadOnlyList<IModFeature> features); public bool IsOpen { get; } }`

Behavior to implement:
- `Create` makes a new `GameObject("PCStoreModMenu")` with `DontDestroyOnLoad` and
  `hideFlags = HideFlags.HideAndDontSave` (so scene loads and BepInEx's manager object do not destroy it).
- `Update`:
  - F1 pressed: close if open; otherwise open only if `CanOpen()`.
  - Esc pressed while open: close and call `SettingsPanel.ConsumeInput()`.
  - While open, if `StoreCareer.Instance?.LocalPlayer` differs from the captured player or is null: close.
  - Tick every feature whose `Enabled.Value` is true, even while the menu is closed.
- `CanOpen()`: local player exists, and none of `PricePanel.ModalOpen`, `SettingsPanel.IsOpen`,
  `player.InTerminalMode`, `player.InBenchMode`, `player.InCardEntry` (Review Focus 1).
- Open: `player.SetUiCapture(this, true)`; close and `OnDestroy`: `SetUiCapture(this, false)` on the
  captured player if it is still alive.
- `OnGUI` while open: draggable `GUILayout.Window` titled `Mod Menu (F1)`, default 420 px wide near the
  top left; for each feature a toggle bound to `Enabled.Value`, then `DrawSettings()` when enabled.
- Exceptions from a feature's `Tick` or `DrawSettings` are caught; log the first one per feature with
  `ModMenuPlugin.Log.LogError`, then stay quiet until that feature's next successful call (Review Focus 5).

- [ ] **Step 1: Implement** `IModFeature`, `MenuHost`, and in `Plugin.Awake` call
  `MenuHost.Create(new List<IModFeature>())` (Auto Price is added in Task 4).
- [ ] **Step 2: Build** with `ModMenu\build.bat`; expected 0 errors.
- [ ] **Step 3: In-game check** (ask the user to run it, or run it if they agree):
  - F1 in the shop opens an empty "Mod Menu (F1)" window, cursor is free, player does not move or look.
  - F1 again and Esc each close it; the pause menu does not open on that Esc.
  - F1 is ignored while a shelf price dialog is open.
  - Quit to main menu with the window open: no errors in `BepInEx\LogOutput.log`.
- [ ] **Step 4: Commit** `ModMenu: add F1 menu host`

### Task 4: Auto Price feature

**Files:**
- Create: `ModMenu/AutoPrice/AutoPriceFeature.cs`
- Modify: `ModMenu/Plugin.cs` (register the feature)

**Interfaces:**
- Consumes: `PriceRule.Compute`, `PriceRule.MinMarkup/MaxMarkup`, `PendingRequests` (Task 1); `IModFeature` (Task 3).
- Produces: `public sealed class AutoPriceFeature : IModFeature { public AutoPriceFeature(ConfigFile config); }`

Behavior to implement:
- Config section `AutoPrice`: `Enabled` (true), `MarkupPercent` (0, `AcceptableValueRange<int>(-50, 500)`),
  `RoundUp` (false). Changing `MarkupPercent` or `RoundUp` clears the "paused" state (Review Focus 4).
- Shop access: `StoreCareer.Instance?.Shop`; do nothing unless `shop.IsReady && shop.Seeded`. When the shop
  instance changes, move the `PurchaseRejected` subscription to it and `Clear()` pending; store the last
  rejection message for the status line.
- Collect on-shelf products: for each `ShelfUnit.All()`, `ReadSlots` into a reused dictionary, take
  `value >> 8` as `partId` when `(value & 0xFF) > 0`, look up `shop.Parts.GetOrNull(partId)`, keep sellable ones.
- `Tick` (every 1 s unscaled, skip while paused): `pending.Resolve(shop.HasCustomPrice)`, then for each
  on-shelf product with no price and not pending: `ValidateSetPrice` first; on `"price.full"` set paused and
  stop; on other failures remember the reason and skip; otherwise `RequestSetPrice(partId, PriceRule.Compute(...))`
  and `Mark` it.
- `ApplyToAll()` (button "Apply to all products on shelves"): same collection, ignores paused, requests the
  rule price for every product whose current price differs; clears paused first; the status shows how many
  were sent.
- `DrawSettings`: markup row (`-5`, a text field accepting an int, `+5`, clamped to the range), Round up
  toggle, preview `Example: $120.00 -> $<rule price>` using `CommerceText.Money` or `"$" + (cents / 100m).ToString("F2")`,
  the Apply button, and a status line: products on shelves, unpriced count, paused/last reason.
- Before listing other retail fixtures as unsupported, grep the decompiled code for classes other than
  `ShelfUnit` that hold sellable stock (e.g. peg walls, floor displays). If any exist, do not add them; list
  them under "Not covered" in `ModMenu/README.md`.

- [ ] **Step 1: Implement** `AutoPriceFeature` and register it in `Plugin.Awake` with `Config`.
- [ ] **Step 2: Build** with `ModMenu\build.bat`; expected 0 errors. `dotnet test tests/ModMenu.Tests` still passes.
- [ ] **Step 3: In-game check:**
  - Put a never-priced product on a shelf: within about a second its tag shows the rule price.
  - A product priced by hand stays unchanged after waiting and after changing the markup.
  - Change markup to 20, press Apply: every product on shelves gets base +20%.
  - `BepInEx\config\pcstore.together.modmenu.cfg` keeps the values after restarting the game.
  - If possible, co-op as a client: auto prices appear for the host too (Review Focus 3).
- [ ] **Step 4: Commit** `ModMenu: add Auto Price feature`

### Task 5: Documentation

**Files:**
- Create: `ModMenu/README.md`: what it does, install (unzip into game folder, needs BepInEx 5), F1/Esc,
  Auto Price settings and the "never overwrites your manual prices unless you press Apply" rule, co-op note,
  config file location, build, "Not covered" list from Task 4.
- Modify: `README.md` (root): add a `ModMenu` row to the Mods table.

- [ ] **Step 1: Write both files.**
- [ ] **Step 2: Commit** `ModMenu: add README`

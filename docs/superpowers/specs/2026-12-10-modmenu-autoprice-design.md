# Mod Menu with Auto Price - Design

## Intent
Setting prices in PC Store Together means walking to every shelf price tag and using the quick-price
dialog one product at a time. The player wants an in-game menu (toggled with F1) that switches mod
features on and off, and a first feature that prices products automatically when they reach a shelf, with
the quick-price options (market price, markup, round up) adjustable from the menu.

The menu is meant to host more features later, so it is built as a small host plus self-contained features.

## Goals
- F1 opens and closes a mod menu window in game. While open, the mouse cursor is free and the player
  does not move or look around; Esc also closes it.
- Each feature has an on/off switch and its own settings in the menu. Settings persist between sessions.
- Auto Price:
  - When a product with no price yet is on any retail shelf, set its price automatically using the rule
    from the menu. Prices the player already set are never changed automatically.
  - Rule: market price (the product's `basePrice`) plus a markup percent, optionally rounded up to a whole
    dollar (same rounding as the game's Round up button).
  - A button "Apply to all products on shelves" overwrites the price of every product currently on
    shelves with the current rule. This is the only action that changes existing prices.
  - Works in co-op: prices go through the game's own `ShopProgress.RequestSetPrice`, which the host validates
    and syncs to everyone.

## Non-goals
- Per-product or per-shelf custom rules.
- Prices of custom PCs on PC displays (those use a separate per-PC price).
- Gamepad navigation of the menu (mouse only for now).
- Translating the menu UI (English only for now).

## Anti-goals
- Silently overwriting prices the player set by hand.
- Spamming the host with price requests every frame.
- Modifying game files or the game's own price dialog.

## How the game works today (from decompiled code)
- Prices are per product type (`partId`), stored in the networked dictionary `ShopProgress.Prices`
  (capacity 256; the game has about 118 products). A product with no entry has sell price 0 and customers
  will not buy it (counted as "unpriced" in the daily report).
- `ShopProgress.RequestSetPrice(partId, cents)` validates locally (`ValidateSetPrice`: shop ready, product
  sellable, 1 cent to $1,000,000, dictionary not full) and sends an RPC to the state authority, which
  validates again and stores the price. Rejections come back as `PurchaseRejected`.
- `ShopProgress.TryGetPrice(partId, out cents)` / `HasCustomPrice(partId)` tell whether a price exists.
- `PricePanel` quick chips compute `basePrice + basePrice * percent / 100`; Round up is
  `PricePanel.RoundUpCents(cents)` (ceil to whole dollars, clamped to $1..$1,000,000).
- Shelves: `ShelfUnit.All()` returns active shelf units; `ShelfUnit.ReadSlots(dict)` gives
  slot -> `(partId << 8) | unitCount`.
- Shop and player: `StoreCareer.Instance.Shop` (`ShopProgress`, `Parts` catalog) and
  `StoreCareer.Instance.LocalPlayer` (`PlayerController`).
- UI capture: `PlayerController.SetUiCapture(owner, captured)` frees the cursor and blocks movement and
  look while any owner holds it; the game's Esc handling for the pause menu is skipped while captured.
- F1 is not bound by the game. The game uses the new Input System (`Keyboard.current`).

## Approaches considered
1. **Poll shelves (chosen).** About once per second, read every shelf's slots, find products on shelves
   that have no price, and request a price for each. Catches every way an item reaches a shelf (player,
   stock assistants, packages) without depending on the game's internal stocking code, and survives game
   updates that change those paths. Cost: up to a second of delay, and a cheap scan of ~dozens of shelves.
2. **Harmony patch on stocking RPCs** (`ShelfUnit.RPC_RequestPlaceUnit`, assistant restock, package
   placement). Instant, but there are several code paths, some run only on the host, and Fusion-woven RPC
   methods are fragile to patch.
3. **Patch `SellPriceCents` to return a computed price without storing it.** No network traffic, but the
   price would differ between players with and without the mod and would not show on price tags or reports.

## Design
### Project
- New folder `ModMenu/` in the repo, same layout as `VietHoa/`: `PCStoreModMenu.csproj` (netstandard2.1,
  references BepInEx, 0Harmony, Assembly-CSharp, Fusion runtime as needed, UnityEngine modules incl.
  IMGUIModule and InputSystem), `build.bat`, `README.md`.
- Assembly `PCStoreModMenu.dll`, plugin GUID `pcstore.together.modmenu`, name "PC Store Together - Mod Menu",
  version 1.0.0. Installed to `BepInEx/plugins/PCStoreModMenu/`.

### Menu host
- A `MonoBehaviour` created by the plugin (DontDestroyOnLoad) that:
  - toggles on F1 (and closes on Esc while open), only when a local player exists;
  - on open calls `LocalPlayer.SetUiCapture(this, true)`, on close `SetUiCapture(this, false)`; also
    releases capture if the player object changes or is destroyed;
  - draws an IMGUI window (`GUI.Window`, draggable) listing registered features: a toggle per feature,
    then the feature's settings;
  - calls `Tick()` on every enabled feature each frame (features throttle themselves).
- Feature contract: `IModFeature { string Id; string Title; ConfigEntry<bool> Enabled; void Tick(); void DrawSettings(); }`.
  Features are registered in the plugin's `Awake`.
- Settings use BepInEx `ConfigFile` (`BepInEx/config/pcstore.together.modmenu.cfg`), one section per feature.

### Auto Price feature
- Settings: `Enabled` (default false: every feature starts off), `MarkupPercent` (int, default 0, range -50..500),
  `RoundUp` (bool, default false). Menu controls: enable toggle, markup with -5/+5 buttons and a text field,
  Round up toggle, a preview line ("Example: $120.00 -> $132.00"), and the "Apply to all products on
  shelves" button. A status line shows products on shelves, how many are unpriced, and the last rejection.
- Price rule: `cents = basePrice + basePrice * markup / 100`, clamp to 1..100,000,000; if RoundUp,
  `PricePanel.RoundUpCents(cents)`.
- Tick (every 1 second of unscaled time, only when the shop is ready and seeded):
  1. Collect distinct `partId`s with unit count > 0 from all `ShelfUnit.All()`.
  2. For each one without a price, that is sellable, and not already pending: `RequestSetPrice`, mark pending
     with a timestamp.
  3. Drop pending entries once the price exists or after 5 seconds (so a lost request is retried).
- Apply to all: same collection, but request the rule price for every product, priced or not (skip when the
  price already equals the rule price).
- Rejections: subscribe to `ShopProgress.PurchaseRejected` while a request is in flight to show the last
  reason in the menu; if the reason is "price.full", pause auto requests until the menu setting changes.

## Left to the builder
- Exact IMGUI layout and sizes; follow the game's dark style loosely.
- Whether floor displays and peg walls are `ShelfUnit`s; if some retail fixtures use another class, list them
  in the README as not covered rather than widening scope.
- Exact assembly references needed to compile (Fusion, Input System, IMGUI module).

## Revision 1: game-style menu (2026-12-10)
The IMGUI window was hard to read. The menu is rebuilt with uGUI in the style of the game's Settings window
(`PcStore.Frontend.SettingsPanel`), reusing its public helpers (`Rect`, `Fill`, `Paint`, `Label`,
`MakeButton`, colors `Ink`, `Surface`, `Accent`, `Foreground`, `Muted`) and copying its private ones
(rounded faces via `ShopStyle.Surface`, button styling, chevrons, slider parts, paper colors).
- Layout matches Settings: 1440x900 panel on a 1600x1000 reference canvas, sidebar with "Mod Menu" and one
  tab per feature, section title and description, a paper sheet with rows, footer with "Done".
- Features describe their rows through `SettingsSheet` (Heading, Toggle, Slider, Info, ActionRow, Hint);
  row values are bound to functions and refreshed every frame while the menu is open.
- Every feature tab starts with an "Enabled" On/Off row added by the host.
- Auto Price markup is a slider with step arrows (step 5), so no free text input is needed.
- Fixes from the first review: tick errors are logged once per feature; unrelated purchase rejections are
  ignored unless a price request is still fresh; a host-side "list full" also pauses; Apply to all keeps
  going past a full list; switching the feature off and on clears the pause.

## Revision 2: pause while open (2026-12-10)
Opening the menu pauses the game the same way the game's own Esc menu does: in a solo session only
(`NetworkRunner.SinglePlayerPause` and `Time.timeScale = 0`, through `StoreCareerHud.SetSoloPause`); co-op keeps
running, as it does for the game's menu. A Harmony prefix on `StoreCareerHud.UpdateSoloPause`, which the HUD
calls every frame, decides the pause while the menu is open and hands control back when it closes. If a game
update renames the private members involved, the patch is skipped with a warning.

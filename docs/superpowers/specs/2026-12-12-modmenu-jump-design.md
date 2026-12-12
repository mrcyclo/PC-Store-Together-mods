# Mod Menu: Jump

## Intent
The game has no jump. The user wants Space to jump, and holding Space to bunnyhop (jump again on every
landing). A new Mod Menu tab with an Enabled switch, off by default like the other features.

## What the game does today
- `PlayerController.SimulateMovement(dt)` moves the local avatar (client-side authority, so it works in co-op
  without the room owner). It sets `verticalVelocity = controller.isGrounded ? -1 : verticalVelocity + gravity * dt`
  (gravity -18 m/s^2) and calls `controller.Move`. It runs from `FixedUpdateNetwork`, or from the frame update
  when `smoothLocalMovement` is on. While in a terminal, bench, card entry or a captured UI the game runs
  `SimulateBenchIdle` instead, so no jump can start there.
- Space is the game's "Confirm" action (`StoreControls`, rebindable): approve a card payment, confirm a cash
  sale at the register, hold to order with the scanner. `FirstPersonInteractor` lists the actions it currently
  offers in its private `hints` list (action names such as "Confirm").

## Design
- Jump key: the game's Confirm binding (Space by default), read with `StoreControls.Pressed/Held("Confirm")`,
  so a rebind follows the game's setting.
- **No conflict with Confirm:** no jump while the interactor's hints include "Confirm" (something on screen
  is waiting for Space), while carrying anything with the scanner out, or while pushing a trolley.
- **Jump:** a Harmony postfix on `SimulateMovement`. On a buffered press (captured every frame so a fixed tick
  never misses it) while grounded: move the controller up a tiny step so `isGrounded` turns false, and set
  `verticalVelocity` to `sqrt(2 * 18 * height)`. The game's own gravity then brings the player down.
- **Bunnyhop:** while the key is held, jump again on landing. Horizontal speed is whatever the game gives; no
  extra speed gain (my call: speed gain is a different feature and can break collisions).
- Settings: Jump height slider 0.5 to 2.0 m (default 1.0), switch "Hold to bunnyhop" (default on).

## Constraints
- Private members (`verticalVelocity`, `controller`, `trolleyPusher`, `hints`) through `AccessTools`; a missing
  one disables the feature with a warning, never breaks loading.
- Gamepad: Confirm's pad binding (South button) works the same way.

## Non-goals
- Speed gain, air strafing, double jump, crouch jump tweaks.

## Testing
Jump velocity from height is pure: unit tests. The rest in game.

## Revision 1: review fixes (2026-12-12)
- Whether Space meant Confirm is decided when it is pressed (the menu host runs before the game's scripts), not
  when the jump would apply: by then a finished card or cash sale has already removed its prompt.
- A press is ignored while the player is in a menu, terminal, bench or card entry.
- Also blocked while the game would take Space as "confirm the cash sale" without showing the prompt (counting
  change for you, or an unclaimed till counting within reach).
- Hitting a ceiling on the way up stops the rise.

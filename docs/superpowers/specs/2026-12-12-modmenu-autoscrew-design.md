# Mod Menu: Auto Screw

## Intent
Building and repairing PCs at the bench means holding the mouse on every screw (about 0.7 s each) and fitting
every motherboard standoff by hand. Auto Screw does that work so the player only places and pulls parts.

## How the game works (decompiled, PcStore.Bench / PcStore.Interaction)
- `PcAssembly` is the machine on the bench. Each `SlotInfo` has `PostFastenerCount` (screws that hold an
  installed part) and `PreFastenerCount` (standoffs that must be in before the part goes in, used by the
  motherboard slot). Fitted state is a bit mask per slot: `GetFastenerMask(slotId)`,
  `GetPreFastenerMask(slotId)`, against `FullPostFastenerMask` / `FullPreFastenerMask`.
  `GetFastenerProgress(slotId, index, phase)` also reports partly turned screws.
- `RequestSetFastener(slotId, index, phase, fitted)` validates locally (`ValidateFastener`) and sends an RPC to
  the machine's state authority, which validates again and sets the bit (and clears any partial progress).
  This is what the game sends when a hold completes, so co-op and customer repair machines work the same way.
- `BenchInteractor` (one per scene) drives the bench: private `assembly`, `mode` (`BenchMode.Install`,
  `Remove`, `None`), `focusSlotId` (the part the player selected; its screws only show then), `holding`, and
  `inventory` (`BenchInventory.TryGetSelected(out BenchItem)`, the item in hand).
- Each motherboard model has its own standoff layout. `MountingBoardPartId` is the layout in the case. In
  Install mode, holding a different motherboard makes the game call `RequestMountingBoard`, but only when the
  motherboard slot is empty and no standoff is in (`ValidateMountingBoard`: "Remove the old standoffs before
  changing the mounting layout.").

## Behaviour
Tab **Auto Screw**, `Enabled` default false, two switches (both default true):
- **Screw in** (Install mode):
  - every installed part with screws not fully in gets them all screwed in;
  - holding a motherboard (not a tool) whose model is the case's current layout: every missing standoff of an
    empty motherboard slot is screwed in;
  - holding a motherboard of another model over an empty motherboard slot: the old standoffs are taken out, the
    game then switches the layout by itself, and the new standoffs are screwed in.
- **Unscrew** (Remove mode): the part the player selected (`focusSlotId`) gets all its screws out. Standoffs are
  never removed in Remove mode, so entering it does not strip a prepared case.
- Only while the local player is in bench mode, the machine is ready, and the game's own hold is not running.
- One request per screw, sent at most once per `DocumentVersion` (with a timeout for lost requests), after
  `ValidateFastener` passes, so the game's red refusal text never shows. Screws pop in or out; there is no spin
  animation or screw sound.

## Non-goals
Installing or removing parts, latches, thermal paste, power.

## Testing
Pure: which indices of a slot need work from (full mask, current mask) for fit and for removal. Unit tests.
The rest in game.

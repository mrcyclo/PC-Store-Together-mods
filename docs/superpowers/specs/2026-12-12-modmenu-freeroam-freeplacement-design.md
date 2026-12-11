# Mod Menu: Free Roam and Free Placement

## Intent
Two more Mod Menu features, each with its own tab and Enabled switch (off by default, like the others):

- **Free Roam:** walk out past the invisible walls around the shop and car park.
- **Free Placement:** build and move furniture without most of the game's placement limits.

## What the game does today
- **Invisible walls:** the scene object `Carpark player boundary` has four child box colliders (`East`, `West`,
  `North`, `South`, layer 2, 50 m tall, about 60 x 38 m) around the shop and car park. No code keeps the player
  inside; disabling the colliders is enough. The player's movement is client-side (each player has state
  authority over their own avatar), so this works for every player in co-op and touches no one else.
- **Furniture placement** is checked by `ShelfSpawner.ValidatePlace` (shelves and decor flat-packs),
  `CheckoutSpawner.ValidatePlace` (checkout flat-packs) and `MovableFurniture.ValidatePlace` (moving
  existing furniture), and previewed on the local machine by `FirstPersonInteractor.UpdatePlacement` (green or
  red ghost). They refuse when:
  1. the body is not in the right room, or outdoors (`ShelfSpawner.ValidateIndoor`);
  2. it is off its grid cell by more than half a cell, or more than 8 m from the player
     (`ValidatePlacementOffset`);
  3. it overlaps placed furniture or its browsing space (`ShelfSpawner.ConflictsWithPlaced`,
     `MovableFurniture.ConflictsWithPlaced`, `GridOccupants.Conflicts`);
  4. a physics collider is in the way (`IsObstructed`, `IsObstructedBox`);
  5. something stands where customers would stand (`IsClearanceBlocked`, `StandBlocked`);
  6. it seals the way in or blocks a doorway (`CustomerSpawner.SealsWayIn`, `DoorwayClearance.Blocks`);
  7. checkouts only: no room for the cashier behind the counter (`CashierCanStand`).
- `MovableFurniture.MasterRelocateIfBlocked`, run every 2 s by `StoreWorkshop` on the room owner for the extra
  workbenches, moves a bench that conflicts with placed furniture.

## Decisions (agreed with the user)
- Free Placement applies to furniture only: shelves, checkouts, decor flat-packs placed on the floor, and
  moving existing furniture. Not boxes, packages, wall or table decor pieces.
- Lifted: limits 1, 3, 4 and 5 (room type and outdoors, overlap, obstruction, customer standing space).
- Kept: limit 2 (grid snap and 8 m reach) and limit 6 (way in and doorways), so customers can always enter.
- Free Roam adds a **Return to the shop** button that puts the player at the morning start position
  (`StoreCareerConfig.morningPosition` / `morningEuler`, through `PlayerController.RestoreStorePosition`), in
  case the player falls or gets stuck outside.

## Design
- **Free Roam:** while enabled, find `Carpark player boundary` (re-found after a scene change) and disable its
  colliders; when disabled, enable them again. The button works whether the feature is on or off (a player
  left outside after switching it off needs it most).
- **Free Placement:** Harmony patches, active only while the feature is enabled:
  - a prefix and finalizer on the four placement methods above count a "placement scope" depth;
  - inside a scope, prefixes on the check methods for limits 1, 3, 4, 5 skip the original and return
    "allowed" (`ValidateIndoor` true with a null reason, the others false with null outputs). Outside a scope
    (customer AI, save loading, the game's other uses) they run unchanged;
  - `MasterRelocateIfBlocked` returns false while the feature is enabled, so overlapping benches stay put.
- Each patch class checks its target exists in `Prepare`; a missing target logs a warning and skips that
  patch rather than breaking the game.

## Constraints and consequences (my calls)
- **Co-op:** the room owner's machine decides. Free Placement places only when the room owner has it on; a
  client with it on sees a green ghost, and the room owner's refusal shows as the game's usual message. The
  README says so.
- **Checkouts outdoors** are still refused by limit 7 (the cashier spot must be indoor floor). Kept: a checkout
  no cashier can work is useless.
- Furniture placed outdoors or overlapping stays where it is after the feature is switched off; the game only
  re-checks extra workbenches (limit 3), which may then move on the room owner's machine.
- Customers may not reach shelves placed outdoors or packed tightly; that is the player's choice.

## Non-goals
- Boxes, packages, wall and table decor pieces; free rotation; removing the 8 m reach or grid snap.
- Flying or no-clip.

## Testing
No pure logic: no unit tests. In-game checklist in the plan.

## Revision 1: review fixes (2026-12-12)
- Moving an existing checkout keeps the room and working-space checks (limits 1 and 5), matching building one,
  where `CashierCanStand` keeps it on indoor floor. Overlap and obstruction stay lifted for it.
- Return to the shop mirrors `StoreCareer.PlaceAtMorning`: `PlayerSpawnSafety.TryFindPosition` with a per-player
  slot, falling back to the anchor.
- In co-op both the placing player and the room owner validate, so both need the feature on.
- A missing patch target or field never stops the menu from loading.

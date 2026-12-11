# Free Roam and Free Placement Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add the Free Roam and Free Placement tabs to the Mod Menu.

**Architecture:** Free Roam toggles the scene's boundary colliders from `Tick`. Free Placement is a set of
Harmony prefixes that lift chosen placement checks only inside the game's placement methods.

**Tech Stack:** C# netstandard2.1, BepInEx 5, HarmonyX (BepInEx core), Unity 6, Photon Fusion.

**Spec:** `docs/superpowers/specs/2026-12-12-modmenu-freeroam-freeplacement-design.md`

## Global Constraints
- Both features `Enabled` default false; config sections `FreeRoam` and `FreePlacement`.
- CLAUDE.md C# style; no em dash; commit messages `ModMenu: ...`, no co-author trailer.
- Never modify game files. Build with `ModMenu\build.bat`; game must be closed to install.

## Review Focus
- Patches must not change behavior outside a placement scope (customer AI, loading, staff) or while disabled.
- A patch target renamed by a game update must skip with a warning, never throw on load.
- Free Roam must survive leaving to the main menu and loading again (colliders re-found).
- Return to the shop must not fire while carrying a trolley or in a terminal/bench/card mode in a way that leaves the player stuck.
- Scope depth must stay balanced when a placement method throws (finalizer).

---

### Task 1: Free Roam

**Files:**
- Create: `ModMenu/FreeRoam/FreeRoamFeature.cs`
- Modify: `ModMenu/Plugin.cs` (register after Auto Checkout)

**Interfaces:**
- Produces: `public sealed class FreeRoamFeature : IModFeature` (Title "Free Roam", Description "Walk past the invisible walls around the shop and car park.").

- [ ] Step 1: `Tick`: every second, if the cached boundary root is null, find it with `GameObject.Find("Carpark player boundary")`; set every `Collider` under it `enabled = !Enabled.Value`. Only write when the state differs.
- [ ] Step 2: `BuildSettings`: ActionRow "Return to the shop" (button "Go") calling `PlayerController.RestoreStorePosition(config.morningPosition, Quaternion.Euler(0, config.morningEuler.y, 0))` on `StoreCareer.Instance.LocalPlayer`, with `Resources.Load<StoreCareerConfig>("StoreCareerConfig")`; Hint for status (walls on/off, last result).
- [ ] Step 3: Build with `dotnet build ModMenu/PCStoreModMenu.csproj -c Release`: 0 errors, 0 warnings. Commit `ModMenu: add Free Roam feature`.

### Task 2: Free Placement

**Files:**
- Create: `ModMenu/FreePlacement/FreePlacementFeature.cs`, `ModMenu/FreePlacement/FreePlacementPatches.cs`
- Modify: `ModMenu/Plugin.cs` (register, apply patches in try/catch per class)

**Interfaces:**
- Produces: `public sealed class FreePlacementFeature : IModFeature` (Title "Free Placement", Description "Build and move furniture anywhere: outdoors, in any room, overlapping other furniture."), `internal static bool FreePlacementPatches.Active`.

- [ ] Step 1: Scope patches (prefix `depth++` when Active, finalizer `depth--` when it was raised) on `ShelfSpawner.ValidatePlace`, `CheckoutSpawner.ValidatePlace`, `MovableFurniture.ValidatePlace`, `FirstPersonInteractor.UpdatePlacement`.
- [ ] Step 2: Lift patches (skip original only when `Active && depth > 0`): `ShelfSpawner.ValidateIndoor` -> true, reason null; `ShelfSpawner.ConflictsWithPlaced`, `MovableFurniture.ConflictsWithPlaced` (private), `GridOccupants.Conflicts` -> false, blocker null; `ShelfSpawner.IsObstructed`, `IsObstructedBox` -> false; `ShelfSpawner.IsClearanceBlocked`, `StandBlocked` -> false, what null.
- [ ] Step 3: `MovableFurniture.MasterRelocateIfBlocked` -> false when Active.
- [ ] Step 4: Each patch class has `Prepare` returning false with a warning if its target method is missing.
- [ ] Step 5: Tab rows: Hint explaining what is lifted and kept, and the co-op rule.
- [ ] Step 6: Build: 0 errors, 0 warnings. Commit `ModMenu: add Free Placement feature`.

### Task 3: Docs
- [ ] ModMenu README sections "Free Roam" and "Free Placement" (including co-op and kept limits), root README row. Commit `ModMenu: document Free Roam and Free Placement`.

### Task 4: Review
- [ ] Fresh reviewer on the range; fix every finding; `dotnet test tests/ModMenu.Tests` still passes.

## In-game checklist
1. Free Roam on: walk through the car park edge; off: walls block again. Return to the shop works from outside.
2. Free Placement on: build a shelf outdoors, in the storage room, overlapping another shelf; a shelf across the doorway is still refused.
3. Build a shelf over an extra workbench you have never moved; wait a few seconds: the bench stays put.
   Moving an existing checkout outdoors is still refused.
4. Free Placement off: the game's usual refusals come back.
5. Leave to the main menu and load again: both features still work.

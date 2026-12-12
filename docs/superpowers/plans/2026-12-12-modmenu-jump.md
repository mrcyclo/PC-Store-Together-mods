# Jump Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Space jumps; holding it bunnyhops. A Mod Menu tab "Jump".

**Architecture:** A pure `JumpMath`, a Harmony postfix on `PlayerController.SimulateMovement`, and the feature
class that buffers input and owns the settings.

**Tech Stack:** C# netstandard2.1, BepInEx 5, HarmonyX, Unity 6.

**Spec:** `docs/superpowers/specs/2026-12-12-modmenu-jump-design.md`

## Global Constraints
- `Enabled` default false; config section `Jump`; `Height` 0.5..2.0 default 1.0; `Bunnyhop` default true.
- CLAUDE.md style; commits `ModMenu: ...`, no co-author trailer.

## Review Focus
- Space at the register (cash confirm), in card entry, holding the scanner: no jump, game action still works.
- A press between fixed ticks is not lost, and one press gives one jump (no double jump in mid-air).
- Jumping under a low ceiling or onto shelves does not trap the player.
- Menu open, terminal, bench: no jump.
- Patch target missing after a game update: warning, menu still loads.

---

### Task 1: JumpMath with tests
- Create `ModMenu/Jump/JumpMath.cs`: `internal static float LaunchSpeed(float height, float gravity)` returns
  `sqrt(2 * |gravity| * clamp(height, 0.5, 2.0))`.
- Tests in `tests/ModMenu.Tests/JumpMathTests.cs`: height 1, gravity -18 gives 6; height 5 clamps to 2
  (`sqrt(72)`); height 0 clamps to 0.5 (3). Link the file in the test csproj.
- Commit `ModMenu: add jump math with tests`.

### Task 2: Jump feature
- Create `ModMenu/Jump/JumpFeature.cs` (IModFeature, Title "Jump", Description "Press Space to jump; hold it
  to bunnyhop.") and `ModMenu/Jump/JumpPatch.cs` (postfix on `PlayerController.SimulateMovement`, applied in
  Plugin with a missing-target warning).
- Feature `Tick` (every frame while enabled): if `StoreControls.Pressed("Confirm")`, set a buffered press.
- Postfix, only for the local player (`HasStateAuthority`) and while enabled: if grounded, not blocked (Confirm
  hint shown, scanner carried, trolley held), and (buffered press or (Bunnyhop and Held("Confirm"))): clear the
  buffer, `controller.Move(Vector3.up * 0.05f)`, set `verticalVelocity = LaunchSpeed(height, -18)`.
  Clear the buffer also when it is older than 0.2 s.
- Tab: slider "Jump height" (0.5..2.0 m, step 0.1), toggle "Hold to bunnyhop", hint about Space conflicts.
- Build 0 errors/0 warnings. Commit `ModMenu: add Jump feature`.

### Task 3: Docs and review
- README section "Jump", root README row. Commit `ModMenu: document Jump`.
- Fresh reviewer; fix all findings.

## In-game checklist
1. Space jumps about 1 m; height slider changes it. Holding Space bunnyhops.
2. At the register counting change, Space confirms the sale and does not jump. Card entry Space approves.
3. Scanner in hand: hold Space orders, no jump.
4. Feature off: Space does nothing extra.

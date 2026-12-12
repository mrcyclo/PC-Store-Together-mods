# Auto Screw Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Mod Menu tab "Auto Screw" that screws parts and standoffs in, and unscrews the selected part.

**Architecture:** A pure `FastenerMask` helper, and `AutoScrewFeature` that reads the bench through
`AccessTools` field refs on `BenchInteractor` and sends `PcAssembly.RequestSetFastener`.

**Tech Stack:** C# netstandard2.1, BepInEx 5, HarmonyX, Unity 6.

**Spec:** `docs/superpowers/specs/2026-12-12-modmenu-autoscrew-design.md`

## Global Constraints
- Config section `AutoScrew`: `Enabled` false, `ScrewIn` true, `Unscrew` true.
- CLAUDE.md style; commits `ModMenu: ...`, no co-author trailer.

## Review Focus
- Co-op client: requests reach the room owner, nothing is resent before the state replicates.
- Swapping to another motherboard model: old standoffs out, layout switches, new standoffs in, no loop.
- Another player working on a slot (claim): no requests for that slot, no refusal spam.
- Leaving the bench or the machine leaving it mid-way: no errors.
- Game update renames a private field: warning, the rest of the menu still loads.

---

### Task 1: FastenerMask with tests
- `ModMenu/AutoScrew/FastenerMask.cs`: `internal static IEnumerable<int> Missing(int full, int current)` (bits
  in full not in current) and `Present(int full, int current)` (bits in both), ascending.
- Tests `tests/ModMenu.Tests/FastenerMaskTests.cs`: full 0b1111 current 0b0101 gives missing 1,3 and present
  0,2; full 0 gives none; current bits outside full are ignored. Link the file in the test csproj.
- Commit `ModMenu: add fastener mask helper with tests`.

### Task 2: Auto Screw feature
- `ModMenu/AutoScrew/AutoScrewFeature.cs`: IModFeature, Title "Auto Screw".
- Field refs on `BenchInteractor`: `assembly`, `mode`, `focusSlotId`, `holding`, `inventory`, resolved in try;
  on failure the tab says it is unavailable. Find the interactor once per scene with
  `Object.FindObjectOfType<BenchInteractor>(true)`.
- Tick (every frame while enabled): guards (local player `InBenchMode`, assembly ready, not holding), then by
  mode as in the spec. Each request goes through `ActionGate` keyed by (slot, phase, index), version
  `DocumentVersion`, timeout 2 s, and only after `ValidateFastener(..., Runner.LocalPlayer, out _)` passes.
- Tab: toggles "Screw parts and standoffs in", "Unscrew the selected part", hint text.
- Register in Plugin. Build 0 errors/0 warnings. Commit `ModMenu: add Auto Screw feature`.

### Task 3: Docs and review
- README section, root README row. Commit `ModMenu: document Auto Screw`.
- Fresh reviewer; fix all findings.

## In-game checklist
1. Install a GPU: its screws go in by themselves.
2. Hold a motherboard over an empty case: standoffs go in; install the board; its screws go in.
3. Hold a different motherboard model over a case with standoffs and no board: old standoffs out, new ones in.
4. Remove mode, select a part: its screws come out; pull the part. Standoffs stay.
5. Co-op as a client: the same, the host sees it.

## Revision 1: as built, after review (2026-12-12)
- `FastenerMask` has only `Missing`: unscrewing uses `GetFastenerProgress > 0`, which also catches half-turned
  screws, so `Present` was dropped.
- The interactor comes from `PlayerController.benchInteractor`; the gate times out after 5 s and is keyed on the
  slot's own fastener mask (not `DocumentVersion`), and is reset when the bench holds another machine.
- Slots are copied before the walk: on the host a request recomposes `Slots` at once.
- Old standoffs only come out when every `ValidateMountingBoard` condition but the standoffs holds.
- "Screws turned" counts screws whose state actually changed.

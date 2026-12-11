using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using PcStore.Player;
using PcStore.World;

namespace PcStoreModMenu.FreePlacement
{
    // Lifts some furniture placement checks, but only while the game is inside one of its placement methods:
    // the same checks also serve customer AI, loading and staff, which must stay untouched.
    internal static class FreePlacementPatches
    {
        private static AccessTools.FieldRef<MovableFurniture, CheckoutStation> checkoutOf;

        private static int depth;
        private static int checkoutDepth;

        internal static bool Active { get; set; }

        private static bool Lifting => Active && depth > 0;

        // Moving an existing checkout keeps its indoor floor and working space, as building one does through
        // CashierCanStand: a register with nowhere for the cashier to stand cannot serve anyone.
        private static bool LiftingRoom => Lifting && checkoutDepth == 0;

        public static void Apply(Harmony harmony, ManualLogSource log)
        {
            try
            {
                checkoutOf = AccessTools.FieldRefAccess<MovableFurniture, CheckoutStation>("checkout");
            }
            catch (Exception e)
            {
                log.LogWarning("Free Placement: cannot tell checkouts apart; moved furniture keeps its room limits: " + e);
            }

            var scopes = new (Type, string)[]
            {
                (typeof(ShelfSpawner), "ValidatePlace"),
                (typeof(CheckoutSpawner), "ValidatePlace"),
                (typeof(FirstPersonInteractor), "UpdatePlacement"),
            };
            foreach (var (type, name) in scopes)
            {
                Patch(harmony, log, type, name, nameof(EnterScope), nameof(LeaveScope));
            }

            Patch(
                harmony,
                log,
                typeof(MovableFurniture),
                "ValidatePlace",
                nameof(EnterMoveScope),
                nameof(LeaveMoveScope)
            );

            Patch(harmony, log, typeof(ShelfSpawner), "ValidateIndoor", nameof(AllowRoom));
            Patch(harmony, log, typeof(ShelfSpawner), "ConflictsWithPlaced", nameof(NoConflict));
            Patch(harmony, log, typeof(MovableFurniture), "ConflictsWithPlaced", nameof(NoConflict));
            Patch(harmony, log, typeof(GridOccupants), "Conflicts", nameof(NoConflict));
            Patch(harmony, log, typeof(ShelfSpawner), "IsObstructed", nameof(NoObstruction));
            Patch(harmony, log, typeof(ShelfSpawner), "IsObstructedBox", nameof(NoObstruction));
            Patch(harmony, log, typeof(ShelfSpawner), "IsClearanceBlocked", nameof(NoBlockedSpace));
            Patch(harmony, log, typeof(ShelfSpawner), "StandBlocked", nameof(NoBlockedSpace));
            Patch(harmony, log, typeof(MovableFurniture), "MasterRelocateIfBlocked", nameof(NoRelocate));
        }

        // A target renamed by a game update only loses its own patch.
        private static void Patch(
            Harmony harmony,
            ManualLogSource log,
            Type type,
            string name,
            string prefix,
            string finalizer = null
        )
        {
            var before = new HarmonyMethod(typeof(FreePlacementPatches), prefix);
            var after = finalizer != null ? new HarmonyMethod(typeof(FreePlacementPatches), finalizer) : null;
            try
            {
                MethodInfo target = AccessTools.Method(type, name);
                if (target == null)
                {
                    log.LogWarning($"Free Placement: {type.Name}.{name} not found; that limit stays in place.");
                    return;
                }

                harmony.Patch(target, prefix: before, finalizer: after);
            }
            catch (Exception e)
            {
                log.LogWarning($"Free Placement: could not patch {type.Name}.{name}; that limit stays in place: {e}");
            }
        }

        private static void EnterScope(out bool __state)
        {
            __state = Active;
            if (__state)
            {
                depth++;
            }
        }

        private static void LeaveScope(bool __state)
        {
            if (__state && depth > 0)
            {
                depth--;
            }
        }

        private static void EnterMoveScope(MovableFurniture __instance, out bool __state)
        {
            EnterScope(out __state);
            if (__state && IsCheckout(__instance))
            {
                checkoutDepth++;
            }
        }

        private static void LeaveMoveScope(MovableFurniture __instance, bool __state)
        {
            if (__state && checkoutDepth > 0 && IsCheckout(__instance))
            {
                checkoutDepth--;
            }

            LeaveScope(__state);
        }

        private static bool IsCheckout(MovableFurniture furniture)
        {
            return checkoutOf == null || checkoutOf(furniture) != null;
        }

        private static bool AllowRoom(ref bool __result, ref string reason)
        {
            if (!LiftingRoom) return true;

            __result = true;
            reason = null;
            return false;
        }

        private static bool NoConflict(ref bool __result, ref IGridOccupant blocker)
        {
            if (!Lifting) return true;

            __result = false;
            blocker = null;
            return false;
        }

        private static bool NoObstruction(ref bool __result)
        {
            if (!Lifting) return true;

            __result = false;
            return false;
        }

        private static bool NoBlockedSpace(ref bool __result, ref string what)
        {
            if (!LiftingRoom) return true;

            __result = false;
            what = null;
            return false;
        }

        // The room owner moves an extra workbench the player never moved off overlapping furniture every few
        // seconds; keep it where it is.
        private static bool NoRelocate(ref bool __result)
        {
            if (!Active) return true;

            __result = false;
            return false;
        }
    }
}

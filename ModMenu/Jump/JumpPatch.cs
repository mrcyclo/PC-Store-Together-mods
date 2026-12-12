using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using PcStore.Player;
using UnityEngine;

namespace PcStoreModMenu.Jump
{
    // The game has no jump: PlayerController.SimulateMovement pins verticalVelocity to -1 while grounded and
    // applies its own gravity in the air. After it runs, a jump lifts the controller off the ground and sets an
    // upward speed, and the game's gravity does the rest.
    internal static class JumpPatch
    {
        private const string ConfirmAction = "Confirm";
        private const float LiftOff = 0.05f;
        private const float PressBufferSeconds = 0.2f;

        private static AccessTools.FieldRef<PlayerController, CharacterController> controllerOf;
        private static AccessTools.FieldRef<PlayerController, float> verticalVelocityOf;
        private static AccessTools.FieldRef<PlayerController, float> gravityOf;
        private static AccessTools.FieldRef<PlayerController, FirstPersonInteractor> interactorOf;
        private static AccessTools.FieldRef<PlayerController, TrolleyPusher> trolleyOf;
        private static AccessTools.FieldRef<FirstPersonInteractor, List<InteractionHint>> hintsOf;
        private static AccessTools.FieldRef<FirstPersonInteractor, bool> scannerOutOf;

        private static float pressedAt = float.NegativeInfinity;

        // Holding only bunnyhops once a press has actually jumped, so a held Confirm that just finished a sale
        // does not launch the player when the prompt goes away.
        private static bool hopping;

        internal static bool Ready { get; private set; }

        internal static bool Active { get; set; }

        internal static float Height { get; set; } = 1f;

        internal static bool Bunnyhop { get; set; } = true;

        public static void Apply(Harmony harmony, ManualLogSource log)
        {
            try
            {
                controllerOf = AccessTools.FieldRefAccess<PlayerController, CharacterController>("controller");
                verticalVelocityOf = AccessTools.FieldRefAccess<PlayerController, float>("verticalVelocity");
                gravityOf = AccessTools.FieldRefAccess<PlayerController, float>("gravity");
                interactorOf = AccessTools.FieldRefAccess<PlayerController, FirstPersonInteractor>("interactor");
                trolleyOf = AccessTools.FieldRefAccess<PlayerController, TrolleyPusher>("trolleyPusher");
                hintsOf = AccessTools.FieldRefAccess<FirstPersonInteractor, List<InteractionHint>>("hints");
                scannerOutOf = AccessTools.FieldRefAccess<FirstPersonInteractor, bool>("scannerOut");

                MethodInfo target = AccessTools.Method(typeof(PlayerController), "SimulateMovement");
                if (target == null)
                {
                    log.LogWarning("Jump: PlayerController.SimulateMovement not found; jumping is off.");
                    return;
                }

                harmony.Patch(target, postfix: new HarmonyMethod(typeof(JumpPatch), nameof(AfterMove)));
                Ready = true;
            }
            catch (Exception e)
            {
                log.LogWarning("Jump: the game's movement code changed; jumping is off: " + e);
            }
        }

        // Called every frame so a press between fixed network ticks is not lost.
        internal static void ObserveInput()
        {
            if (StoreControls.Pressed(ConfirmAction))
            {
                pressedAt = Time.unscaledTime;
            }

            if (!StoreControls.Held(ConfirmAction))
            {
                hopping = false;
            }
        }

        private static void AfterMove(PlayerController __instance)
        {
            if (!Active || !__instance.HasStateAuthority) return;

            var controller = controllerOf(__instance);
            if (controller == null || !controller.enabled || !controller.isGrounded) return;

            bool buffered = Time.unscaledTime - pressedAt <= PressBufferSeconds;
            bool held = Bunnyhop && hopping && StoreControls.Held(ConfirmAction);
            if (!buffered && !held) return;

            pressedAt = float.NegativeInfinity;
            if (Blocked(__instance))
            {
                hopping = false;
                return;
            }

            hopping = true;
            controller.Move(Vector3.up * LiftOff);
            verticalVelocityOf(__instance) = JumpMath.LaunchSpeed(Height, gravityOf(__instance));
        }

        // Space is also the game's Confirm key: no jump while something on screen is waiting for it, with the
        // scanner out (hold to order), or while pushing a trolley.
        private static bool Blocked(PlayerController player)
        {
            var trolley = trolleyOf(player);
            if (trolley != null && trolley.HoldsTrolley) return true;

            var interactor = interactorOf(player);
            if (interactor == null) return false;
            if (scannerOutOf(interactor)) return true;

            var hints = hintsOf(interactor);
            if (hints == null) return false;

            foreach (var hint in hints)
            {
                if (hint.action == ConfirmAction) return true;
            }

            return false;
        }
    }
}

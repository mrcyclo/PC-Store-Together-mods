using System;
using System.Reflection;
using HarmonyLib;
using PcStore.Shop;

namespace PcStoreModMenu
{
    // The game pauses a solo session from StoreCareerHud.UpdateSoloPause every frame, for its own menus only.
    // While the mod menu is open this decides instead, using the game's own pause (co-op keeps running).
    [HarmonyPatch(typeof(StoreCareerHud), "UpdateSoloPause")]
    internal static class SoloPausePatch
    {
        private static AccessTools.FieldRef<StoreCareerHud, StoreCareer> career;
        private static Func<StoreCareerHud, bool> soloSession;
        private static Action<StoreCareerHud, bool> setSoloPause;

        // Skips the patch, instead of breaking the HUD, if a game update renamed these private members.
        private static bool Prepare()
        {
            FieldInfo careerField = AccessTools.Field(typeof(StoreCareerHud), "career");
            MethodInfo soloGetter = AccessTools.PropertyGetter(typeof(StoreCareerHud), "SoloSession");
            MethodInfo setPause = AccessTools.Method(typeof(StoreCareerHud), "SetSoloPause", new[] { typeof(bool) });
            if (careerField == null || soloGetter == null || setPause == null)
            {
                ModMenuPlugin.Log.LogWarning("Pause while the menu is open is off: the game's pause code changed.");
                return false;
            }

            career = AccessTools.FieldRefAccess<StoreCareerHud, StoreCareer>(careerField);
            soloSession = AccessTools.MethodDelegate<Func<StoreCareerHud, bool>>(soloGetter);
            setSoloPause = AccessTools.MethodDelegate<Action<StoreCareerHud, bool>>(setPause);
            return true;
        }

        private static bool Prefix(StoreCareerHud __instance)
        {
            if (!MenuHost.AnyOpen) return true;

            StoreCareer current = career(__instance);
            bool pause = current != null && current.Initialized && soloSession(__instance);
            setSoloPause(__instance, pause);
            return false;
        }
    }
}

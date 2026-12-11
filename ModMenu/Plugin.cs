using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using PcStoreModMenu.AutoCheckout;
using PcStoreModMenu.AutoPrice;
using PcStoreModMenu.FreeRoam;

namespace PcStoreModMenu
{
    [BepInPlugin(Guid, PluginName, Version)]
    public sealed class ModMenuPlugin : BaseUnityPlugin
    {
        public const string Guid = "pcstore.together.modmenu";
        public const string PluginName = "PC Store Together - Mod Menu";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            try
            {
                new Harmony(Guid).PatchAll(typeof(SoloPausePatch));
            }
            catch (Exception e)
            {
                Logger.LogError("Could not patch the game's pause; the menu will not pause the game: " + e);
            }

            var features = new List<IModFeature>
            {
                new AutoPriceFeature(Config),
                new AutoCheckoutFeature(Config),
                new FreeRoamFeature(Config),
            };
            MenuHost.Create(features);
            Logger.LogInfo("Loaded. Press F1 in game to open the menu.");
        }
    }
}

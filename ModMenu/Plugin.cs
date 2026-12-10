using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using PcStoreModMenu.AutoCheckout;
using PcStoreModMenu.AutoPrice;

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
            MenuHost.Create(new List<IModFeature> { new AutoPriceFeature(Config), new AutoCheckoutFeature(Config) });
            Logger.LogInfo("Loaded. Press F1 in game to open the menu.");
        }
    }
}

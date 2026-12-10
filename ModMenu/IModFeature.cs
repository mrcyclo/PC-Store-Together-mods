using BepInEx.Configuration;
using PcStoreModMenu.Ui;

namespace PcStoreModMenu
{
    public interface IModFeature
    {
        string Title { get; }

        string Description { get; }

        ConfigEntry<bool> Enabled { get; }

        // Called every frame while the feature is enabled, also when the menu is closed.
        void Tick();

        // Adds the feature's rows below the Enabled row each time its tab is shown.
        void BuildSettings(SettingsSheet sheet);
    }
}

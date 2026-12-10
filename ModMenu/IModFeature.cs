using BepInEx.Configuration;

namespace PcStoreModMenu
{
    public interface IModFeature
    {
        string Title { get; }

        ConfigEntry<bool> Enabled { get; }

        // Called every frame while the feature is enabled, also when the menu is closed.
        void Tick();

        // Called inside the menu window's GUILayout area while the feature is enabled.
        void DrawSettings();
    }
}

using BepInEx.Configuration;
using PcStoreModMenu.Ui;

namespace PcStoreModMenu.FreePlacement
{
    public sealed class FreePlacementFeature : IModFeature
    {
        private const string Section = "FreePlacement";

        public FreePlacementFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Build and move furniture outdoors, in any room, overlapping.");
            FreePlacementPatches.Active = Enabled.Value;
            Enabled.SettingChanged += (_, __) => FreePlacementPatches.Active = Enabled.Value;
        }

        public string Title => "Free Placement";

        public string Description => "Build and move furniture anywhere: outdoors, in any room, overlapping other furniture.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("What changes");
            sheet.Hint("Free placement lifted", () => "Lifted: the room a piece belongs in, outdoors, overlapping other "
                + "furniture, things in the way, and space for customers to stand.", 88f);
            sheet.Hint("Free placement kept", () => "Kept: the grid, reach (8 m), the way in and doorways, and room "
                + "for a cashier behind a checkout. In co-op the room owner decides: it works only if the room owner "
                + "has it on.", 112f);
        }
    }
}

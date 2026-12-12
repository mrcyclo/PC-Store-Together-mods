using BepInEx.Configuration;
using PcStoreModMenu.Ui;
using UnityEngine;

namespace PcStoreModMenu.Jump
{
    public sealed class JumpFeature : IModFeature
    {
        private const string Section = "Jump";

        private readonly ConfigEntry<float> height;
        private readonly ConfigEntry<bool> bunnyhop;

        public JumpFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Press Space to jump.");
            height = config.Bind(
                Section,
                "Height",
                1f,
                new ConfigDescription(
                    "Jump height in metres.",
                    new AcceptableValueRange<float>(JumpMath.MinHeight, JumpMath.MaxHeight)
                )
            );
            bunnyhop = config.Bind(Section, "Bunnyhop", true, "Hold Space to jump again on every landing.");

            Sync();
            Enabled.SettingChanged += (_, __) => Sync();
            height.SettingChanged += (_, __) => Sync();
            bunnyhop.SettingChanged += (_, __) => Sync();
        }

        public string Title => "Jump";

        public string Description => "Press Space to jump; hold it to bunnyhop.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            JumpPatch.ObserveInput();
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("Jumping");
            // The menu slider works in whole steps: tenths of a metre.
            sheet.Slider(
                "Jump height",
                Mathf.RoundToInt(JumpMath.MinHeight * 10f),
                Mathf.RoundToInt(JumpMath.MaxHeight * 10f),
                1,
                () => Mathf.RoundToInt(height.Value * 10f),
                tenths => height.Value = tenths / 10f,
                tenths => $"{tenths / 10f:0.0} m"
            );
            sheet.Toggle("Hold to bunnyhop", () => bunnyhop.Value, value => bunnyhop.Value = value);
            sheet.Hint("Jump status", StatusText, 88f);
        }

        private string StatusText()
        {
            if (!JumpPatch.Ready) return "Unavailable: the game's movement code changed. See the BepInEx log.";

            return "Space is also the game's Confirm key: no jump while the screen offers Space for something "
                + "else (confirming a sale, card payment, ordering with the scanner) or while pushing a trolley.";
        }

        private void Sync()
        {
            JumpPatch.Active = Enabled.Value;
            JumpPatch.Height = height.Value;
            JumpPatch.Bunnyhop = bunnyhop.Value;
        }
    }
}

using BepInEx.Configuration;
using PcStore.Player;
using PcStore.Shop;
using PcStoreModMenu.Ui;
using UnityEngine;

namespace PcStoreModMenu.FreeRoam
{
    public sealed class FreeRoamFeature : IModFeature
    {
        private const string Section = "FreeRoam";

        // Scene object holding the four invisible walls (East, West, North, South) around the shop and car park.
        private const string BoundaryName = "Carpark player boundary";
        private const float SearchSeconds = 1f;

        private Collider[] walls;
        private float nextSearch;
        private string lastResult;

        public FreeRoamFeature(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Walk past the invisible walls around the shop and car park.");
            Enabled.SettingChanged += (_, __) => Apply();
        }

        public string Title => "Free Roam";

        public string Description => "Walk past the invisible walls around the shop and car park.";

        public ConfigEntry<bool> Enabled { get; }

        public void Tick()
        {
            if (Time.unscaledTime < nextSearch) return;

            nextSearch = Time.unscaledTime + SearchSeconds;
            Apply();
        }

        public void BuildSettings(SettingsSheet sheet)
        {
            sheet.Heading("Getting back");
            sheet.ActionRow("Return to the shop", () => "Return to the shop", "Go", ReturnToShop);
            sheet.Hint("Free roam status", StatusText, 88f);
        }

        private string StatusText()
        {
            string status = Enabled.Value
                ? "The invisible walls are off. The ground may end outside them: if you fall or get stuck, press Go."
                : "The invisible walls are on. Go still works if you were left outside.";

            if (lastResult != null)
            {
                status += "\n" + lastResult;
            }

            return status;
        }

        // Walls are found again after a scene change, when the cached colliders are destroyed.
        private void Apply()
        {
            if (!FindWalls()) return;

            bool solid = !Enabled.Value;
            foreach (var wall in walls)
            {
                if (wall != null && wall.enabled != solid)
                {
                    wall.enabled = solid;
                }
            }
        }

        private bool FindWalls()
        {
            if (walls != null && walls.Length > 0 && walls[0] != null) return true;

            var root = GameObject.Find(BoundaryName);
            walls = root != null ? root.GetComponentsInChildren<Collider>(true) : null;
            return walls != null && walls.Length > 0;
        }

        // Same spot as the game's morning start (StoreCareer.PlaceAtMorning): a clear, grounded position near the
        // anchor, offset per player so co-op players do not land inside each other or inside furniture.
        private void ReturnToShop()
        {
            var career = StoreCareer.Instance;
            var player = career != null ? career.LocalPlayer : null;
            var config = career != null ? career.Config : null;
            if (player == null || config == null)
            {
                lastResult = "Could not return: load a shop first.";
                return;
            }

            Quaternion facing = Quaternion.Euler(0f, config.morningEuler.y, 0f);
            Vector3 position = config.morningPosition;
            var capsule = player.GetComponent<CharacterController>();
            int slot = player.Object != null ? player.Object.StateAuthority.PlayerId : 0;
            Physics.SyncTransforms();

            if (
                capsule != null
                && PlayerSpawnSafety.TryFindPosition(
                    player.gameObject.scene.GetPhysicsScene(),
                    capsule,
                    config.morningPosition,
                    facing,
                    slot,
                    out var clear,
                    player.transform
                )
            )
            {
                position = clear;
            }

            player.RestoreStorePosition(position, facing);
            lastResult = "Moved you back to the shop.";
        }
    }
}

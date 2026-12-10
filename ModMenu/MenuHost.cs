using System;
using System.Collections.Generic;
using PcStore.Frontend;
using PcStore.Player;
using PcStore.Shop;
using PcStoreModMenu.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PcStoreModMenu
{
    // Runs before the game's scripts so an Esc consumed here is not also seen by the pause menu.
    [DefaultExecutionOrder(-1000)]
    public sealed class MenuHost : MonoBehaviour
    {
        private readonly HashSet<IModFeature> reportedErrors = new HashSet<IModFeature>();
        private IReadOnlyList<IModFeature> features;
        private MenuView view;
        private PlayerController captured;

        public static bool AnyOpen { get; private set; }

        public bool IsOpen { get; private set; }

        public static MenuHost Create(IReadOnlyList<IModFeature> features)
        {
            // HideAndDontSave keeps the object alive through scene loads and BepInEx manager cleanup.
            var go = new GameObject("PCStoreModMenu");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;

            var host = go.AddComponent<MenuHost>();
            host.features = features;
            host.view = new MenuView(go.transform, features, host.Close);
            return host;
        }

        private void Update()
        {
            HandleInput();

            // A destroyed player compares equal to null in Unity, so check captured on its own too.
            bool playerGone = captured == null || CurrentPlayer() != captured;
            if (IsOpen && playerGone)
            {
                Close();
            }

            foreach (var feature in features)
            {
                if (feature.Enabled.Value)
                {
                    TickSafely(feature);
                }
            }

            if (IsOpen)
            {
                // Like the game's Settings window: keeps hotkeys gated on BlocksInput (store door, etc.) quiet.
                SettingsPanel.ConsumeInput();
                view.Refresh();
            }
        }

        private void HandleInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame)
            {
                if (IsOpen)
                {
                    Close();
                }
                else if (CanOpen())
                {
                    Open();
                }

                return;
            }

            if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private static PlayerController CurrentPlayer()
        {
            var career = StoreCareer.Instance;
            return career != null ? career.LocalPlayer : null;
        }

        private static bool CanOpen()
        {
            var player = CurrentPlayer();
            if (player == null) return false;

            // PricePanel does not take UI capture, so it is checked on its own.
            bool otherUiOpen = PricePanel.ModalOpen || SettingsPanel.IsOpen || player.UiCaptured;
            bool playerBusy = player.InTerminalMode || player.InBenchMode || player.InCardEntry;
            return !otherUiOpen && !playerBusy;
        }

        private void Open()
        {
            captured = CurrentPlayer();
            captured.SetUiCapture(this, true);
            IsOpen = true;
            AnyOpen = true;
            view.Show();
        }

        private void Close()
        {
            SettingsPanel.ConsumeInput();
            IsOpen = false;
            AnyOpen = false;
            view.Hide();
            ReleaseCapture();
        }

        private void ReleaseCapture()
        {
            if (captured != null)
            {
                captured.SetUiCapture(this, false);
            }

            captured = null;
        }

        private void OnDestroy()
        {
            AnyOpen = false;
            ReleaseCapture();
        }

        // Logs only the first failure of each feature so a broken tick does not flood the log.
        private void TickSafely(IModFeature feature)
        {
            try
            {
                feature.Tick();
            }
            catch (Exception e)
            {
                if (reportedErrors.Add(feature))
                {
                    ModMenuPlugin.Log.LogError($"{feature.Title} failed (further errors are not logged): {e}");
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using PcStore.Frontend;
using PcStore.Player;
using PcStore.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PcStoreModMenu
{
    // Runs before the game's scripts so an Esc consumed here is not also seen by the pause menu.
    [DefaultExecutionOrder(-1000)]
    public sealed class MenuHost : MonoBehaviour
    {
        private const int WindowId = 0x4D4D454E;

        private readonly HashSet<IModFeature> failingTick = new HashSet<IModFeature>();
        private readonly HashSet<IModFeature> failingDraw = new HashSet<IModFeature>();
        private IReadOnlyList<IModFeature> features;
        private PlayerController captured;
        private Rect windowRect = new Rect(40f, 40f, 420f, 0f);

        public bool IsOpen { get; private set; }

        public static MenuHost Create(IReadOnlyList<IModFeature> features)
        {
            // HideAndDontSave keeps the object alive through scene loads and BepInEx manager cleanup.
            var go = new GameObject("PCStoreModMenu");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;

            var host = go.AddComponent<MenuHost>();
            host.features = features;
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
                    Guard(failingTick, feature, feature.Tick);
                }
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
                SettingsPanel.ConsumeInput();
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
        }

        private void Close()
        {
            IsOpen = false;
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
            ReleaseCapture();
        }

        private void OnGUI()
        {
            if (!IsOpen) return;

            windowRect = GUILayout.Window(WindowId, windowRect, DrawWindow, "Mod Menu (F1)", GUILayout.Width(windowRect.width));
        }

        private void DrawWindow(int id)
        {
            foreach (var feature in features)
            {
                feature.Enabled.Value = GUILayout.Toggle(feature.Enabled.Value, " " + feature.Title);
                if (feature.Enabled.Value)
                {
                    GUILayout.BeginVertical(GUI.skin.box);
                    Guard(failingDraw, feature, feature.DrawSettings);
                    GUILayout.EndVertical();
                }

                GUILayout.Space(6f);
            }

            GUILayout.Label("F1 or Esc to close");
            GUI.DragWindow();
        }

        private static void Guard(HashSet<IModFeature> failing, IModFeature feature, Action action)
        {
            try
            {
                action();
                failing.Remove(feature);
            }
            catch (Exception e)
            {
                if (failing.Add(feature))
                {
                    ModMenuPlugin.Log.LogError($"{feature.Title} failed: {e}");
                }
            }
        }
    }
}

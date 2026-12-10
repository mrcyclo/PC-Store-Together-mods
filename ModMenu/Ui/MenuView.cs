using System;
using System.Collections.Generic;
using PcStore;
using PcStore.Bench;
using PcStore.Frontend;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PcStoreModMenu.Ui
{
    // Lays out the menu like the game's Settings window: sidebar with one tab per feature, a paper sheet
    // with the selected feature's rows, and a footer with Done.
    internal sealed class MenuView
    {
        private const int SortingOrder = 590;
        private const float PanelWidth = 1440f;
        private const float PanelHeight = 900f;
        private const float SidebarWidth = 280f;
        private const float SheetX = 304f;
        private const float SheetY = 148f;
        private const float SheetHeight = 640f;
        private const float SheetPadding = 28f;
        private const float FooterY = 812f;

        private readonly Transform root;
        private readonly IReadOnlyList<IModFeature> features;
        private readonly Action close;
        private GameObject canvas;
        private SettingsSheet sheet;
        private int selected;

        public MenuView(Transform root, IReadOnlyList<IModFeature> features, Action close)
        {
            this.root = root;
            this.features = features;
            this.close = close;
        }

        public void Show()
        {
            Build();
        }

        public void Hide()
        {
            if (canvas != null)
            {
                UnityEngine.Object.Destroy(canvas);
            }

            canvas = null;
            sheet = null;
        }

        public void Refresh()
        {
            if (sheet == null) return;

            sheet.Refresh(ModMenuPlugin.Log);
        }

        private void Build()
        {
            Hide();
            EnsureEventSystem();

            canvas = new GameObject("Mod menu canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(root, false);
            var canvasComponent = canvas.GetComponent<Canvas>();
            canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasComponent.sortingOrder = SortingOrder;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 1000f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform scrim = SettingsPanel.Rect(canvas.transform, "Mod menu scrim", 0f, 0f, 0f, 0f);
            SettingsPanel.Fill(scrim);
            SettingsPanel.Paint(scrim, new Color(0.035f, 0.045f, 0.06f, 0.86f), true);

            RectTransform panel = SettingsPanel.Rect(scrim, "Mod menu panel", 0f, 0f, PanelWidth, PanelHeight);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            MenuStyle.RoundedFace(panel, SettingsPanel.Ink, true);

            BuildSidebar(panel);

            if (features.Count > 0)
            {
                BuildFeature(panel, features[selected]);
            }

            BuildFooter(panel);
        }

        private void BuildSidebar(RectTransform panel)
        {
            RectTransform sidebar = SettingsPanel.Rect(panel, "Mod menu sidebar", 0f, 0f, SidebarWidth, PanelHeight);
            MenuStyle.RoundedFace(sidebar, SettingsPanel.Surface);

            var session = SceneLookup.First<DevSessionStarter>(true);

            if (session != null && session.GameLogo != null)
            {
                RectTransform logoFrame = SettingsPanel.Rect(sidebar, "Game logo frame", 20f, 16f, 240f, 144f);
                FrontendUi.Logo(logoFrame, "Game logo", session.GameLogo, 0f, 0f, 240f, 144f);
            }

            TMP_Text title = SettingsPanel.Label(sidebar, "Title", "Mod Menu", 34, 28f, 170f, 224f, 58f, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            SettingsPanel.Paint(SettingsPanel.Rect(sidebar, "Navigation divider", 28f, 244f, 224f, 1f), MenuStyle.Divider);

            for (int i = 0; i < features.Count; i++)
            {
                BuildTab(sidebar, i);
            }
        }

        private void BuildTab(RectTransform sidebar, int index)
        {
            bool active = index == selected;
            Button tab = SettingsPanel.MakeButton(
                sidebar,
                "Tab " + index,
                features[index].Title,
                16f,
                272f + index * 86f,
                248f,
                72f,
                () => SelectTab(index)
            );
            MenuStyle.StyleButton(
                tab,
                active ? MenuStyle.Lavender : MenuStyle.TabIdle,
                active ? MenuStyle.LavenderBright : MenuStyle.TabHover,
                active ? MenuStyle.PaperInk : SettingsPanel.Foreground
            );

            TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = label.fontSizeMax = 24f;
            label.fontSizeMin = 22f;
            label.rectTransform.anchoredPosition = new Vector2(20f, -8f);
            label.rectTransform.sizeDelta = new Vector2(184f, 56f);

            if (active)
            {
                MenuStyle.Chevron(tab.transform, "Selected feature", 224f, 36f, 1, MenuStyle.PaperInk);
            }
        }

        private void BuildFeature(RectTransform panel, IModFeature feature)
        {
            float textX = SheetX + SheetPadding;
            float sheetWidth = PanelWidth - SheetX - 24f;
            float contentWidth = sheetWidth - SheetPadding * 2f;
            SettingsPanel.Label(panel, "Section title", feature.Title, 38, textX, 28f, contentWidth, 58f, true);
            SettingsPanel.Label(
                panel,
                "Section description",
                feature.Description,
                21,
                textX,
                87f,
                contentWidth,
                42f,
                false,
                SettingsPanel.Muted
            );

            RectTransform paper = SettingsPanel.Rect(panel, "Mod menu sheet", SheetX, SheetY, sheetWidth, SheetHeight);
            MenuStyle.RoundedFace(paper, MenuStyle.Paper, true);
            RectTransform content = SettingsPanel.Rect(paper, "Mod menu content", SheetPadding, 20f, contentWidth, SheetHeight - 40f);

            sheet = new SettingsSheet(content, contentWidth);
            sheet.Toggle("Enabled", () => feature.Enabled.Value, value => feature.Enabled.Value = value);

            try
            {
                feature.BuildSettings(sheet);
            }
            catch (Exception e)
            {
                ModMenuPlugin.Log.LogError($"{feature.Title} settings failed to build: {e}");
            }
        }

        private void BuildFooter(RectTransform panel)
        {
            float width = PanelWidth - SheetX - 24f - SheetPadding * 2f;
            RectTransform footer = SettingsPanel.Rect(panel, "Mod menu footer", SheetX + SheetPadding, FooterY, width, 64f);
            SettingsPanel.Label(
                footer,
                "Saved",
                "Changes are saved automatically. Press F1 or Esc to close.",
                20,
                0f,
                0f,
                width - 232f,
                64f,
                false,
                SettingsPanel.Muted
            );
            SettingsPanel.MakeButton(footer, "Mod menu done", "Done", width - 208f, 0f, 208f, 64f, close, true);
        }

        private void SelectTab(int index)
        {
            selected = index;
            Build();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;

            var input = new GameObject("Mod menu UI input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}

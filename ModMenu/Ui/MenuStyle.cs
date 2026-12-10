using System;
using PcStore.Frontend;
using PcStore.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PcStoreModMenu.Ui
{
    // Colors and helpers copied from the game's SettingsPanel, whose own versions are private.
    internal static class MenuStyle
    {
        public static readonly Color Paper = new Color32(245, 244, 240, 255);
        public static readonly Color PaperInk = new Color32(37, 40, 47, 255);
        public static readonly Color PaperMuted = new Color32(101, 105, 112, 255);
        public static readonly Color Rule = new Color32(220, 221, 217, 255);
        public static readonly Color Well = new Color32(234, 234, 229, 255);
        public static readonly Color Lavender = new Color32(198, 189, 222, 255);
        public static readonly Color LavenderBright = new Color32(218, 210, 236, 255);
        public static readonly Color TabIdle = new Color32(52, 61, 75, 255);
        public static readonly Color TabHover = new Color32(68, 72, 85, 255);
        public static readonly Color Divider = new Color32(74, 79, 88, 255);
        public static readonly Color SliderHover = new Color32(104, 94, 124, 255);
        public static readonly Color SliderPressed = new Color32(130, 102, 83, 255);
        public static readonly Color Disabled = new Color32(174, 176, 174, 255);

        public static Image RoundedFace(RectTransform rect, Color color, bool raycast = false)
        {
            Image image = SettingsPanel.Paint(rect, color, raycast);
            ShopStyle.Surface(image, color);
            return image;
        }

        public static Button ContentButton(
            Transform parent,
            string name,
            string label,
            float x,
            float y,
            float width,
            float height,
            Action action
        )
        {
            Button button = SettingsPanel.MakeButton(parent, name, label, x, y, width, height, action);
            StyleButton(button, Well, Lavender, PaperInk);
            return button;
        }

        public static void StyleButton(Button button, Color normal, Color highlighted, Color text)
        {
            button.targetGraphic.color = Color.white;
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.selectedColor = highlighted;
            colors.pressedColor = Color.Lerp(normal, text, 0.13f);
            colors.disabledColor = Well;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.color = text;
            }
        }

        public static void Arrow(Transform parent, string name, float x, int direction, Action action)
        {
            Button button = ContentButton(parent, name, "", x, 10f, 60f, 56f, action);
            Chevron(button.transform, "Chevron", 30f, 28f, direction, PaperInk);
        }

        public static void Chevron(Transform parent, string name, float x, float y, int direction, Color color)
        {
            for (int i = 0; i < 2; i++)
            {
                RectTransform bar = SettingsPanel.Rect(parent, name, x, y - 4f + i * 8f, 12f, 2f);
                bar.pivot = new Vector2(0.5f, 0.5f);
                bar.localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -45f : 45f) * direction);
                SettingsPanel.Paint(bar, color);
            }
        }

        public static TMP_Text ContentLabel(
            Transform parent,
            string name,
            string value,
            int size,
            float x,
            float y,
            float width,
            float height,
            bool bold = false,
            Color? color = null
        )
        {
            TMP_Text label = SettingsPanel.Label(parent, name, value, size, x, y, width, height, bold, color ?? PaperInk);
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size - 2;
            return label;
        }
    }
}

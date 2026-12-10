using System;
using System.Collections.Generic;
using BepInEx.Logging;
using PcStore.Frontend;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PcStoreModMenu.Ui
{
    // Builds rows in the style of the game's settings sheet and keeps their values current.
    public sealed class SettingsSheet
    {
        private const float RowHeight = 76f;
        private const float RowGap = 8f;
        private const int RowTextSize = 23;
        private const int HintTextSize = 21;

        private readonly RectTransform content;
        private readonly float width;
        private readonly List<Action> refreshers = new List<Action>();
        private readonly HashSet<int> failedRefreshers = new HashSet<int>();
        private float y;

        internal SettingsSheet(RectTransform content, float width)
        {
            this.content = content;
            this.width = width;
        }

        public void Heading(string text)
        {
            MenuStyle.ContentLabel(
                content,
                text + " heading",
                text,
                HintTextSize,
                0f,
                y,
                width,
                32f,
                true,
                MenuStyle.PaperMuted
            );
            y += 40f;
        }

        public void Toggle(string label, Func<bool> get, Action<bool> set)
        {
            RectTransform row = Row(label);
            float right = width - 80f;
            MenuStyle.RoundedFace(SettingsPanel.Rect(row, "Value well", right - 304f, 10f, 296f, 56f), MenuStyle.Well);
            TMP_Text value = MenuStyle.ContentLabel(row, label + " value", "", RowTextSize, right - 296f, 4f, 280f, 68f, true);
            value.alignment = TextAlignmentOptions.Center;

            void Flip()
            {
                set(!get());
            }

            MenuStyle.Arrow(row, "Previous " + label, right - 368f, -1, Flip);
            MenuStyle.Arrow(row, "Next " + label, right, 1, Flip);
            Bind(() => value.text = get() ? "On" : "Off");
        }

        // The slider works in steps, so keyboard and gamepad moves change the value by one step.
        public void Slider(
            string label,
            int min,
            int max,
            int step,
            Func<int> get,
            Action<int> set,
            Func<int, string> format
        )
        {
            RectTransform row = Row(label, width - 600f);
            float sliderX = width - 440f;
            MenuStyle.Arrow(row, "Lower " + label, sliderX - 66f, -1, () => set(Mathf.Clamp(get() - step, min, max)));
            MenuStyle.Arrow(row, "Raise " + label, sliderX + 266f, 1, () => set(Mathf.Clamp(get() + step, min, max)));
            TMP_Text value = MenuStyle.ContentLabel(row, label + " value", "", RowTextSize, width - 110f, 4f, 90f, 68f, true);
            value.alignment = TextAlignmentOptions.Right;

            Slider slider = BuildSlider(row, label, sliderX);
            slider.minValue = min / step;
            slider.maxValue = max / step;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(steps => set(Mathf.Clamp(Mathf.RoundToInt(steps) * step, min, max)));

            Bind(() =>
            {
                int current = get();
                value.text = format(current);
                slider.SetValueWithoutNotify(current / (float)step);
            });
        }

        public void Info(string label, Func<string> value)
        {
            RectTransform row = Row(label);
            TMP_Text text = MenuStyle.ContentLabel(row, label + " value", "", RowTextSize, width - 420f, 4f, 400f, 68f, true);
            text.alignment = TextAlignmentOptions.Right;
            Bind(() => text.text = value());
        }

        public void ActionRow(string name, Func<string> label, string button, Action action)
        {
            RectTransform row = SettingsPanel.Rect(content, name + " row", 0f, y, width, RowHeight);
            MenuStyle.RoundedFace(row, Color.white);
            TMP_Text text = MenuStyle.ContentLabel(row, name + " label", "", RowTextSize, 20f, 4f, width - 340f, 68f);
            MenuStyle.ContentButton(row, name + " button", button, width - 300f, 10f, 280f, 56f, action);
            Bind(() => text.text = label());
            y += RowHeight + RowGap;
        }

        public void Hint(string name, Func<string> text, float height = 64f)
        {
            TMP_Text hint = MenuStyle.ContentLabel(
                content,
                name,
                "",
                HintTextSize,
                0f,
                y,
                width,
                height,
                false,
                MenuStyle.PaperMuted
            );
            hint.alignment = TextAlignmentOptions.TopLeft;
            Bind(() => hint.text = text());
            y += height + RowGap;
        }

        // Each row refreshes on its own, so one failing value does not freeze the others.
        internal void Refresh(ManualLogSource log)
        {
            for (int i = 0; i < refreshers.Count; i++)
            {
                try
                {
                    refreshers[i]();
                }
                catch (Exception e)
                {
                    if (failedRefreshers.Add(i))
                    {
                        log.LogError("Menu row failed to update (further errors are not logged): " + e);
                    }
                }
            }
        }

        private void Bind(Action refresh)
        {
            refreshers.Add(refresh);
            refresh();
        }

        private RectTransform Row(string label)
        {
            return Row(label, width - 520f);
        }

        private RectTransform Row(string label, float labelWidth)
        {
            RectTransform row = SettingsPanel.Rect(content, label + " row", 0f, y, width, RowHeight);
            MenuStyle.RoundedFace(row, Color.white);
            MenuStyle.ContentLabel(row, label + " label", label, RowTextSize, 20f, 4f, labelWidth, 68f);
            y += RowHeight + RowGap;
            return row;
        }

        // Same parts as the game's SettingsPanel.SliderRow: track, fill and a round handle.
        private static Slider BuildSlider(RectTransform row, string label, float x)
        {
            RectTransform area = SettingsPanel.Rect(row, label + " slider", x, 0f, 260f, RowHeight);
            SettingsPanel.Paint(area, Color.clear, true);

            RectTransform track = SettingsPanel.Rect(area, "Track", 12f, 35f, 236f, 6f);
            MenuStyle.RoundedFace(track, MenuStyle.Rule);
            RectTransform fill = SettingsPanel.Rect(track, "Fill", 0f, 0f, 0f, 0f);
            SettingsPanel.Fill(fill);
            MenuStyle.RoundedFace(fill, MenuStyle.PaperInk);

            RectTransform handleArea = SettingsPanel.Rect(area, "Handle area", 12f, 23f, 236f, 30f);
            RectTransform handle = SettingsPanel.Rect(handleArea, "Handle", 0f, 0f, 24f, 0f);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = new Vector2(0f, 1f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.anchoredPosition = Vector2.zero;
            Image knob = MenuStyle.RoundedFace(handle, Color.white, true);

            Slider slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = knob;
            slider.fillRect = fill;
            slider.handleRect = handle;

            ColorBlock colors = slider.colors;
            colors.normalColor = MenuStyle.PaperInk;
            colors.highlightedColor = MenuStyle.SliderHover;
            colors.selectedColor = MenuStyle.SliderHover;
            colors.pressedColor = MenuStyle.SliderPressed;
            colors.disabledColor = MenuStyle.Disabled;
            colors.fadeDuration = 0.1f;
            slider.colors = colors;
            return slider;
        }
    }
}

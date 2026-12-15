using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Tiện ích tạo nhanh các thành phần Unity uGUI chuẩn (Canvas, Panel, TMP_Text, Button, Slider, Toggle, InputField).
    /// </summary>
    public static class UiElementFactory
    {
        public static Canvas CreateOverlayCanvas(string canvasName, int sortingOrder = 10)
        {
            GameObject obj = new GameObject(canvasName);
            Canvas canvas = obj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            obj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject panelObj = new GameObject(name);
            panelObj.transform.SetParent(parent, false);

            RectTransform rect = panelObj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image image = panelObj.AddComponent<Image>();
            image.color = color;
            return panelObj;
        }

        public static GameObject CreateCenteredCard(
            Transform parent,
            string name,
            Color color,
            float width,
            float height)
        {
            GameObject cardObj = new GameObject(name);
            cardObj.transform.SetParent(parent, false);

            RectTransform rect = cardObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;

            Image image = cardObj.AddComponent<Image>();
            image.color = color;
            return cardObj;
        }

        public static TMP_Text CreateText(
            Transform parent,
            string name,
            string content,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            float preferredHeight = 40f)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, preferredHeight);

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = content ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            LayoutElement layout = obj.AddComponent<LayoutElement>();
            layout.minHeight = preferredHeight;
            layout.preferredHeight = preferredHeight;
            return tmp;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color backgroundColor,
            Action onClick,
            float height = 56f,
            float fontSize = 24f)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, height);

            Image image = btnObj.AddComponent<Image>();
            image.color = backgroundColor;

            Button button = btnObj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick.Invoke());
            }

            LayoutElement layout = btnObj.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            GameObject textObj = new GameObject("Label");
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return button;
        }

        public static Slider CreateLabeledSlider(
            Transform parent,
            string name,
            string label,
            float initialValue,
            Action<float> onValueChanged)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 16f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 46f;
            rowLayout.preferredHeight = 46f;

            TMP_Text labelText = CreateText(row.transform, "Label", label, 22f, TextAlignmentOptions.MidlineLeft, Color.white, 40f);
            LayoutElement labelLayout = labelText.GetComponent<LayoutElement>();
            labelLayout.minWidth = 220f;
            labelLayout.preferredWidth = 220f;

            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(row.transform, false);
            RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
            sliderRect.sizeDelta = new Vector2(300f, 30f);

            LayoutElement sliderLayout = sliderObj.AddComponent<LayoutElement>();
            sliderLayout.minWidth = 280f;
            sliderLayout.preferredWidth = 300f;
            sliderLayout.minHeight = 30f;

            GameObject bgObj = CreatePanel(
                sliderObj.transform,
                "Background",
                new Color(0.22f, 0.25f, 0.3f, 1f),
                new Vector2(0f, 0.35f),
                new Vector2(1f, 0.65f),
                Vector2.zero,
                Vector2.zero);
            bgObj.name = "Background";

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.35f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.65f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            GameObject fillObj = CreatePanel(
                fillArea.transform,
                "Fill",
                new Color(0.2f, 0.72f, 0.45f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = Vector2.zero;
            handleAreaRect.offsetMax = Vector2.zero;

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handleObj.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(24f, 30f);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.color = Color.white;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillObj.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initialValue);

            if (onValueChanged != null)
            {
                slider.onValueChanged.AddListener(v => onValueChanged.Invoke(v));
            }

            return slider;
        }

        public static Toggle CreateLabeledToggle(
            Transform parent,
            string name,
            string label,
            bool initialValue,
            Action<bool> onValueChanged)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 16f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childForceExpandWidth = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 46f;
            rowLayout.preferredHeight = 46f;

            TMP_Text labelText = CreateText(row.transform, "Label", label, 22f, TextAlignmentOptions.MidlineLeft, Color.white, 40f);
            LayoutElement labelLayout = labelText.GetComponent<LayoutElement>();
            labelLayout.minWidth = 220f;
            labelLayout.preferredWidth = 220f;

            GameObject toggleObj = new GameObject("Toggle");
            toggleObj.transform.SetParent(row.transform, false);
            RectTransform toggleRect = toggleObj.AddComponent<RectTransform>();
            toggleRect.sizeDelta = new Vector2(36f, 36f);

            LayoutElement toggleLayout = toggleObj.AddComponent<LayoutElement>();
            toggleLayout.minWidth = 36f;
            toggleLayout.minHeight = 36f;

            Image bg = toggleObj.AddComponent<Image>();
            bg.color = new Color(0.25f, 0.28f, 0.34f, 1f);

            GameObject checkObj = CreatePanel(
                toggleObj.transform,
                "Checkmark",
                new Color(0.9f, 0.35f, 0.3f, 1f),
                new Vector2(0.18f, 0.18f),
                new Vector2(0.82f, 0.82f),
                Vector2.zero,
                Vector2.zero);

            Toggle toggle = toggleObj.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = checkObj.GetComponent<Image>();
            toggle.isOn = initialValue;

            if (onValueChanged != null)
            {
                toggle.onValueChanged.AddListener(v => onValueChanged.Invoke(v));
            }

            return toggle;
        }

        public static TMP_InputField CreateInputField(
            Transform parent,
            string name,
            string placeholderText,
            string defaultText)
        {
            GameObject inputObj = new GameObject(name);
            inputObj.transform.SetParent(parent, false);

            RectTransform rect = inputObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(360f, 52f);

            Image bg = inputObj.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.19f, 0.24f, 1f);

            LayoutElement layout = inputObj.AddComponent<LayoutElement>();
            layout.minHeight = 52f;
            layout.preferredHeight = 52f;

            GameObject textArea = new GameObject("TextArea");
            textArea.transform.SetParent(inputObj.transform, false);
            RectTransform areaRect = textArea.AddComponent<RectTransform>();
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(14f, 6f);
            areaRect.offsetMax = new Vector2(-14f, -6f);
            textArea.AddComponent<RectMask2D>();

            GameObject placeholderObj = new GameObject("Placeholder");
            placeholderObj.transform.SetParent(textArea.transform, false);
            RectTransform phRect = placeholderObj.AddComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = Vector2.zero;
            phRect.offsetMax = Vector2.zero;

            TextMeshProUGUI placeholderTmp = placeholderObj.AddComponent<TextMeshProUGUI>();
            placeholderTmp.text = placeholderText ?? string.Empty;
            placeholderTmp.fontSize = 22f;
            placeholderTmp.alignment = TextAlignmentOptions.MidlineLeft;
            placeholderTmp.color = new Color(0.65f, 0.68f, 0.75f, 0.7f);

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(textArea.transform, false);
            RectTransform txtRect = textObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI textTmp = textObj.AddComponent<TextMeshProUGUI>();
            textTmp.fontSize = 22f;
            textTmp.alignment = TextAlignmentOptions.MidlineLeft;
            textTmp.color = Color.white;

            TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
            inputField.textViewport = areaRect;
            inputField.textComponent = textTmp;
            inputField.placeholder = placeholderTmp;
            inputField.fontAsset = textTmp.font;
            inputField.text = defaultText ?? string.Empty;

            return inputField;
        }

        public static VerticalLayoutGroup AddVerticalLayout(GameObject target, float spacing, int padding = 24)
        {
            VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }
    }
}
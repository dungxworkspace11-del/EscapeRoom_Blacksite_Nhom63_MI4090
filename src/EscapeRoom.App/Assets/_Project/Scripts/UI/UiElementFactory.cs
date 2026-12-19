using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App.UI
{
    /// <summary>
    /// Factory tạo thành phần UI chuẩn BLACKSITE-09 theo 2 hệ ngôn ngữ thiết kế:
    /// 1) Retro CRT / Intel Ledger (Ảnh 8) cho Menu, Pause, Settings, Dialog Chatbot.
    /// 2) Iron-Framed Parchment Codex (Ảnh 9 & 7) cho Bảng Note và Sổ tay [J].
    /// Tuyệt đối không dùng UnityEngine.UI.Outline trên khung nền để tránh biến thành hộp đặc.
    /// </summary>
    public static class UiElementFactory
    {
        // Giữ tên hằng cũ để tương thích mọi nơi đang gọi, giá trị ánh xạ sang palette CRT / RPG mới
        public static readonly Color ObsidianGlassColor = new Color(7f / 255f, 16f / 255f, 24f / 255f, 0.94f);
        public static readonly Color CyanAccentColor = new Color(0.13f, 0.83f, 0.93f, 1f); // Cyber Neon Cyan
        public static readonly Color AmberAccentColor = new Color(0.86f, 0.48f, 0.14f, 1f); // Tactical Amber

        public static readonly Color CrtScreenDeepColor = new Color(5f / 255f, 12f / 255f, 18f / 255f, 0.96f);
        public static readonly Color PhosphorAmberColor = new Color(0.95f, 0.74f, 0.30f, 1f);
        public static readonly Color BoneCreamColor = new Color(0.94f, 0.97f, 0.99f, 1f);
        public static readonly Color MutedSlateColor = new Color(0.60f, 0.72f, 0.80f, 1f);
        public static readonly Color EmeraldPhosphorColor = new Color(0.20f, 0.88f, 0.60f, 1f);
        public static readonly Color HazardCrimsonColor = new Color(0.92f, 0.27f, 0.27f, 1f);
        public static readonly Color ParchmentInkColor = new Color(0.12f, 0.10f, 0.08f, 1f);
        public static readonly Color ParchmentInkMutedColor = new Color(0.32f, 0.26f, 0.21f, 1f);

        private static Sprite _cachedHorizontalGradient;
        private static Sprite _cachedWhiteSprite;

        /// <summary>
        /// Sprite trắng 2x2 dùng cho Image.Type.Filled (Unity yêu cầu có sprite để fillAmount hoạt động).
        /// </summary>
        public static Sprite WhiteSprite
        {
            get
            {
                if (_cachedWhiteSprite != null)
                {
                    return _cachedWhiteSprite;
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                tex.wrapMode = TextureWrapMode.Clamp;
                Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
                tex.SetPixels(pixels);
                tex.Apply();
                _cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
                return _cachedWhiteSprite;
            }
        }

        private static TMP_FontAsset ResolveFont(TMP_FontAsset font)
        {
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Đồng bộ giá trị Slider mà không kích hoạt event, đồng thời cập nhật nhãn phần trăm kế bên.
        /// </summary>
        public static void SyncSliderVisual(Slider slider, float value)
        {
            if (slider == null)
            {
                return;
            }

            float clamped = Mathf.Clamp(value, slider.minValue, slider.maxValue);
            slider.SetValueWithoutNotify(clamped);

            Transform row = slider.transform.parent;
            if (row != null)
            {
                Transform pctTf = row.Find("PercentValue");
                if (pctTf != null)
                {
                    TMP_Text pctTmp = pctTf.GetComponent<TMP_Text>();
                    if (pctTmp != null)
                    {
                        float norm = Mathf.Approximately(slider.maxValue, slider.minValue)
                            ? 0f
                            : (clamped - slider.minValue) / (slider.maxValue - slider.minValue);
                        pctTmp.text = $"{Mathf.RoundToInt(Mathf.Clamp01(norm) * 100f)}%";
                    }
                }
            }
        }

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

        public static Sprite CreateHorizontalGradientSprite()
        {
            if (_cachedHorizontalGradient != null)
            {
                return _cachedHorizontalGradient;
            }

            const int width = 64;
            Texture2D tex = new Texture2D(width, 2, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float alpha = Mathf.Lerp(1f, 0f, t * t);
                Color col = new Color(1f, 1f, 1f, alpha);
                tex.SetPixel(x, 0, col);
                tex.SetPixel(x, 1, col);
            }

            tex.Apply();
            _cachedHorizontalGradient = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, 2f),
                new Vector2(0.5f, 0.5f));
            return _cachedHorizontalGradient;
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

        /// <summary>
        /// Tạo thẻ Retro CRT 9-Slice (không dùng Outline nền đặc).
        /// </summary>
        public static GameObject CreateGlassCard(
            Transform parent,
            string name,
            float width,
            float height,
            Color accentColor)
        {
            GameObject cardObj = CreateCenteredCard(parent, name, Color.white, width, height);
            Image bg = cardObj.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = UiThemeSprites.CyberHudFrame;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            GameObject hairline = CreatePanel(
                cardObj.transform,
                "TopHairlineAccent",
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(22f, -10f),
                new Vector2(-22f, -8f));

            Image hairlineImg = hairline.GetComponent<Image>();
            if (hairlineImg != null)
            {
                hairlineImg.raycastTarget = false;
            }

            LayoutElement ignoreLayout = hairline.AddComponent<LayoutElement>();
            ignoreLayout.ignoreLayout = true;

            return cardObj;
        }

        public static void ApplyGlassChrome(GameObject panelObj, Color accentColor)
        {
            if (panelObj == null)
            {
                return;
            }

            Image bg = panelObj.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = UiThemeSprites.CyberHudFrame;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }
        }

        /// <summary>
        /// Cửa sổ Cyber-Cyan HUD vát góc 45° (theo ảnh mẫu), nút đóng bằng sprite CyberCloseIcon (không dùng glyph chữ).
        /// </summary>
        public static (GameObject windowRoot, Transform bodyRoot, UiPanelAnimator animator) CreateCrtWindow(
            Transform parent,
            string name,
            string title,
            float width,
            float height,
            Action onClose = null,
            TMP_FontAsset titleFont = null,
            Color? headerAccent = null)
        {
            GameObject windowRoot = CreateCenteredCard(parent, name, Color.white, width, height);
            Image frameImg = windowRoot.GetComponent<Image>();
            frameImg.sprite = UiThemeSprites.CyberHudFrame;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;

            // Top Bar (HorizontalLayoutGroup prevents any text overlap)
            GameObject topBar = CreatePanel(
                windowRoot.transform,
                "TopBar",
                Color.white,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(20f, -62f),
                new Vector2(-20f, -16f));
            Image topBarImg = topBar.GetComponent<Image>();
            topBarImg.sprite = UiThemeSprites.CyberInsetBox;
            topBarImg.type = Image.Type.Sliced;

            HorizontalLayoutGroup topH = topBar.AddComponent<HorizontalLayoutGroup>();
            topH.spacing = 10f;
            topH.padding = new RectOffset(16, 10, 4, 4);
            topH.childAlignment = TextAnchor.MiddleLeft;
            topH.childControlWidth = true;
            topH.childControlHeight = true;
            topH.childForceExpandWidth = false;
            topH.childForceExpandHeight = true;

            Color titleCol = headerAccent ?? CyanAccentColor;
            TMP_Text titleTmp = CreateText(
                topBar.transform,
                "WindowTitle",
                (title ?? string.Empty).ToUpperInvariant(),
                21f,
                TextAlignmentOptions.MidlineLeft,
                titleCol,
                34f,
                titleFont);
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 1.4f;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.overflowMode = TextOverflowModes.Ellipsis;
            LayoutElement titleL = titleTmp.GetComponent<LayoutElement>();
            titleL.flexibleWidth = 1f;

            if (onClose != null)
            {
                GameObject closeGo = new GameObject("BtnCloseX");
                closeGo.transform.SetParent(topBar.transform, false);
                LayoutElement closeL = closeGo.AddComponent<LayoutElement>();
                closeL.minWidth = 34f;
                closeL.preferredWidth = 34f;
                closeL.minHeight = 34f;
                closeL.preferredHeight = 34f;

                Image closeImg = closeGo.AddComponent<Image>();
                closeImg.sprite = UiThemeSprites.CyberCloseIcon;
                closeImg.preserveAspect = true;
                closeImg.color = Color.white;

                Button closeBtn = closeGo.AddComponent<Button>();
                ColorBlock cb = closeBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.30f, 1.15f, 1.15f, 1f);
                cb.pressedColor = new Color(0.8f, 0.7f, 0.7f, 1f);
                closeBtn.colors = cb;
                closeBtn.onClick.AddListener(() => onClose.Invoke());
            }

            // Inner Body Container
            GameObject bodyObj = new GameObject("BodyRoot");
            bodyObj.transform.SetParent(windowRoot.transform, false);
            RectTransform bodyRt = bodyObj.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(22f, 20f);
            bodyRt.offsetMax = new Vector2(-22f, -70f);

            UiPanelAnimator animator = windowRoot.AddComponent<UiPanelAnimator>();
            animator.Configure(UiPanelAnimator.TransitionStyle.CrtPowerOn, windowRoot.GetComponent<RectTransform>(), bodyObj.transform);

            return (windowRoot, bodyObj.transform, animator);
        }

        /// <summary>
        /// Tạo ô màn hình phụ lõm tối Cyber-Cyan có scanline để chứa nội dung, danh sách hoặc log.
        /// </summary>
        public static GameObject CreateCrtInsetBox(Transform parent, string name, float minHeight = -1f)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.AddComponent<RectTransform>();
            Image img = box.AddComponent<Image>();
            img.sprite = UiThemeSprites.CyberInsetBox;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            if (minHeight > 0f)
            {
                LayoutElement layout = box.AddComponent<LayoutElement>();
                layout.minHeight = minHeight;
                layout.preferredHeight = minHeight;
            }

            return box;
        }

        /// <summary>
        /// Cửa sổ Sắt Tán Đinh + Hồ Sơ RPG Codex dành RIÊNG cho Sổ tay [J].
        /// </summary>
        public static (GameObject windowRoot, Transform bodyRoot, UiPanelAnimator animator) CreateRpgParchmentWindow(
            Transform parent,
            string name,
            string title,
            string subtitle,
            float width,
            float height,
            Action onClose,
            TMP_FontAsset titleFont,
            TMP_FontAsset bodyFont,
            UiPanelAnimator.TransitionStyle animStyle = UiPanelAnimator.TransitionStyle.CrtPowerOn)
        {
            GameObject windowRoot = CreateCenteredCard(parent, name, Color.white, width, height);
            Image frameImg = windowRoot.GetComponent<Image>();
            frameImg.sprite = UiThemeSprites.RpgIronFrame;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;

            GameObject topBar = CreatePanel(
                windowRoot.transform,
                "TopBar",
                new Color(0.11f, 0.09f, 0.08f, 0.96f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(18f, -66f),
                new Vector2(-18f, -18f));
            Image topBarImg = topBar.GetComponent<Image>();
            topBarImg.sprite = UiThemeSprites.RpgButtonIdle;
            topBarImg.type = Image.Type.Sliced;

            HorizontalLayoutGroup topH = topBar.AddComponent<HorizontalLayoutGroup>();
            topH.spacing = 12f;
            topH.padding = new RectOffset(18, 10, 4, 4);
            topH.childAlignment = TextAnchor.MiddleLeft;
            topH.childControlWidth = true;
            topH.childControlHeight = true;
            topH.childForceExpandWidth = false;
            topH.childForceExpandHeight = true;

            TMP_Text titleTmp = CreateText(
                topBar.transform,
                "Title",
                (title ?? string.Empty).ToUpperInvariant(),
                22f,
                TextAlignmentOptions.MidlineLeft,
                PhosphorAmberColor,
                34f,
                titleFont);
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 1.5f;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.overflowMode = TextOverflowModes.Ellipsis;
            titleTmp.GetComponent<LayoutElement>().flexibleWidth = 1f;

            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                TMP_Text subTmp = CreateText(
                    topBar.transform,
                    "Subtitle",
                    subtitle,
                    15f,
                    TextAlignmentOptions.MidlineRight,
                    MutedSlateColor,
                    28f,
                    bodyFont);
                subTmp.textWrappingMode = TextWrappingModes.NoWrap;
                LayoutElement subL = subTmp.GetComponent<LayoutElement>();
                subL.minWidth = 220f;
                subL.preferredWidth = 290f;
            }

            if (onClose != null)
            {
                GameObject closeGo = new GameObject("BtnCloseX");
                closeGo.transform.SetParent(topBar.transform, false);
                LayoutElement closeL = closeGo.AddComponent<LayoutElement>();
                closeL.minWidth = 34f;
                closeL.preferredWidth = 34f;
                closeL.minHeight = 34f;
                closeL.preferredHeight = 34f;

                Image closeImg = closeGo.AddComponent<Image>();
                closeImg.sprite = UiThemeSprites.CyberCloseIcon;
                closeImg.preserveAspect = true;
                closeImg.color = Color.white;

                Button closeBtn = closeGo.AddComponent<Button>();
                closeBtn.onClick.AddListener(() => onClose.Invoke());
            }

            GameObject bodyObj = new GameObject("BodyRoot");
            bodyObj.transform.SetParent(windowRoot.transform, false);
            RectTransform bodyRt = bodyObj.AddComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(22f, 20f);
            bodyRt.offsetMax = new Vector2(-22f, -72f);

            UiPanelAnimator animator = windowRoot.AddComponent<UiPanelAnimator>();
            animator.Configure(animStyle, windowRoot.GetComponent<RectTransform>(), null);

            return (windowRoot, bodyObj.transform, animator);
        }

        public static GameObject CreateParchmentSurface(Transform parent, string name)
        {
            GameObject page = new GameObject(name);
            page.transform.SetParent(parent, false);
            page.AddComponent<RectTransform>();
            Image img = page.AddComponent<Image>();
            img.sprite = UiThemeSprites.ParchmentPaper;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return page;
        }

        public static GameObject CreateSpiralNoteSurface(Transform parent, string name)
        {
            GameObject page = new GameObject(name);
            page.transform.SetParent(parent, false);
            page.AddComponent<RectTransform>();
            Image img = page.AddComponent<Image>();
            img.sprite = UiThemeSprites.SpiralNotePaper;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return page;
        }

        /// <summary>
        /// Nút menu phong cách RPG có viền thép đinh tán, hoạt ảnh trượt & callback mô tả tooltip.
        /// </summary>
        public static Button CreateRpgButton(
            Transform parent,
            string name,
            string label,
            Action onClick,
            TMP_FontAsset font = null,
            float height = 52f,
            float fontSize = 20f,
            Color? idleTint = null,
            Color? hoverTint = null,
            Action onHoverEnter = null)
        {
            GameObject rowObj = new GameObject(name);
            rowObj.transform.SetParent(parent, false);

            RectTransform rowRect = rowObj.AddComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(440f, height);

            LayoutElement rowLayout = rowObj.AddComponent<LayoutElement>();
            rowLayout.minHeight = height;
            rowLayout.preferredHeight = height;

            Image frameBg = rowObj.AddComponent<Image>();
            frameBg.sprite = UiThemeSprites.CyberButtonIdle;
            frameBg.type = Image.Type.Sliced;
            Color idleBgCol = idleTint ?? Color.white;
            Color hoverBgCol = hoverTint ?? new Color(1.14f, 1.18f, 1.22f, 1f);
            frameBg.color = idleBgCol;

            Button button = rowObj.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick.Invoke());
            }

            GameObject arrowObj = new GameObject("ArrowIcon");
            arrowObj.transform.SetParent(rowObj.transform, false);
            RectTransform arrowRect = arrowObj.AddComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(0f, 0.5f);
            arrowRect.anchorMax = new Vector2(0f, 0.5f);
            arrowRect.pivot = new Vector2(0f, 0.5f);
            arrowRect.anchoredPosition = new Vector2(16f, 0f);
            arrowRect.sizeDelta = new Vector2(14f, 14f);

            Image arrowImg = arrowObj.AddComponent<Image>();
            arrowImg.sprite = UiThemeSprites.CyberChevronIcon;
            arrowImg.preserveAspect = true;
            arrowImg.color = new Color(CyanAccentColor.r, CyanAccentColor.g, CyanAccentColor.b, 0.45f);
            arrowImg.raycastTarget = false;

            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(rowObj.transform, false);
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(38f, 4f);
            labelRect.offsetMax = new Vector2(-18f, -4f);

            TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
            labelTmp.text = (label ?? string.Empty).ToUpperInvariant();
            labelTmp.fontSize = fontSize;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.color = BoneCreamColor;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
            labelTmp.overflowMode = TextOverflowModes.Ellipsis;
            labelTmp.raycastTarget = false;
            TMP_FontAsset resolvedFont = ResolveFont(font);
            if (resolvedFont != null)
            {
                labelTmp.font = resolvedFont;
            }

            MenuButtonHoverFx hoverFx = rowObj.AddComponent<MenuButtonHoverFx>();
            hoverFx.ConfigureRpg(
                frameBg,
                labelTmp,
                arrowImg,
                labelRect,
                idleBgCol,
                hoverBgCol,
                BoneCreamColor,
                CyanAccentColor,
                UiThemeSprites.CyberButtonIdle,
                UiThemeSprites.CyberButtonHover,
                onHoverEnter);

            return button;
        }

        public static Button CreateTacticalMenuButton(
            Transform parent,
            string name,
            string label,
            Action onClick,
            TMP_FontAsset font = null,
            float height = 52f,
            float fontSize = 22f)
        {
            return CreateRpgButton(parent, name, label, onClick, font, height, fontSize);
        }

        public static GameObject CreateKeycapBadge(
            Transform parent,
            string keyText,
            string actionLabel,
            TMP_FontAsset monoFont = null,
            TMP_FontAsset bodyFont = null)
        {
            GameObject badge = new GameObject($"KeyBadge_{keyText}");
            badge.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = badge.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 6f;
            hLayout.padding = new RectOffset(6, 8, 3, 3);
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            GameObject keyCap = new GameObject("KeyCap");
            keyCap.transform.SetParent(badge.transform, false);
            Image capImg = keyCap.AddComponent<Image>();
            capImg.sprite = UiThemeSprites.CyberButtonIdle;
            capImg.type = Image.Type.Sliced;
            capImg.color = Color.white;

            HorizontalLayoutGroup capPad = keyCap.AddComponent<HorizontalLayoutGroup>();
            capPad.padding = new RectOffset(8, 8, 3, 3);
            capPad.childAlignment = TextAnchor.MiddleCenter;
            capPad.childControlWidth = true;
            capPad.childControlHeight = true;
            capPad.childForceExpandWidth = false;
            capPad.childForceExpandHeight = false;

            TMP_Text keyTmp = CreateText(keyCap.transform, "Key", keyText, 13f, TextAlignmentOptions.Center, CyanAccentColor, 18f, monoFont);
            keyTmp.fontStyle = FontStyles.Bold;
            keyTmp.textWrappingMode = TextWrappingModes.NoWrap;

            if (!string.IsNullOrWhiteSpace(actionLabel))
            {
                TMP_Text actTmp = CreateText(badge.transform, "Action", actionLabel, 13f, TextAlignmentOptions.MidlineLeft, BoneCreamColor, 18f, bodyFont);
                actTmp.textWrappingMode = TextWrappingModes.NoWrap;
            }

            return badge;
        }

        public static TMP_Text CreateAutoHeightText(
            Transform parent,
            string name,
            string content,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            TMP_FontAsset font = null)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = content ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            TMP_FontAsset resolvedFont = ResolveFont(font);
            if (resolvedFont != null)
            {
                tmp.font = resolvedFont;
            }

            ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return tmp;
        }

        public static TMP_Text CreateText(
            Transform parent,
            string name,
            string content,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            float preferredHeight = 40f,
            TMP_FontAsset font = null)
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
            TMP_FontAsset resolvedFont = ResolveFont(font);
            if (resolvedFont != null)
            {
                tmp.font = resolvedFont;
            }

            LayoutElement layout = obj.AddComponent<LayoutElement>();
            layout.minHeight = preferredHeight;
            layout.preferredHeight = preferredHeight;
            return tmp;
        }

        /// <summary>
        /// Tạo nút chuẩn Retro CRT 9-slice (thay cho khối chữ nhật phẳng có Outline cũ).
        /// </summary>
        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color tintColor,
            Action onClick,
            float height = 52f,
            float fontSize = 20f,
            TMP_FontAsset font = null)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, height);

            // Convert old saturated flat colors to tasteful dark metallic tints
            bool isNeutralDark = tintColor.r + tintColor.g + tintColor.b < 0.75f;
            Color appliedTint = isNeutralDark
                ? Color.white
                : Color.Lerp(Color.white, new Color(tintColor.r * 1.15f, tintColor.g * 1.15f, tintColor.b * 1.15f, 1f), 0.35f);

            Image image = btnObj.AddComponent<Image>();
            image.sprite = UiThemeSprites.CyberButtonIdle;
            image.type = Image.Type.Sliced;
            image.color = appliedTint;

            Button button = btnObj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.14f, 0.96f, 1f);
            colors.pressedColor = new Color(0.78f, 0.76f, 0.72f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.55f);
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
            textRect.offsetMin = new Vector2(14f, 4f);
            textRect.offsetMax = new Vector2(-14f, -4f);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = BoneCreamColor;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            TMP_FontAsset resolvedFont = ResolveFont(font);
            if (resolvedFont != null)
            {
                tmp.font = resolvedFont;
            }

            return button;
        }

        public static Slider CreateLabeledSlider(
            Transform parent,
            string name,
            string label,
            float initialValue,
            Action<float> onValueChanged,
            TMP_FontAsset font = null)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 14f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 44f;
            rowLayout.preferredHeight = 44f;

            TMP_Text labelText = CreateText(row.transform, "Label", label, 18f, TextAlignmentOptions.MidlineLeft, BoneCreamColor, 36f, font);
            LayoutElement labelLayout = labelText.GetComponent<LayoutElement>();
            labelLayout.minWidth = 220f;
            labelLayout.preferredWidth = 220f;

            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(row.transform, false);
            RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
            sliderRect.sizeDelta = new Vector2(280f, 28f);

            LayoutElement sliderLayout = sliderObj.AddComponent<LayoutElement>();
            sliderLayout.minWidth = 260f;
            sliderLayout.preferredWidth = 280f;
            sliderLayout.minHeight = 28f;

            GameObject trackBg = CreatePanel(
                sliderObj.transform,
                "Background",
                Color.white,
                new Vector2(0f, 0.28f),
                new Vector2(1f, 0.72f),
                Vector2.zero,
                Vector2.zero);
            Image bgImg = trackBg.GetComponent<Image>();
            bgImg.sprite = UiThemeSprites.CrtScreenInset;
            bgImg.type = Image.Type.Sliced;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.34f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.66f);
            fillAreaRect.offsetMin = new Vector2(4f, 0f);
            fillAreaRect.offsetMax = new Vector2(-4f, 0f);

            GameObject fillObj = CreatePanel(
                fillArea.transform,
                "Fill",
                PhosphorAmberColor,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handleObj.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(16f, 26f);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.sprite = UiThemeSprites.RpgButtonHover;
            handleImg.type = Image.Type.Sliced;
            handleImg.color = BoneCreamColor;

            TMP_Text pctText = CreateText(
                row.transform,
                "PercentValue",
                $"{Mathf.RoundToInt(Mathf.Clamp01(initialValue) * 100f)}%",
                16f,
                TextAlignmentOptions.MidlineRight,
                PhosphorAmberColor,
                32f,
                font);
            pctText.fontStyle = FontStyles.Bold;
            LayoutElement pctLayout = pctText.GetComponent<LayoutElement>();
            pctLayout.minWidth = 52f;
            pctLayout.preferredWidth = 52f;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillObj.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(initialValue);

            slider.onValueChanged.AddListener(v =>
            {
                if (pctText != null)
                {
                    pctText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                }
                onValueChanged?.Invoke(v);
            });

            return slider;
        }

        public static Toggle CreateLabeledToggle(
            Transform parent,
            string name,
            string label,
            bool initialValue,
            Action<bool> onValueChanged,
            TMP_FontAsset font = null)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);

            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 14f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 44f;
            rowLayout.preferredHeight = 44f;

            TMP_Text labelText = CreateText(row.transform, "Label", label, 18f, TextAlignmentOptions.MidlineLeft, BoneCreamColor, 36f, font);
            LayoutElement labelLayout = labelText.GetComponent<LayoutElement>();
            labelLayout.minWidth = 220f;
            labelLayout.preferredWidth = 220f;

            GameObject toggleObj = new GameObject("Toggle");
            toggleObj.transform.SetParent(row.transform, false);
            RectTransform toggleRect = toggleObj.AddComponent<RectTransform>();
            toggleRect.sizeDelta = new Vector2(34f, 34f);

            LayoutElement toggleLayout = toggleObj.AddComponent<LayoutElement>();
            toggleLayout.minWidth = 34f;
            toggleLayout.minHeight = 34f;

            Image bg = toggleObj.AddComponent<Image>();
            bg.sprite = UiThemeSprites.CrtScreenInset;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            GameObject checkObj = CreatePanel(
                toggleObj.transform,
                "Checkmark",
                PhosphorAmberColor,
                new Vector2(0.22f, 0.22f),
                new Vector2(0.78f, 0.78f),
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
            string defaultText,
            TMP_FontAsset font = null)
        {
            GameObject inputObj = new GameObject(name);
            inputObj.transform.SetParent(parent, false);

            RectTransform rect = inputObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(360f, 52f);

            Image bg = inputObj.AddComponent<Image>();
            bg.sprite = UiThemeSprites.CrtScreenInset;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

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
            placeholderTmp.fontSize = 20f;
            placeholderTmp.alignment = TextAlignmentOptions.MidlineLeft;
            placeholderTmp.color = new Color(0.65f, 0.68f, 0.75f, 0.7f);
            TMP_FontAsset resolvedPlaceholderFont = ResolveFont(font);
            if (resolvedPlaceholderFont != null)
            {
                placeholderTmp.font = resolvedPlaceholderFont;
            }

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(textArea.transform, false);
            RectTransform txtRect = textObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI textTmp = textObj.AddComponent<TextMeshProUGUI>();
            textTmp.fontSize = 20f;
            textTmp.alignment = TextAlignmentOptions.MidlineLeft;
            textTmp.color = BoneCreamColor;
            TMP_FontAsset resolvedTextFont = ResolveFont(font);
            if (resolvedTextFont != null)
            {
                textTmp.font = resolvedTextFont;
            }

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

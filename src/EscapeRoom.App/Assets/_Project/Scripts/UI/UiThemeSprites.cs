using System;
using UnityEngine;

namespace EscapeRoom.App.UI
{
    public enum CompanionMood
    {
        Calm = 0,
        Hint = 1,
        Alert = 2,
        Solved = 3,
        StaticSignal = 4
    }

    /// <summary>
    /// Kho Sprite 9-Slice procedural chuẩn Retro CRT / Intel Ledger (Ảnh 8)
    /// và Khung Sắt Tán Đinh / Giấy Hồ Sơ Cổ RPG Codex (Ảnh 7 & 9).
    /// Tự sinh sắc nét một lần và cache trong bộ nhớ nên chạy ngay cả khi chưa chạy Editor Builder.
    /// </summary>
    public static class UiThemeSprites
    {
        private static Sprite _crtFrame;
        private static Sprite _crtInset;
        private static Sprite _crtCloseBtn;
        private static Sprite _hazardStripe;
        private static Sprite _rpgIronFrame;
        private static Sprite _parchmentPaper;
        private static Sprite _spiralNotePaper;
        private static Sprite _rpgButtonIdle;
        private static Sprite _rpgButtonHover;
        private static Sprite _cyberHudFrame;
        private static Sprite _cyberInsetBox;
        private static Sprite _cyberDialogFrame;
        private static Sprite _cyberButtonIdle;
        private static Sprite _cyberButtonHover;
        private static Sprite _cyberCloseIcon;
        private static Sprite _cyberChevronIcon;
        private static Sprite _portraitCalm;
        private static Sprite _portraitHint;
        private static Sprite _portraitAlert;
        private static Sprite _portraitSolved;
        private static Sprite _portraitStatic;

        public static Sprite CrtTerminalFrame => _crtFrame != null ? _crtFrame : (_crtFrame = BuildCrtTerminalFrame());
        public static Sprite CrtScreenInset => _crtInset != null ? _crtInset : (_crtInset = BuildCrtScreenInset());
        public static Sprite CrtCloseButton => _crtCloseBtn != null ? _crtCloseBtn : (_crtCloseBtn = BuildCrtCloseButton());
        public static Sprite HazardStripe => _hazardStripe != null ? _hazardStripe : (_hazardStripe = BuildHazardStripe());
        public static Sprite RpgIronFrame => _rpgIronFrame != null ? _rpgIronFrame : (_rpgIronFrame = BuildRpgIronFrame());
        public static Sprite ParchmentPaper => _parchmentPaper != null ? _parchmentPaper : (_parchmentPaper = BuildParchmentPaper());
        public static Sprite SpiralNotePaper => _spiralNotePaper != null ? _spiralNotePaper : (_spiralNotePaper = BuildSpiralNotePaper());
        public static Sprite RpgButtonIdle => _rpgButtonIdle != null ? _rpgButtonIdle : (_rpgButtonIdle = BuildRpgButton(isHover: false));
        public static Sprite RpgButtonHover => _rpgButtonHover != null ? _rpgButtonHover : (_rpgButtonHover = BuildRpgButton(isHover: true));

        public static Sprite CyberHudFrame => _cyberHudFrame != null ? _cyberHudFrame : (_cyberHudFrame = BuildCyberHudFrame());
        public static Sprite CyberInsetBox => _cyberInsetBox != null ? _cyberInsetBox : (_cyberInsetBox = BuildCyberInsetBox());
        public static Sprite CyberDialogFrame => _cyberDialogFrame != null ? _cyberDialogFrame : (_cyberDialogFrame = BuildCyberDialogFrame());
        public static Sprite CyberButtonIdle => _cyberButtonIdle != null ? _cyberButtonIdle : (_cyberButtonIdle = BuildCyberButton(isHover: false));
        public static Sprite CyberButtonHover => _cyberButtonHover != null ? _cyberButtonHover : (_cyberButtonHover = BuildCyberButton(isHover: true));
        public static Sprite CyberCloseIcon => _cyberCloseIcon != null ? _cyberCloseIcon : (_cyberCloseIcon = BuildCyberCloseIcon());
        public static Sprite CyberChevronIcon => _cyberChevronIcon != null ? _cyberChevronIcon : (_cyberChevronIcon = BuildCyberChevronIcon());

        public static Sprite GetCompanionPortrait(CompanionMood mood)
        {
            switch (mood)
            {
                case CompanionMood.Hint:
                    return _portraitHint != null ? _portraitHint : (_portraitHint = BuildCompanionPortrait(new Color(0.13f, 0.88f, 0.96f, 1f), isAlert: false, isHappy: false, isStatic: false));
                case CompanionMood.Alert:
                    return _portraitAlert != null ? _portraitAlert : (_portraitAlert = BuildCompanionPortrait(new Color(0.96f, 0.28f, 0.28f, 1f), isAlert: true, isHappy: false, isStatic: false));
                case CompanionMood.Solved:
                    return _portraitSolved != null ? _portraitSolved : (_portraitSolved = BuildCompanionPortrait(new Color(0.24f, 0.92f, 0.60f, 1f), isAlert: false, isHappy: true, isStatic: false));
                case CompanionMood.StaticSignal:
                    return _portraitStatic != null ? _portraitStatic : (_portraitStatic = BuildCompanionPortrait(new Color(0.94f, 0.65f, 0.20f, 1f), isAlert: false, isHappy: false, isStatic: true));
                default:
                    return _portraitCalm != null ? _portraitCalm : (_portraitCalm = BuildCompanionPortrait(new Color(0.20f, 0.84f, 0.94f, 1f), isAlert: false, isHappy: false, isStatic: false));
            }
        }

        private static Sprite BuildCrtTerminalFrame()
        {
            const int S = 128;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color baseSteel = Hex("#13161B");
            Color outerEdge = Hex("#060709");
            Color innerRim = Hex("#2E3440");
            Color brassLine = Hex("#7A6130");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float grain = HashNoise(x, y) * 0.018f - 0.009f;
                    Color c;

                    if (d < 2) c = outerEdge;
                    else if (d < 4) c = innerRim;
                    else if (d < 7) c = Hex("#1B1F27");
                    else if (d == 8) c = brassLine;
                    else c = OffsetColor(baseSteel, grain);

                    tex.SetPixel(x, y, c);
                }
            }

            // 4 corner rivet bolts
            DrawRivet(tex, 13, 13);
            DrawRivet(tex, S - 14, 13);
            DrawRivet(tex, 13, S - 14);
            DrawRivet(tex, S - 14, S - 14);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
        }

        private static Sprite BuildCrtScreenInset()
        {
            const int S = 96;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color screenDeep = Hex("#080A0D");
            Color topShadow = Hex("#030405");
            Color botHighlight = Hex("#262B34");
            Color innerBevel = Hex("#151920");

            for (int y = 0; y < S; y++)
            {
                bool scanline = (y % 3) == 0;
                for (int x = 0; x < S; x++)
                {
                    Color c;
                    if (x < 2 || y > S - 3) c = topShadow;
                    else if (x > S - 3 || y < 2) c = botHighlight;
                    else if (x < 4 || x > S - 5 || y < 4 || y > S - 5) c = innerBevel;
                    else
                    {
                        float nx = (x - S * 0.5f) / (S * 0.5f);
                        float ny = (y - S * 0.5f) / (S * 0.5f);
                        float glow = Mathf.Clamp01(1f - (nx * nx + ny * ny) * 0.55f);
                        c = Color.Lerp(screenDeep, Hex("#10141A"), glow * 0.65f);
                        if (scanline)
                        {
                            c = OffsetColor(c, -0.015f);
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        }

        private static Sprite BuildCrtCloseButton()
        {
            const int S = 48;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color core = Hex("#7A1B1B");
            Color frame = Hex("#1D2129");
            Color brightRim = Hex("#B83A3A");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    Color c;
                    if (d < 2) c = Hex("#08090B");
                    else if (d < 5) c = frame;
                    else if (d == 5) c = brightRim;
                    else c = core;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        }

        private static Sprite BuildHazardStripe()
        {
            const int W = 64;
            const int H = 16;
            Texture2D tex = CreateTex(W, H, FilterMode.Point);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color dark = Hex("#111317");
            Color gold = Hex("#C68B2C");

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int band = ((x + y) / 8) % 2;
                    tex.SetPixel(x, y, band == 0 ? dark : gold);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRpgIronFrame()
        {
            const int S = 160;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color ironDark = Hex("#1D1916");
            Color ironMid = Hex("#352D27");
            Color ironHighlight = Hex("#5A4B40");
            Color innerVoid = Hex("#120F0D");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float grain = HashNoise(x, y) * 0.025f - 0.012f;
                    bool inCornerBracket = (x < 26 || x >= S - 26) && (y < 26 || y >= S - 26);

                    Color c;
                    if (d < 2) c = Hex("#0B0908");
                    else if (d < 5) c = ironHighlight;
                    else if (d < 14) c = OffsetColor(inCornerBracket ? Hex("#463A31") : ironMid, grain);
                    else if (d < 17) c = ironDark;
                    else c = OffsetColor(innerVoid, grain * 0.5f);

                    tex.SetPixel(x, y, c);
                }
            }

            DrawRivet(tex, 10, 10);
            DrawRivet(tex, S - 11, 10);
            DrawRivet(tex, 10, S - 11);
            DrawRivet(tex, S - 11, S - 11);
            DrawRivet(tex, S / 2, 9);
            DrawRivet(tex, S / 2, S - 10);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
        }

        private static Sprite BuildParchmentPaper()
        {
            const int S = 160;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color paperBase = Hex("#D6C8B2");
            Color paperEdge = Hex("#A9967B");
            Color inkLine = Hex("#5D4F3E");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float grain = HashNoise(x * 2, y * 2) * 0.032f - 0.016f;
                    float edgeFactor = Mathf.Clamp01(1f - d / 22f);

                    Color c = Color.Lerp(paperBase, paperEdge, edgeFactor * 0.72f);
                    c = OffsetColor(c, grain);

                    if (d < 2)
                    {
                        c = Hex("#3A3127");
                    }
                    else if (d == 8 || d == 11)
                    {
                        c = Color.Lerp(c, inkLine, d == 8 ? 0.65f : 0.35f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
        }

        private static Sprite BuildSpiralNotePaper()
        {
            const int W = 192;
            const int H = 192;
            Texture2D tex = CreateTex(W, H, FilterMode.Bilinear);
            Color pageColor = Hex("#E2D9C9");
            Color lineColor = Hex("#BEB39F");
            Color marginColor = Hex("#A65C56");
            Color punchShadow = Hex("#241F1B");

            for (int y = 0; y < H; y++)
            {
                bool isRuled = (y > 24 && y < H - 24 && (y % 18) == 0);
                for (int x = 0; x < W; x++)
                {
                    float grain = HashNoise(x, y) * 0.02f - 0.01f;
                    Color c = OffsetColor(pageColor, grain);

                    if (x < 2 || x > W - 3 || y < 2 || y > H - 3)
                    {
                        c = Hex("#3D352E");
                    }
                    else if (x == 28)
                    {
                        c = Color.Lerp(c, marginColor, 0.55f);
                    }
                    else if (isRuled && x > 22 && x < W - 12)
                    {
                        c = lineColor;
                    }

                    // Edge shading
                    if (x < 10)
                    {
                        c = OffsetColor(c, -0.04f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Spiral notebook punch holes along left margin
            for (int py = 18; py < H - 14; py += 18)
            {
                DrawCircle(tex, 12, py, 4, punchShadow, Hex("#7B7164"));
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(34, 24, 20, 24));
        }

        private static Sprite BuildRpgButton(bool isHover)
        {
            const int W = 128;
            const int H = 48;
            Texture2D tex = CreateTex(W, H, FilterMode.Bilinear);
            Color fill = isHover ? Hex("#2C2416") : Hex("#171A21");
            Color borderOuter = Hex("#07080A");
            Color borderInner = isHover ? Hex("#E5B654") : Hex("#424A58");
            Color topGloss = isHover ? Hex("#F3CB72") : Hex("#262C36");

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int dx = Mathf.Min(x, W - 1 - x);
                    int dy = Mathf.Min(y, H - 1 - y);
                    int d = Mathf.Min(dx, dy);
                    Color c;

                    if (d < 2) c = borderOuter;
                    else if (d < 4) c = borderInner;
                    else if (y == H - 5) c = topGloss;
                    else c = OffsetColor(fill, HashNoise(x, y) * 0.015f - 0.007f);

                    tex.SetPixel(x, y, c);
                }
            }

            DrawRivet(tex, 9, H / 2);
            DrawRivet(tex, W - 10, H / 2);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18, 10, 18, 10));
        }

        private static Sprite BuildCyberHudFrame()
        {
            const int S = 128;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(7f / 255f, 16f / 255f, 24f / 255f, 0.94f);
            Color cyanBright = Hex("#22D3EE");
            Color cyanMid = Hex("#0E7490");
            Color innerGap = new Color(4f / 255f, 10f / 255f, 15f / 255f, 0.96f);

            const int tlCut = 12;
            const int brCut = 12;
            const int trCut = 6;
            const int blCut = 6;

            for (int y = 0; y < S; y++)
            {
                bool scan = (y % 4) == 0;
                for (int x = 0; x < S; x++)
                {
                    int dTL = (S - 1 - y) + x;
                    int dBR = y + (S - 1 - x);
                    int dTR = (S - 1 - y) + (S - 1 - x);
                    int dBL = y + x;

                    if (dTL < tlCut || dBR < brCut || dTR < trCut || dBL < blCut)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    int edge = Mathf.Min(
                        Mathf.Min(x, S - 1 - x),
                        Mathf.Min(y, S - 1 - y));
                    int chamferEdge = Mathf.Min(
                        Mathf.Min(dTL - tlCut, dBR - brCut),
                        Mathf.Min(dTR - trCut, dBL - blCut));
                    int d = Mathf.Min(edge, chamferEdge);

                    Color c;
                    if (d < 2) c = cyanBright;
                    else if (d < 5) c = innerGap;
                    else if (d == 5) c = cyanMid;
                    else
                    {
                        c = scan ? OffsetColor(fill, -0.01f) : fill;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
        }

        private static Sprite BuildCyberInsetBox()
        {
            const int S = 96;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(5f / 255f, 12f / 255f, 18f / 255f, 0.96f);
            Color rimOuter = Hex("#155E75");
            Color rimInner = Hex("#0B2A38");
            const int cut = 5;

            for (int y = 0; y < S; y++)
            {
                bool scan = (y % 3) == 0;
                for (int x = 0; x < S; x++)
                {
                    int dTL = (S - 1 - y) + x;
                    int dBR = y + (S - 1 - x);
                    int dTR = (S - 1 - y) + (S - 1 - x);
                    int dBL = y + x;

                    if (dTL < cut || dBR < cut || dTR < cut || dBL < cut)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    int edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    int chamfer = Mathf.Min(Mathf.Min(dTL - cut, dBR - cut), Mathf.Min(dTR - cut, dBL - cut));
                    int d = Mathf.Min(edge, chamfer);

                    Color c;
                    if (d < 2) c = rimOuter;
                    else if (d == 2) c = rimInner;
                    else c = scan ? OffsetColor(fill, -0.012f) : fill;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
        }

        private static Sprite BuildCyberDialogFrame()
        {
            const int W = 256;
            const int H = 128;
            Texture2D tex = CreateTex(W, H, FilterMode.Bilinear);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(6f / 255f, 15f / 255f, 23f / 255f, 0.95f);
            Color cyanBright = Hex("#22D3EE");
            Color cyanGlow = Hex("#67E8F9");
            Color cyanMid = Hex("#0E7490");
            const int tlCut = 16;
            const int brCut = 16;
            const int trCut = 6;
            const int blCut = 6;

            for (int y = 0; y < H; y++)
            {
                bool scan = (y % 4) == 0;
                for (int x = 0; x < W; x++)
                {
                    int dTL = (H - 1 - y) + x;
                    int dBR = y + (W - 1 - x);
                    int dTR = (H - 1 - y) + (W - 1 - x);
                    int dBL = y + x;

                    if (dTL < tlCut || dBR < brCut || dTR < trCut || dBL < blCut)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    int edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    int chamfer = Mathf.Min(Mathf.Min(dTL - tlCut, dBR - brCut), Mathf.Min(dTR - trCut, dBL - blCut));
                    int d = Mathf.Min(edge, chamfer);

                    Color c;
                    if (d < 2) c = cyanBright;
                    else if (d < 5) c = fill;
                    else if (d == 5) c = cyanMid;
                    else c = scan ? OffsetColor(fill, -0.01f) : fill;

                    // Tech notch bars on top & bottom center-left
                    if ((y >= H - 5 && y <= H - 2 && x >= 74 && x <= 112) ||
                        (y >= 2 && y <= 5 && x >= W - 82 && x <= W - 36))
                    {
                        c = cyanGlow;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(36, 26, 36, 26));
        }

        private static Sprite BuildCyberButton(bool isHover)
        {
            const int W = 160;
            const int H = 52;
            Texture2D tex = CreateTex(W, H, FilterMode.Bilinear);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color border = isHover ? Hex("#67E8F9") : Hex("#22D3EE");
            Color fillA = isHover ? new Color(25f / 255f, 75f / 255f, 92f / 255f, 0.96f) : new Color(20f / 255f, 42f / 255f, 52f / 255f, 0.92f);
            Color fillB = isHover ? new Color(34f / 255f, 98f / 255f, 120f / 255f, 0.96f) : new Color(26f / 255f, 54f / 255f, 66f / 255f, 0.92f);
            const int cut = 11;

            for (int y = 0; y < H; y++)
            {
                Color rowFill = ((y / 3) % 2 == 0) ? fillA : fillB;
                for (int x = 0; x < W; x++)
                {
                    int dTL = (H - 1 - y) + x;
                    int dBR = y + (W - 1 - x);
                    if (dTL < cut || dBR < cut)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    int edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    int chamfer = Mathf.Min(dTL - cut, dBR - cut);
                    int d = Mathf.Min(edge, chamfer);

                    Color c;
                    if (d < 2) c = border;
                    else if (d < 4) c = new Color(fillA.r * 0.6f, fillA.g * 0.6f, fillA.b * 0.6f, 0.95f);
                    else c = rowFill;

                    // Pixel-tech diagonal dots in top-left & bottom-right chamfer zones
                    if ((dTL >= cut + 4 && dTL <= cut + 7 && x < 16 && y > H - 16 && ((x + y) % 3 == 0)) ||
                        (dBR >= cut + 4 && dBR <= cut + 7 && x > W - 16 && y < 16 && ((x + y) % 3 == 0)))
                    {
                        c = border;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 14, 24, 14));
        }

        private static Sprite BuildCyberCloseIcon()
        {
            const int S = 48;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color fill = Hex("#241116");
            Color rim = Hex("#EF4444");
            Color xCol = Hex("#FCA5A5");

            for (int y = 0; y < S; y++)
            {
                bool scan = (y % 3) == 0;
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    Color c = d < 2 ? rim : (scan ? OffsetColor(fill, -0.02f) : fill);

                    if (x >= 13 && x <= S - 14 && y >= 13 && y <= S - 14)
                    {
                        int d1 = Mathf.Abs(x - y);
                        int d2 = Mathf.Abs(x - (S - 1 - y));
                        if (d1 <= 2 || d2 <= 2)
                        {
                            c = xCol;
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCyberChevronIcon()
        {
            const int S = 24;
            Texture2D tex = CreateTex(S, S, FilterMode.Bilinear);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color cyan = Hex("#22D3EE");

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int dy = Mathf.Abs(y - 12);
                    int targetX = 16 - dy;
                    bool onChevron = dy <= 7 && x >= targetX - 2 && x <= targetX + 1;
                    tex.SetPixel(x, y, onChevron ? cyan : clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCompanionPortrait(Color visorColor, bool isAlert, bool isHappy, bool isStatic)
        {
            const int S = 48;
            Texture2D tex = CreateTex(S, S, FilterMode.Point);
            Color bg = Hex("#060D12");
            Color helmet = Hex("#1F2C38");
            Color helmetShade = Hex("#121A22");
            Color visorDark = Color.Lerp(visorColor, Color.black, 0.55f);

            for (int y = 0; y < S; y++)
            {
                bool scan = (y % 2) == 0;
                for (int x = 0; x < S; x++)
                {
                    Color c = scan ? OffsetColor(bg, -0.01f) : bg;

                    if (x < 2 || x >= S - 2 || y < 2 || y >= S - 2)
                    {
                        c = Hex("#1B4D5E");
                    }
                    else
                    {
                        if (y >= 3 && y <= 14 && x >= 10 && x <= 37)
                        {
                            c = (x < 14 || x > 33) ? helmetShade : helmet;
                        }

                        float dx = (x - 23.5f) / 11f;
                        float dy = (y - 26f) / 12f;
                        float dist = dx * dx + dy * dy;
                        if (dist <= 1f)
                        {
                            c = dist > 0.72f ? helmetShade : helmet;
                        }

                        if (x >= 35 && x <= 38 && y >= 22 && y <= 38)
                        {
                            c = Hex("#4B6478");
                        }
                        if (x >= 35 && x <= 38 && y >= 39 && y <= 41)
                        {
                            c = visorColor;
                        }

                        if (y >= 22 && y <= 30 && x >= 15 && x <= 32)
                        {
                            c = (y == 22 || y == 30 || x == 15 || x == 32) ? visorDark : visorColor;

                            if (isStatic && ((x + y * 3) % 5 == 0))
                            {
                                c = OffsetColor(c, -0.35f);
                            }
                            else if (isAlert && x >= 22 && x <= 25 && (y >= 25 && y <= 28 || y == 23))
                            {
                                c = Color.white;
                            }
                            else if (isHappy && ((x >= 18 && x <= 20) || (x >= 27 && x <= 29)) && y >= 26 && y <= 28)
                            {
                                c = Color.white;
                            }
                            else if (!isAlert && !isHappy && ((x >= 18 && x <= 20) || (x >= 27 && x <= 29)) && y >= 25 && y <= 27)
                            {
                                c = Color.white;
                            }
                        }

                        if (isStatic && HashNoise(x * 7, y * 11) > 0.86f)
                        {
                            c = Color.Lerp(c, visorColor, 0.55f);
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D CreateTex(int w, int h, FilterMode filter)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = filter;
            return tex;
        }

        private static void DrawRivet(Texture2D tex, int cx, int cy)
        {
            DrawCircle(tex, cx, cy, 3, Hex("#4E545F"), Hex("#14171D"));
            if (cx - 1 >= 0 && cy + 1 < tex.height)
            {
                tex.SetPixel(cx - 1, cy + 1, Hex("#8991A0"));
            }
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int r, Color inner, Color rim)
        {
            int r2 = r * r;
            int rim2 = (r + 1) * (r + 1);
            for (int dy = -r - 1; dy <= r + 1; dy++)
            {
                int py = cy + dy;
                if (py < 0 || py >= tex.height) continue;
                for (int dx = -r - 1; dx <= r + 1; dx++)
                {
                    int px = cx + dx;
                    if (px < 0 || px >= tex.width) continue;
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= r2) tex.SetPixel(px, py, inner);
                    else if (d2 <= rim2) tex.SetPixel(px, py, rim);
                }
            }
        }

        private static float HashNoise(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 255) / 255f;
        }

        private static Color OffsetColor(Color c, float delta)
        {
            return new Color(
                Mathf.Clamp01(c.r + delta),
                Mathf.Clamp01(c.g + delta),
                Mathf.Clamp01(c.b + delta),
                c.a);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color col) ? col : Color.gray;
        }
    }
}

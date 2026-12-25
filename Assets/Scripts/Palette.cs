using System;
using UnityEngine;

namespace Schloss
{
    /// <summary>
    /// Single source of truth for the Storybook Pastel Fairytale palette and procedural textures.
    /// Art Bible:
    ///   Style: "Soft pastel storybook toybox diorama: rounded forms, warm sunlit tiers, 2.5D illustrated paper-cutout characters."
    ///   Mood:  "Sunlit morning fairytale sky with rosy bounce shadows; glowing golden lamps & fairy wand in Starlight mode."
    /// </summary>
    public static class Palette
    {
        public static readonly Color GrassLight     = Hex("#80D468");
        public static readonly Color GrassDark      = Hex("#55AE4C");
        public static readonly Color FlowerPink     = Hex("#FF72B6");
        public static readonly Color FlowerRose     = Hex("#F0529F");
        public static readonly Color FlowerSoft     = Hex("#FF92D0");
        public static readonly Color FlowerCream    = Hex("#FFF4FA");
        public static readonly Color CobbleBase     = Hex("#D9B294");
        public static readonly Color CobbleStoneA   = Hex("#F7E3D0");
        public static readonly Color CobbleStoneB   = Hex("#ECD0BA");
        public static readonly Color CobbleStroke   = Hex("#9C6852");
        public static readonly Color CourtyardCream = Hex("#F2DCE6");
        public static readonly Color CourtyardBlush = Hex("#E6B5CB");
        public static readonly Color CrystalA       = Hex("#D7C2FA");
        public static readonly Color CrystalB       = Hex("#B596F2");
        public static readonly Color CrystalPink    = Hex("#FFC2E9");
        public static readonly Color CarpetRose     = Hex("#EC4899");
        public static readonly Color CarpetInner    = Hex("#FF70B2");
        public static readonly Color WaterLight     = Hex("#58C6F5");
        public static readonly Color WaterDeep      = Hex("#36A3DC");
        public static readonly Color WaterFoam      = Hex("#EBFBFF");

        public static readonly Color CliffRose      = Hex("#DC98B2");
        public static readonly Color CliffAccent    = Hex("#C9809D");
        public static readonly Color CliffPlinth    = Hex("#BC7191");
        public static readonly Color StepMarble     = Hex("#F2C9DD");
        public static readonly Color SoilMound      = Hex("#C88C6E");
        public static readonly Color StemGreen      = Hex("#58B86F");

        public static readonly Color CastleCream    = Hex("#FFF0F6");
        public static readonly Color CastleTrim     = Hex("#FFB8D9");
        public static readonly Color CastleRoof     = Hex("#EC4899");
        public static readonly Color CastleFlag     = Hex("#FF70B8");
        public static readonly Color GateGoldGlow   = Hex("#FFE68C");
        public static readonly Color WindowWarm     = Hex("#FFEAA0");
        public static readonly Color GoldAccent     = Hex("#FFD166");
        public static readonly Color GoldEmissive   = Hex("#FFAA22");

        public static readonly Color BlockPink      = Hex("#FF9AD5");
        public static readonly Color BlockAqua      = Hex("#9BE7FF");
        public static readonly Color BlockLavender  = Hex("#D4A5FF");
        public static readonly Color BlockGold      = Hex("#FFD166");

        public static readonly Color SkyMorning     = Hex("#AEE0FF");
        public static readonly Color FogMorning     = Hex("#D4EDFF");
        public static readonly Color SunMorning     = Hex("#FFF0D4");
        public static readonly Color HemiGroundMorn = Hex("#B86F90");

        public static readonly Color SkySunset      = Hex("#FFC9B8");
        public static readonly Color FogSunset      = Hex("#FFD7CB");
        public static readonly Color SunSunset      = Hex("#FFBC80");
        public static readonly Color HemiGroundSun  = Hex("#E598B5");

        public static readonly Color SkyStarlight   = Hex("#272252");
        public static readonly Color FogStarlight   = Hex("#312A66");
        public static readonly Color SunStarlight   = Hex("#CAD6FF");
        public static readonly Color HemiSkyStar    = Hex("#8AA4FF");
        public static readonly Color HemiGroundStar = Hex("#643C7A");
        public static readonly Color StarTint       = Hex("#FFF6C8");
        public static readonly Color WandLight      = Hex("#FFE08A");

        public static readonly Color CloudWhite     = Hex("#FFF6FB");
        public static readonly Color ShadowTint     = Hex("#5C2848");
        public static readonly Color PureWhite      = Hex("#FFFFFF");
        public static readonly Color RibbonPink     = Hex("#FF6FB5");
        public static readonly Color RibbonGlow     = Hex("#FF4298");
        public static readonly Color RimCool        = Hex("#9DD9FF");

        public static readonly Color UiCream        = Hex("#FFFAF4");
        public static readonly Color UiPinkSoft     = Hex("#FFE6F2");
        public static readonly Color UiPinkMid      = Hex("#FF8DC4");
        public static readonly Color UiPinkDeep     = Hex("#D93B88");
        public static readonly Color UiPinkPressed  = Hex("#EC4096");
        public static readonly Color UiInk          = Hex("#4F263C");
        public static readonly Color UiPipEmpty     = Hex("#F5D2E4");
        public static readonly Color UiPipFilled    = Hex("#FF4DA6");
        public static readonly Color UiCrownEmpty   = Hex("#FFF1C2");
        public static readonly Color UiCrownFilled  = Hex("#FFD166");
        public static readonly Color UiOverlayShade = new Color(0.24f, 0.10f, 0.19f, 0.56f);

        public static readonly Color[] Rainbow =
        {
            Hex("#FF85C0"),
            Hex("#FFBE76"),
            Hex("#FFE66D"),
            Hex("#9BE79B"),
            Hex("#87E0FF"),
            Hex("#C99EFF"),
        };

        public static readonly Color BubblePink     = Hex("#FFD1EA");
        public static readonly Color BubbleAqua     = Hex("#C7F1FF");
        public static readonly Color BubbleGold     = Hex("#FFF2B3");
        public static readonly Color BubbleLavender = Hex("#E2C9FF");

        public static readonly Color[] BubbleTints =
        {
            BubblePink,
            BubbleAqua,
            BubbleGold,
            BubbleLavender,
        };

        public static readonly Color[] ParticleRose   = { Hex("#FF4DA6"), Hex("#FF9EC9"), Hex("#FFD166") };
        public static readonly Color[] ParticleHearts = { Hex("#FF5CA8"), Hex("#70C8FF"), Hex("#FFD166") };
        public static readonly Color[] ParticleOwley  = { Hex("#FFD83D"), Hex("#E62E3D"), Hex("#FFF6C8") };
        public static readonly Color[] ParticlePetals = { Hex("#FF9EC9"), Hex("#FFD166"), Hex("#FFF0F6") };
        public static readonly Color[] ParticleWater  = { Hex("#87E0FF"), Hex("#FFFFFF"), Hex("#68D0FA") };

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return new Color(1f, 0.6f, 0.8f, 1f);
        }

        public static Color OutfitAccent(OutfitId id)
        {
            switch (id)
            {
                case OutfitId.rose_sundress:  return Hex("#FF8EC3");
                case OutfitId.fairy_tutu:     return Hex("#FF69B4");
                case OutfitId.unicorn_gown:   return Hex("#C88CFF");
                case OutfitId.starlight_gown: return Hex("#FFD166");
                case OutfitId.crown_gown:     return Hex("#FF4DA6");
                default:                      return Hex("#FF5D6C");
            }
        }

        public static Texture2D MakeSquareTileTexture(TileKind kind)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[S * S];

            for (int y = 0; y < S; y++)
            {
                float ny = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float nx = x / (float)(S - 1);
                    Color col = SampleTilePixel(kind, x, y, nx, ny, S);
                    pixels[y * S + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Color SampleTilePixel(TileKind kind, int x, int y, float nx, float ny, int S)
        {
            bool edge = x < 4 || x >= S - 4 || y < 4 || y >= S - 4;
            switch (kind)
            {
                case TileKind.Grass:
                case TileKind.Flower:
                {
                    Color c = Color.Lerp(GrassLight, GrassDark, (nx + ny) * 0.5f);
                    float tuft = Mathf.Sin(nx * 18f + ny * 9f) * Mathf.Cos(ny * 15f - nx * 7f);
                    if (tuft > 0.6f) c = Color.Lerp(c, PureWhite, 0.14f);
                    else if (tuft < -0.6f) c = Color.Lerp(c, GrassDark, 0.25f);
                    if (edge) c = Color.Lerp(c, PureWhite, 0.22f);

                    if (kind == TileKind.Flower)
                    {
                        c = PaintFlower(c, nx, ny, 0.22f, 0.24f, FlowerPink);
                        c = PaintFlower(c, nx, ny, 0.74f, 0.28f, FlowerCream);
                        c = PaintFlower(c, nx, ny, 0.48f, 0.54f, FlowerRose);
                        c = PaintFlower(c, nx, ny, 0.28f, 0.78f, GoldAccent);
                        c = PaintFlower(c, nx, ny, 0.76f, 0.72f, FlowerSoft);
                    }
                    return c;
                }
                case TileKind.Cobble:
                {
                    Color c = CobbleBase;
                    float row = Mathf.Floor(ny * 3f);
                    float ly = Mathf.Repeat(ny * 3f, 1f);
                    float off = (row % 2f) * 0.35f;
                    float lx = Mathf.Repeat(nx * 2f + off, 1f);
                    bool inside = lx > 0.08f && lx < 0.92f && ly > 0.10f && ly < 0.90f;
                    if (inside)
                    {
                        float dCorner = Mathf.Max(0f, Mathf.Abs(lx - 0.5f) - 0.32f) + Mathf.Max(0f, Mathf.Abs(ly - 0.5f) - 0.30f);
                        if (dCorner < 0.14f)
                            c = ((int)(row + Mathf.Floor(nx * 2f + off)) % 2 == 0) ? CobbleStoneA : CobbleStoneB;
                        else
                            c = Color.Lerp(CobbleBase, CobbleStroke, 0.22f);
                    }
                    return c;
                }
                case TileKind.Courtyard:
                {
                    bool alt = ((x >= S / 2) ^ (y >= S / 2));
                    Color c = alt ? CourtyardBlush : CourtyardCream;
                    if (edge || Mathf.Abs(x - S / 2) < 2 || Mathf.Abs(y - S / 2) < 2)
                        c = Color.Lerp(c, CliffAccent, 0.32f);
                    return c;
                }
                case TileKind.Crystal:
                {
                    Color c = Color.Lerp(CrystalA, CrystalB, (nx + ny) * 0.5f);
                    c = Color.Lerp(c, CrystalPink, Mathf.Clamp01(ny - nx + 0.2f) * 0.45f);
                    float diamond = Mathf.Abs(nx - 0.5f) + Mathf.Abs(ny - 0.5f);
                    if (diamond < 0.36f) c = Color.Lerp(c, PureWhite, 0.38f);
                    if (edge) c = Color.Lerp(c, PureWhite, 0.55f);
                    return c;
                }
                case TileKind.Carpet:
                {
                    bool border = x < 14 || x >= S - 14 || y < 14 || y >= S - 14;
                    bool goldLine = (x >= 10 && x < 16) || (x >= S - 16 && x < S - 10) || (y >= 10 && y < 16) || (y >= S - 16 && y < S - 10);
                    if (goldLine) return GoldAccent;
                    if (border) return CarpetRose;
                    float dc = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.5f) * (ny - 0.5f));
                    if (dc < 0.11f) return GoldAccent;
                    return CarpetInner;
                }
                case TileKind.Water:
                {
                    Color c = Color.Lerp(WaterLight, WaterDeep, ny);
                    float wave = Mathf.Sin(nx * Mathf.PI * 2f + Mathf.Floor(ny * 4f) * 1.4f) * 0.04f;
                    float band = Mathf.Repeat(ny * 4f + wave, 1f);
                    if (band > 0.44f && band < 0.56f && nx > 0.08f && nx < 0.92f)
                        c = Color.Lerp(c, WaterFoam, 0.6f);
                    c.a = 0.92f;
                    return c;
                }
                default:
                    return CourtyardCream;
            }
        }

        private static Color PaintFlower(Color bg, float nx, float ny, float fx, float fy, Color petal)
        {
            float dx = nx - fx;
            float dy = ny - fy;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < 0.032f) return GoldAccent;
            if (d < 0.082f)
            {
                float a = Mathf.Atan2(dy, dx);
                float wave = Mathf.Cos(a * 5f) * 0.018f + 0.062f;
                if (d < wave) return petal;
            }
            return bg;
        }

        public static Texture2D MakeShadowTexture()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.SmoothStep(0.42f, 0f, d);
                    px[y * S + x] = new Color(ShadowTint.r, ShadowTint.g, ShadowTint.b, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>Iridescent soap bubble texture with bright rim glow so bubbles sparkle in Starlight mode!</summary>
        public static Texture2D MakeBubbleTexture()
        {
            const int S = 96;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 47.5f) / 45f;
                    float dy = (y - 47.5f) / 45f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f)
                    {
                        px[y * S + x] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }
                    float rim = Mathf.SmoothStep(0.55f, 0.96f, d);
                    float shine = Mathf.Exp(-((dx + 0.35f) * (dx + 0.35f) + (dy - 0.35f) * (dy - 0.35f)) * 18f);
                    Color iris = Color.Lerp(BubbleAqua, BubblePink, Mathf.Clamp01(nx01(dx)));
                    iris = Color.Lerp(iris, BubbleGold, Mathf.Clamp01(nx01(dy)) * 0.4f);
                    Color c = Color.Lerp(iris, PureWhite, Mathf.Clamp01(shine * 0.9f + rim * 0.5f));
                    c.a = Mathf.Clamp01(0.14f + rim * 0.65f + shine * 0.85f);
                    px[y * S + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private static float nx01(float v) => v * 0.5f + 0.5f;

        /// <summary>Creates a crisp 9-sliced rounded pill/circle Sprite for pastel uGUI styling.</summary>
        public static Sprite MakeRoundedSprite(int size, float radius, Color fill, Color border, float borderPx)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - r - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - (half - r - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerAlpha = Mathf.Clamp01(r + 0.75f - dist);
                    if (outerAlpha <= 0f)
                    {
                        px[y * size + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float borderBlend = borderPx > 0f
                        ? Mathf.Clamp01((dist - (r - borderPx)) / 1.1f)
                        : 0f;
                    Color c = Color.Lerp(fill, border, borderBlend);
                    c.a *= outerAlpha;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            int pad = Mathf.Min(size / 2 - 2, Mathf.CeilToInt(r) + 1);
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(pad, pad, pad, pad)
            );
        }

        /// <summary>Creates a diamond Sprite for the Royal Crown finale pip in the HUD.</summary>
        public static Sprite MakeCircleSprite(int size = 64)
        {
            return MakeRoundedSprite(size, size * 0.5f - 1f, PureWhite, PureWhite, 0f);
        }

        /// <summary>Creates a 1D 3-step gradient texture for storybook toon shading if desired.</summary>
        public static Texture2D MakeSkyGradientTexture(Color top, Color mid, Color bottom)
        {
            const int H = 64;
            var tex = new Texture2D(4, H, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[4 * H];
            for (int y = 0; y < H; y++)
            {
                float t = y / (float)(H - 1);
                Color c = t < 0.5f ? Color.Lerp(bottom, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Sprite FinishIconSprite(Color[] px, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static Color ShadeIconPixel(float dist, float halfWidth, float outlineWidth)
        {
            float fillAlpha = Mathf.Clamp01((halfWidth + 0.8f - dist) / 1.4f);
            float outAlpha = Mathf.Clamp01((halfWidth + outlineWidth + 0.8f - dist) / 1.4f);
            if (outAlpha <= 0f) return new Color(0f, 0f, 0f, 0f);
            Color outlineCol = new Color(UiInk.r, UiInk.g, UiInk.b, 0.45f * outAlpha);
            return Color.Lerp(outlineCol, PureWhite, fillAlpha);
        }

        /// <summary>Creates a bold pure-white vertical arrow sprite with subtle dark-berry outline.</summary>
        public static Sprite MakeArrowIconSprite(bool pointUp)
        {
            const int S = 64;
            var px = new Color[S * S];
            float ySign = pointUp ? 1f : -1f;
            Vector2 shaftBot = new Vector2(32f, 32f - 17f * ySign);
            Vector2 shaftTop = new Vector2(32f, 32f + 14f * ySign);
            Vector2 tip = new Vector2(32f, 32f + 18f * ySign);
            Vector2 leftWing = new Vector2(15f, 32f + 1f * ySign);
            Vector2 rightWing = new Vector2(49f, 32f + 1f * ySign);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(
                        SdSegment(p, shaftBot, shaftTop),
                        Mathf.Min(SdSegment(p, tip, leftWing), SdSegment(p, tip, rightWing))
                    );
                    px[y * S + x] = ShadeIconPixel(d, 4.4f, 1.8f);
                }
            }
            return FinishIconSprite(px, S);
        }

        /// <summary>Creates a bold pure-white double-ended horizontal arrow sprite for slide block controls.</summary>
        public static Sprite MakeSlideIconSprite()
        {
            const int S = 64;
            var px = new Color[S * S];
            Vector2 leftTip = new Vector2(10f, 32f);
            Vector2 rightTip = new Vector2(54f, 32f);
            Vector2 barL = new Vector2(14f, 32f);
            Vector2 barR = new Vector2(50f, 32f);
            Vector2 lUp = new Vector2(22f, 44f);
            Vector2 lDn = new Vector2(22f, 20f);
            Vector2 rUp = new Vector2(42f, 44f);
            Vector2 rDn = new Vector2(42f, 20f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = SdSegment(p, barL, barR);
                    d = Mathf.Min(d, SdSegment(p, leftTip, lUp));
                    d = Mathf.Min(d, SdSegment(p, leftTip, lDn));
                    d = Mathf.Min(d, SdSegment(p, rightTip, rUp));
                    d = Mathf.Min(d, SdSegment(p, rightTip, rDn));
                    px[y * S + x] = ShadeIconPixel(d, 4.0f, 1.8f);
                }
            }
            return FinishIconSprite(px, S);
        }

        /// <summary>Creates a bold pure-white semicircular arch bridge sprite with end piers.</summary>
        public static Sprite MakeBridgeIconSprite()
        {
            const int S = 64;
            var px = new Color[S * S];
            Vector2 center = new Vector2(32f, 22f);
            const float archR = 19f;

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dArch = float.MaxValue;
                    if (p.y >= 21.5f)
                        dArch = Mathf.Abs(Vector2.Distance(p, center) - archR);
                    float dDeck = SdSegment(p, new Vector2(9f, 24f), new Vector2(55f, 24f));
                    float dPierL = SdSegment(p, new Vector2(13f, 17f), new Vector2(13f, 25f));
                    float dPierR = SdSegment(p, new Vector2(51f, 17f), new Vector2(51f, 25f));
                    float d = Mathf.Min(Mathf.Min(dArch, dDeck), Mathf.Min(dPierL, dPierR));
                    px[y * S + x] = ShadeIconPixel(d, 3.8f, 1.8f);
                }
            }
            return FinishIconSprite(px, S);
        }

        /// <summary>Creates a crisp anti-aliased hollow ring sprite for pulsing button highlights.</summary>
        public static Sprite MakeRingSprite(int size = 72, float thicknessPx = 6f)
        {
            var px = new Color[size * size];
            float half = size * 0.5f;
            float ringR = half - thicknessPx * 0.5f - 1.5f;
            float halfThick = thicknessPx * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - ringR);
                    float a = Mathf.Clamp01((halfThick + 0.75f - dist) / 1.25f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return FinishIconSprite(px, size);
        }

        private static Sprite MakeIcon(System.Func<Vector2, float> sdf, float halfWidth = 3.2f, float outline = 1.6f)
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    px[y * S + x] = ShadeIconPixel(d, halfWidth, outline);
                }
            }
            return FinishIconSprite(px, S);
        }

        private static Sprite MakeSolidIcon(System.Func<Vector2, float> sdf, float outline = 1.8f)
        {
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    float fillA = Mathf.Clamp01((0.8f - d) / 1.4f);
                    float outA = Mathf.Clamp01((outline + 0.8f - d) / 1.4f);
                    if (outA <= 0f) { px[y * S + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    Color oCol = new Color(UiInk.r, UiInk.g, UiInk.b, 0.35f * outA);
                    px[y * S + x] = Color.Lerp(oCol, PureWhite, fillA);
                }
            }
            return FinishIconSprite(px, S);
        }

        private static float SdCircle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;
        private static float SdBox(Vector2 p, Vector2 c, Vector2 half)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x) - half.x, Mathf.Abs(p.y - c.y) - half.y);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }

        public static Sprite MakeFlowerIconSprite() => MakeSolidIcon(p =>
        {
            float d = SdCircle(p, new Vector2(32f, 32f), 7f);
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f + Mathf.PI * 0.5f;
                Vector2 c = new Vector2(32f + Mathf.Cos(a) * 14f, 32f + Mathf.Sin(a) * 14f);
                d = Mathf.Min(d, SdCircle(p, c, 9.2f));
            }
            return d;
        });

        public static Sprite MakeRainbowIconSprite() => MakeIcon(p =>
        {
            Vector2 c = new Vector2(32f, 18f);
            if (p.y < 17f) return 99f;
            float r = Vector2.Distance(p, c);
            return Mathf.Min(Mathf.Abs(r - 24f), Mathf.Min(Mathf.Abs(r - 16f), Mathf.Abs(r - 8f)));
        }, 2.9f, 1.3f);

        public static Sprite MakeCastleIconSprite() => MakeSolidIcon(p =>
        {
            float d = SdBox(p, new Vector2(32f, 22f), new Vector2(18f, 13f));
            d = Mathf.Min(d, SdBox(p, new Vector2(16f, 28f), new Vector2(6f, 18f)));
            d = Mathf.Min(d, SdBox(p, new Vector2(48f, 28f), new Vector2(6f, 18f)));
            d = Mathf.Min(d, SdBox(p, new Vector2(32f, 32f), new Vector2(7f, 18f)));
            // Roof triangles approximated via tapered boxes
            if (p.y >= 44f && p.y <= 56f)
            {
                float t = 1f - (p.y - 44f) / 12f;
                d = Mathf.Min(d, Mathf.Abs(p.x - 32f) - 9f * t);
            }
            if (p.y >= 42f && p.y <= 52f)
            {
                float t = 1f - (p.y - 42f) / 10f;
                d = Mathf.Min(d, Mathf.Abs(p.x - 16f) - 7.5f * t);
                d = Mathf.Min(d, Mathf.Abs(p.x - 48f) - 7.5f * t);
            }
            // Arch doorway cutout
            float door = Mathf.Min(SdBox(p, new Vector2(32f, 15f), new Vector2(5.5f, 6.5f)), SdCircle(p, new Vector2(32f, 21f), 5.5f));
            return Mathf.Max(d, -door);
        }, 1.5f);

        public static Sprite MakeDressIconSprite() => MakeSolidIcon(p =>
        {
            float bodice = SdBox(p, new Vector2(32f, 44f), new Vector2(8.5f, 7f));
            float neck = SdCircle(p, new Vector2(32f, 52f), 5.5f);
            float d = Mathf.Max(bodice, -neck);
            float skirt = 99f;
            if (p.y >= 11f && p.y <= 40f)
            {
                float t = (40f - p.y) / 29f;
                float hw = Mathf.Lerp(7.5f, 21f, t);
                skirt = Mathf.Abs(p.x - 32f) - hw;
            }
            return Mathf.Min(d, skirt);
        });

        public static Sprite MakeWandIconSprite() => MakeSolidIcon(p =>
        {
            float stick = SdSegment(p, new Vector2(14f, 14f), new Vector2(40f, 40f)) - 3.6f;
            Vector2 sc = new Vector2(43f, 43f);
            Vector2 q = p - sc;
            float ang = Mathf.Atan2(q.y, q.x) - Mathf.PI * 0.5f;
            float sector = Mathf.Repeat(ang + Mathf.PI / 5f, Mathf.PI * 0.4f) - Mathf.PI / 5f;
            float sr = Mathf.Lerp(14f, 6.2f, Mathf.Abs(sector) / (Mathf.PI / 5f));
            float star = q.magnitude - sr;
            return Mathf.Min(stick, star);
        });

        public static Sprite MakeSpinIconSprite() => MakeIcon(p =>
        {
            Vector2 c = new Vector2(32f, 32f);
            Vector2 q = p - c;
            float ang = Mathf.Atan2(q.y, q.x);
            float arc = (ang > 0.3f && ang < 1.1f) ? 99f : Mathf.Abs(q.magnitude - 17f);
            float ah1 = SdSegment(p, new Vector2(48f, 37f), new Vector2(42f, 47f));
            float ah2 = SdSegment(p, new Vector2(48f, 37f), new Vector2(38f, 38f));
            return Mathf.Min(arc, Mathf.Min(ah1, ah2));
        }, 3.6f, 1.5f);

        public static Sprite MakeDoorIconSprite() => MakeSolidIcon(p =>
        {
            float body = Mathf.Min(SdBox(p, new Vector2(32f, 26f), new Vector2(15f, 16f)), SdCircle(p, new Vector2(32f, 41f), 15f));
            float knob = SdCircle(p, new Vector2(41f, 28f), 2.8f);
            return Mathf.Max(body, -knob);
        });

        public static Sprite MakeSunIconSprite() => MakeSolidIcon(p =>
        {
            float d = SdCircle(p, new Vector2(32f, 32f), 11f);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                Vector2 a0 = new Vector2(32f + Mathf.Cos(a) * 16f, 32f + Mathf.Sin(a) * 16f);
                Vector2 a1 = new Vector2(32f + Mathf.Cos(a) * 23f, 32f + Mathf.Sin(a) * 23f);
                d = Mathf.Min(d, SdSegment(p, a0, a1) - 2.6f);
            }
            return d;
        });

        public static Sprite MakeSunsetIconSprite() => MakeSolidIcon(p =>
        {
            float sun = p.y >= 26f ? SdCircle(p, new Vector2(32f, 26f), 14f) : 99f;
            float horizon = SdSegment(p, new Vector2(10f, 24f), new Vector2(54f, 24f)) - 2.8f;
            float wave = SdSegment(p, new Vector2(18f, 16f), new Vector2(46f, 16f)) - 2.4f;
            return Mathf.Min(sun, Mathf.Min(horizon, wave));
        });

        public static Sprite MakeMoonIconSprite() => MakeSolidIcon(p =>
        {
            float moon = Mathf.Max(SdCircle(p, new Vector2(30f, 32f), 18f), -SdCircle(p, new Vector2(40f, 37f), 15f));
            float st = SdCircle(p, new Vector2(48f, 45f), 3.4f);
            return Mathf.Min(moon, st);
        });

        public static Sprite MakeSpeakerIconSprite(bool muted) => MakeSolidIcon(p =>
        {
            float box = SdBox(p, new Vector2(20f, 32f), new Vector2(7f, 7f));
            float cone = 99f;
            if (p.x >= 20f && p.x <= 35f)
            {
                float t = (p.x - 20f) / 15f;
                cone = Mathf.Abs(p.y - 32f) - Mathf.Lerp(7f, 16f, t);
            }
            float d = Mathf.Min(box, cone);
            if (!muted)
            {
                float r = Vector2.Distance(p, new Vector2(32f, 32f));
                if (p.x > 37f)
                {
                    d = Mathf.Min(d, Mathf.Abs(r - 11f) - 2.4f);
                    d = Mathf.Min(d, Mathf.Abs(r - 19f) - 2.4f);
                }
            }
            else
            {
                d = Mathf.Min(d, SdSegment(p, new Vector2(41f, 23f), new Vector2(54f, 41f)) - 2.7f);
                d = Mathf.Min(d, SdSegment(p, new Vector2(41f, 41f), new Vector2(54f, 23f)) - 2.7f);
            }
            return d;
        });

        public static Sprite MakeGearIconSprite() => MakeSolidIcon(p =>
        {
            float d = SdCircle(p, new Vector2(32f, 32f), 15f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                Vector2 c = new Vector2(32f + Mathf.Cos(a) * 16f, 32f + Mathf.Sin(a) * 16f);
                d = Mathf.Min(d, SdCircle(p, c, 5.2f));
            }
            return Mathf.Max(d, -SdCircle(p, new Vector2(32f, 32f), 6.5f));
        });

        public static Sprite MakeStarIconSprite() => MakeSolidIcon(p =>
        {
            Vector2 q = p - new Vector2(32f, 32f);
            float ang = Mathf.Atan2(q.y, q.x) - Mathf.PI * 0.5f;
            float sector = Mathf.Repeat(ang + Mathf.PI / 5f, Mathf.PI * 0.4f) - Mathf.PI / 5f;
            float r = Mathf.Lerp(21f, 9.5f, Mathf.Abs(sector) / (Mathf.PI / 5f));
            return q.magnitude - r;
        });

        public static Sprite MakeCrownIconSprite() => MakeSolidIcon(p =>
        {
            float baseBar = SdBox(p, new Vector2(32f, 20f), new Vector2(20f, 6f));
            float pL = SdSegment(p, new Vector2(14f, 24f), new Vector2(12f, 42f)) - 4.0f;
            float pM = SdSegment(p, new Vector2(23f, 24f), new Vector2(32f, 47f)) - 4.2f;
            float pM2 = SdSegment(p, new Vector2(41f, 24f), new Vector2(32f, 47f)) - 4.2f;
            float pR = SdSegment(p, new Vector2(50f, 24f), new Vector2(52f, 42f)) - 4.0f;
            float fill = SdBox(p, new Vector2(32f, 28f), new Vector2(16f, 6f));
            float tips = Mathf.Min(SdCircle(p, new Vector2(12f, 44f), 4f), Mathf.Min(SdCircle(p, new Vector2(32f, 49f), 4.2f), SdCircle(p, new Vector2(52f, 44f), 4f)));
            return Mathf.Min(Mathf.Min(baseBar, fill), Mathf.Min(Mathf.Min(pL, pR), Mathf.Min(Mathf.Min(pM, pM2), tips)));
        });

        public static Sprite MakeTeacupIconSprite() => MakeSolidIcon(p =>
        {
            float cup = SdBox(p, new Vector2(30f, 28f), new Vector2(13f, 11f));
            float bowl = SdCircle(p, new Vector2(30f, 25f), 13.5f);
            float cBody = p.y <= 39f ? Mathf.Min(cup, bowl) : 99f;
            float handle = Mathf.Abs(Vector2.Distance(p, new Vector2(43f, 28f)) - 7.5f) - 2.6f;
            float saucer = SdSegment(p, new Vector2(12f, 13f), new Vector2(48f, 13f)) - 3.0f;
            float steam = SdSegment(p, new Vector2(25f, 44f), new Vector2(27f, 52f)) - 2.2f;
            float steam2 = SdSegment(p, new Vector2(35f, 44f), new Vector2(37f, 52f)) - 2.2f;
            return Mathf.Min(Mathf.Min(cBody, handle), Mathf.Min(saucer, Mathf.Min(steam, steam2)));
        });

        public static Sprite MakeBedIconSprite() => MakeSolidIcon(p =>
        {
            float frame = SdBox(p, new Vector2(32f, 22f), new Vector2(21f, 7f));
            float head = SdBox(p, new Vector2(13f, 30f), new Vector2(4f, 15f));
            float foot = SdBox(p, new Vector2(51f, 24f), new Vector2(4f, 9f));
            float pillow = SdCircle(p, new Vector2(23f, 32f), 5.5f);
            float blanket = SdBox(p, new Vector2(39f, 30f), new Vector2(11f, 4.5f));
            return Mathf.Min(Mathf.Min(frame, Mathf.Min(head, foot)), Mathf.Min(pillow, blanket));
        });

        public static Sprite MakeNextArrowIconSprite() => MakeIcon(p =>
            Mathf.Min(SdSegment(p, new Vector2(15f, 32f), new Vector2(47f, 32f)),
            Mathf.Min(SdSegment(p, new Vector2(48f, 32f), new Vector2(34f, 46f)), SdSegment(p, new Vector2(48f, 32f), new Vector2(34f, 18f)))), 4.2f, 1.6f);

        public static Sprite MakeCheckIconSprite() => MakeIcon(p =>
            Mathf.Min(SdSegment(p, new Vector2(15f, 32f), new Vector2(27f, 19f)), SdSegment(p, new Vector2(27f, 19f), new Vector2(49f, 45f))), 4.4f, 1.6f);

        public static Sprite MakeCloseIconSprite() => MakeIcon(p =>
            Mathf.Min(SdSegment(p, new Vector2(18f, 18f), new Vector2(46f, 46f)), SdSegment(p, new Vector2(18f, 46f), new Vector2(46f, 18f))), 4.2f, 1.6f);
    }
}

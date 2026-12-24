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
        public static readonly Color GrassLight     = Hex("#9BE283");
        public static readonly Color GrassDark      = Hex("#79C96C");
        public static readonly Color FlowerPink     = Hex("#FF85C0");
        public static readonly Color FlowerRose     = Hex("#FF6FB5");
        public static readonly Color FlowerSoft     = Hex("#FF9AD5");
        public static readonly Color FlowerCream    = Hex("#FFF6FA");
        public static readonly Color CobbleBase     = Hex("#EBD0B8");
        public static readonly Color CobbleStoneA   = Hex("#FFF3E8");
        public static readonly Color CobbleStoneB   = Hex("#FBE5D8");
        public static readonly Color CobbleStroke   = Hex("#BA8670");
        public static readonly Color CourtyardCream = Hex("#FFF3F8");
        public static readonly Color CourtyardBlush = Hex("#F9CFE1");
        public static readonly Color CrystalA       = Hex("#EADCFF");
        public static readonly Color CrystalB       = Hex("#C9B2FF");
        public static readonly Color CrystalPink    = Hex("#FFD4F0");
        public static readonly Color CarpetRose     = Hex("#FF63A5");
        public static readonly Color CarpetInner    = Hex("#FF85BA");
        public static readonly Color WaterLight     = Hex("#6ED4F8");
        public static readonly Color WaterDeep      = Hex("#4AB8EA");
        public static readonly Color WaterFoam      = Hex("#EBFBFF");

        public static readonly Color CliffRose      = Hex("#F2C3D3");
        public static readonly Color CliffAccent    = Hex("#E5AEC2");
        public static readonly Color CliffPlinth    = Hex("#DE9DB5");
        public static readonly Color StepMarble     = Hex("#FFE3F1");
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

        public static readonly Color SkyMorning     = Hex("#CCEEFF");
        public static readonly Color FogMorning     = Hex("#E7F5FF");
        public static readonly Color SunMorning     = Hex("#FFF2DC");
        public static readonly Color HemiGroundMorn = Hex("#E69DB8");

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
    }
}

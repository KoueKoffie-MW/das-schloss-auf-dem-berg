using System;
using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    internal class SlideRt
    {
        public SlideBlockData def;
        public GameObject go;
        public float t, targetT;
        public Renderer glow;
        public float hintTimer;
    }

    internal class ElevRt
    {
        public ElevatorData def;
        public GameObject platform;
        public Transform wheelHub;
        public float t, targetT, spinTimer, hintTimer;
    }

    internal class BridgeRt
    {
        public BridgeData def;
        public List<GameObject> slats = new List<GameObject>();
        public Transform wheelHub;
        public float t, targetT, spinTimer, hintTimer;
    }

    internal class ChestRt
    {
        public ChestData def;
        public GameObject go;
        public Transform lidTr;
        public Quaternion lidBaseRot = Quaternion.identity;
        public float lidAngle, targetLidAngle;
        public GameObject halo;
        public GameObject crown;
        public float crownBaseY;
    }

    internal class CreatureRt
    {
        public CreatureData def;
        public Transform visualTr;
        public Transform wingL, wingR, tail;
        public Quaternion wingLBase, wingRBase, tailBase;
        public float baseY, phase, reactTimer;
    }

    internal class PropRt
    {
        public PropData def;
        public Transform tr;
        public Transform swingSeat;
        public Quaternion seatBaseRot = Quaternion.identity;
        public float shakeTimer;
    }

    internal class DropRt
    {
        public Transform tr;
        public float bx, bz, topY, botY, t, speed, off, outX, outZ;
        public RampDir face;
    }

    internal class SplashRt
    {
        public Transform tr;
        public Material mat;
        public bool isRing;
        public Vector3 basePos;
        public float t, speed, phase, driftX, driftZ, maxScale, riseH, baseAlpha;
        public Color tint;
    }

    internal class CloudRt
    {
        public Transform tr;
        public float angle, radius, y, speed, phase;
    }

    /// <summary>
    /// Constructs 3D diorama islands, Captain Toad toys, creatures, props,
    /// the custom Blender 5.3 Pink Castle, clouds, stars, and sky gradients.
    /// </summary>
    internal sealed class DioramaWorldBuilder
    {
        internal sealed class WorldContext
        {
            public Transform worldRoot;
            public Material baseLitEmissiveMat;
            public Material plinthMat;
            public Material cliffMat;
            public Material cliffAccentMat;
            public Material stepMat;
            public Material cloudMat;
            public Material goldMat;
            public Material waterShimmerMat;
            public Material waterSkirtMat;
            public Material waterfallSheetMat;
            public Material waterfallFoamMat;
            public Material waterfallDropMat;
            public Texture2D splashRingTex;
            public Texture2D mistPuffTex;
            public Dictionary<TileKind, Material> tileMats;
            public List<Material> sharedMaterials;
            public List<Material> waterfallRunMats;
            public List<Material> worldMaterials;

            public Dictionary<string, SlideRt> slides;
            public Dictionary<string, ElevRt> elevs;
            public Dictionary<string, BridgeRt> bridges;
            public Dictionary<string, GameObject> plucks;
            public Dictionary<string, GameObject> roses;
            public Dictionary<string, ChestRt> chests;
            public Dictionary<string, CreatureRt> creatures;
            public Dictionary<string, PropRt> props;
            public List<Light> lanternLights;
            public List<Light> castleLanternLights;
            public List<Transform> castleFlags;
            public List<Material> castleWindowMats;
            public List<Material> castleDoorMats;
            public List<Material> castleFlagMats;
            public List<Material> castleClockMats;
            public List<DropRt> drops;
            public List<SplashRt> splashes;

            public Func<float, float, float, Vector3> gridToWorld;
            public Func<Material, Color, float, Color?, float, Material> cloneLit;
            public Func<Texture2D, Color, float, List<Material>, Material> cloneTransparentUnlit;
            public Action<GameObject> normalizeModelMaterials;
            public Func<string, GameObject> loadModelPrefab;
            public Action<Transform, float> addContactShadow;
            public Action<UnityEngine.Object> safeDestroy;

            public Vector3 castleWorldPos;
            public Light castlePortalLight;
            public Light castleSpireLight;
        }

        public static GameObject CreateShapeGO(string name, Mesh mesh, bool withCollider = false)
        {
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            if (withCollider)
            {
                var sc = go.AddComponent<SphereCollider>();
                sc.radius = 0.7f;
            }
            return go;
        }

        public static Transform FindChildDeep(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildDeep(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        public static Texture2D MakeSkyGradientTex(Color topCol, Color midCol, Color botCol)
        {
            var tex = new Texture2D(2, 128, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 128; y++)
            {
                float t = y / 127f;
                Color c = t < 0.48f ? Color.Lerp(botCol, midCol, t / 0.48f) : Color.Lerp(midCol, topCol, (t - 0.48f) / 0.52f);
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D MakeStorybookMoonTex(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            // Cozy storybook craters (nx, ny in [-1, 1], radius, depth)
            var craters = new (float cx, float cy, float rad, float strength)[]
            {
                (-0.28f,  0.26f, 0.16f, 0.34f),
                ( 0.14f,  0.34f, 0.11f, 0.28f),
                (-0.42f, -0.10f, 0.13f, 0.30f),
                (-0.08f, -0.05f, 0.20f, 0.26f),
                ( 0.26f, -0.22f, 0.14f, 0.32f),
                (-0.22f, -0.42f, 0.10f, 0.26f),
                ( 0.06f, -0.48f, 0.08f, 0.24f),
                ( 0.36f,  0.10f, 0.09f, 0.25f),
                (-0.04f,  0.52f, 0.07f, 0.22f),
            };

            Color litWarm = Palette.Hex("#FFF7D4");
            Color litGold = Palette.Hex("#FFE49C");
            Color cresShade = Palette.Hex("#9A82BC");
            Color craterCol = Palette.Hex("#C99E62");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edgeAlpha = Mathf.Clamp01((0.97f - r) / 0.04f);
                    if (edgeAlpha <= 0f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 0.96f, 0.82f, 0f));
                        continue;
                    }

                    // Gentle spherical limb warmth + waxing crescent twilight shadow on upper-right
                    float limb = Mathf.Clamp01(1f - r * r * 0.28f);
                    Color baseCol = Color.Lerp(litGold, litWarm, limb);
                    float cresDist = Mathf.Sqrt((dx - 0.36f) * (dx - 0.36f) + (dy - 0.18f) * (dy - 0.18f));
                    float cresShadow = Mathf.SmoothStep(0.95f, 0.32f, cresDist) * 0.52f;
                    // Keep a delicate bright crescent rim along the outer right edge
                    float rim = Mathf.SmoothStep(0.76f, 0.95f, r) * 0.16f;
                    baseCol = Color.Lerp(baseCol, cresShade, cresShadow);

                    // Storybook painted craters with soft dark basin and bright bottom-left rim
                    float craterShade = 0f;
                    float craterHighlight = 0f;
                    for (int ci = 0; ci < craters.Length; ci++)
                    {
                        var cr = craters[ci];
                        float cdx = (dx - cr.cx) / cr.rad;
                        float cdy = (dy - cr.cy) / cr.rad;
                        float cd = Mathf.Sqrt(cdx * cdx + cdy * cdy);
                        if (cd < 1.15f)
                        {
                            float basin = Mathf.SmoothStep(1.0f, 0.30f, cd);
                            craterShade = Mathf.Max(craterShade, basin * cr.strength);
                            float rimHit = Mathf.Exp(-Mathf.Pow((cd - 0.92f) / 0.16f, 2f)) * Mathf.Clamp01((-cdx - cdy) * 0.7f + 0.3f);
                            craterHighlight = Mathf.Max(craterHighlight, rimHit * 0.18f);
                        }
                    }

                    baseCol = Color.Lerp(baseCol, craterCol, craterShade);
                    baseCol += new Color(1f, 0.97f, 0.86f, 0f) * (craterHighlight + rim);
                    baseCol.a = edgeAlpha;
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D MakeMoonGlowTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * a * 0.62f; // ultra-soft cubic radial fade to 0.0
                    tex.SetPixel(x, y, new Color(1f, 0.95f, 0.78f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        public void BuildAmbientClouds(Transform cloudRoot, Material cloudMat, List<CloudRt> clouds)
        {
            for (int i = 0; i < 8; i++)
            {
                var g = new GameObject("Cloud_" + i);
                g.transform.SetParent(cloudRoot, false);
                var puffs = new (Vector3 pos, Vector3 scl)[]
                {
                    (Vector3.zero, new Vector3(2.2f, 1.35f, 1.9f)),
                    (new Vector3(-1.0f, -0.18f, 0.1f), new Vector3(1.5f, 1.0f, 1.4f)),
                    (new Vector3(1.0f, -0.14f, -0.1f), new Vector3(1.6f, 1.05f, 1.5f)),
                    (new Vector3(0.32f, 0.45f, 0.12f), new Vector3(1.25f, 0.9f, 1.15f)),
                };
                foreach (var (pos, scl) in puffs)
                {
                    var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    s.transform.SetParent(g.transform, false);
                    s.transform.localPosition = pos;
                    s.transform.localScale = scl;
                    s.GetComponent<Renderer>().sharedMaterial = cloudMat;
                    var hp = s.AddComponent<HitProxy>();
                    hp.info = new HitInfo { kind = HitKind.Cloud, id = "cloud_" + i };
                }

                float angle = (i / 8f) * Mathf.PI * 2f;
                float radius = 12.5f + (i % 3) * 3.0f;
                float y = -1.2f + (i % 4) * 1.4f;
                g.transform.localScale = Vector3.one * (0.85f + (i % 3) * 0.2f);
                g.transform.position = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                clouds.Add(new CloudRt { tr = g.transform, angle = angle, radius = radius, y = y, speed = 0.018f + (i % 3) * 0.006f, phase = i * 1.3f });
            }
        }

        public void BuildStarfield(
            Transform starRoot,
            List<Material> sharedMaterials,
            Func<Texture2D, Color, float, List<Material>, Material> cloneTransparentUnlit,
            Action<UnityEngine.Object> safeDestroy,
            List<Renderer> starRends,
            List<Material> starMats,
            List<Color> starBaseColors,
            List<Transform> starQuads,
            out Light moonRimLight,
            out Light moonRimLeftLight,
            out GameObject moonGo,
            out GameObject moonHaloGo,
            out Texture2D moonGlowTex,
            out Texture2D moonFaceTex,
            out Texture2D starSparkleTex)
        {
            starSparkleTex = Palette.MakeParticleStarTexture(64);
            var tierCols = new[]
            {
                Palette.Hex("#FFF6C8"),
                Palette.Hex("#FFE48A"),
                Palette.Hex("#D4E6FF"),
                Palette.Hex("#FFF9DE"),
                Palette.Hex("#FFE89E"),
            };
            for (int m = 0; m < tierCols.Length; m++)
            {
                Texture2D sTex = m >= 3 ? starSparkleTex : null;
                var sm = cloneTransparentUnlit(sTex, tierCols[m], 0f, sharedMaterials);
                starMats.Add(sm);
                starBaseColors.Add(tierCols[m]);
            }

            var prevState = UnityEngine.Random.state;
            UnityEngine.Random.InitState(4207);
            for (int i = 0; i < 230; i++)
            {
                bool isSparkle = i % 4 == 0;
                var st = GameObject.CreatePrimitive(isSparkle ? PrimitiveType.Quad : PrimitiveType.Sphere);
                st.name = isSparkle ? ("StarSparkle_" + i) : ("Star_" + i);
                safeDestroy(st.GetComponent<Collider>());
                st.transform.SetParent(starRoot, false);
                float r = UnityEngine.Random.Range(25f, 37f);
                float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float yDir = i < 160 ? UnityEngine.Random.Range(-0.35f, 0.72f) : UnityEngine.Random.Range(-0.72f, -0.25f);
                float horiz = Mathf.Sqrt(Mathf.Max(0.05f, 1f - yDir * yDir));
                st.transform.position = new Vector3(
                    Mathf.Cos(theta) * horiz * r,
                    yDir * r + 2.0f,
                    Mathf.Sin(theta) * horiz * r
                );
                float sc = isSparkle
                    ? UnityEngine.Random.Range(0.36f, 0.80f)
                    : (i % 7 == 0 ? UnityEngine.Random.Range(0.24f, 0.36f) : UnityEngine.Random.Range(0.09f, 0.21f));
                st.transform.localScale = Vector3.one * sc;
                var rend = st.GetComponent<Renderer>();
                rend.sharedMaterial = isSparkle ? starMats[3 + (i % 2)] : starMats[i % 3];
                starRends.Add(rend);
                if (isSparkle) starQuads.Add(st.transform);
            }
            UnityEngine.Random.state = prevState;

            // Cool pale-blue back-edge moonlight rim lights separating dark roofs WITHOUT washing out the front!
            var rimGo = new GameObject("MoonRimLight");
            rimGo.transform.SetParent(starRoot, false);
            rimGo.transform.rotation = Quaternion.Euler(14f, 158f, 0f);
            moonRimLight = rimGo.AddComponent<Light>();
            moonRimLight.type = LightType.Directional;
            moonRimLight.color = Palette.Hex("#B8D0FF");
            moonRimLight.intensity = 0.95f;
            moonRimLight.shadows = LightShadows.None;
            moonRimLight.enabled = false;

            var rimLeftGo = new GameObject("MoonRimLeftLight");
            rimLeftGo.transform.SetParent(starRoot, false);
            rimLeftGo.transform.rotation = Quaternion.Euler(14f, -148f, 0f);
            moonRimLeftLight = rimLeftGo.AddComponent<Light>();
            moonRimLeftLight.type = LightType.Directional;
            moonRimLeftLight.color = Palette.Hex("#84A2EC");
            moonRimLeftLight.intensity = 0.52f;
            moonRimLeftLight.shadows = LightShadows.None;
            moonRimLeftLight.enabled = false;

            // Cozy storybook glowing Moon with painted crater/crescent disc + smooth radial halo
            moonFaceTex = MakeStorybookMoonTex(256);
            moonGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            moonGo.name = "StarlightMoon";
            safeDestroy(moonGo.GetComponent<Collider>());
            moonGo.transform.SetParent(starRoot, false);
            moonGo.transform.position = new Vector3(-16.5f, 4.8f, -19.5f);
            moonGo.transform.localScale = Vector3.one * 3.15f;
            moonGo.GetComponent<Renderer>().sharedMaterial = cloneTransparentUnlit(moonFaceTex, Palette.PureWhite, 1f, sharedMaterials);

            moonGlowTex = MakeMoonGlowTex(128);
            moonHaloGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            moonHaloGo.name = "StarlightMoonHalo";
            safeDestroy(moonHaloGo.GetComponent<Collider>());
            moonHaloGo.transform.SetParent(starRoot, false);
            moonHaloGo.transform.position = new Vector3(-16.5f, 4.8f, -19.5f);
            moonHaloGo.transform.localScale = Vector3.one * 10.5f;
            moonHaloGo.GetComponent<Renderer>().sharedMaterial = cloneTransparentUnlit(moonGlowTex, Palette.PureWhite, 1f, sharedMaterials);
            moonGo.SetActive(false);
            moonHaloGo.SetActive(false);
        }

        public void BuildDioramaWorld(DioramaData data, WorldContext ctx)
        {
            const float stepH = DioramaGameController.StepH;

            // Tapered floating pastel stone plinth removed — solid pastel columns form clean floating blocks with zero dark underside disc!

            // Terrain columns & 3-step marble stairs
            for (int z = 0; z < data.size; z++)
            {
                for (int x = 0; x < data.size; x++)
                {
                    var cell = data.cells[z, x];
                    if (cell.tile == TileKind.Void || cell.elev <= 0) continue;

                    float colH = cell.elev * stepH;
                    Vector3 wp = ctx.gridToWorld(x, z, cell.elev);

                    var col = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ctx.safeDestroy(col.GetComponent<Collider>());
                    col.transform.SetParent(ctx.worldRoot, false);
                    col.transform.localPosition = new Vector3(wp.x, colH * 0.5f - 0.06f, wp.z);
                    col.transform.localScale = new Vector3(0.985f, colH, 0.985f);
                    col.GetComponent<Renderer>().sharedMaterial = (x + z) % 2 == 0 ? ctx.cliffMat : ctx.cliffAccentMat;

                    var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cap.transform.SetParent(ctx.worldRoot, false);
                    bool isWater = cell.tile == TileKind.Water;
                    bool isFlower = cell.tile == TileKind.Flower;
                    cap.transform.localPosition = new Vector3(wp.x, isWater ? wp.y - 0.082f : wp.y - 0.07f, wp.z);
                    cap.transform.localScale = isWater ? new Vector3(1.005f, 0.13f, 1.005f) : new Vector3(1.035f, 0.14f, 1.035f);
                    // Avoid pink flower speckles stretching across vertical side rims of Flower cap cubes
                    cap.GetComponent<Renderer>().sharedMaterial = isFlower ? ctx.tileMats[TileKind.Grass] : ctx.tileMats[cell.tile];
                    if (isWater) cap.GetComponent<Renderer>().enabled = false;
                    var hp = cap.AddComponent<HitProxy>();
                    hp.info = new HitInfo { kind = isWater ? HitKind.Water : HitKind.Tile, x = x, z = z, elev = cell.elev };

                    if (isWater)
                    {
                        BuildSeamlessWaterTile(ctx, data, x, z, cell.elev, wp);
                    }
                    else if (isFlower)
                    {
                        var fq = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        fq.name = $"FlowerTop_{x}_{z}";
                        ctx.safeDestroy(fq.GetComponent<Collider>());
                        fq.transform.SetParent(ctx.worldRoot, false);
                        fq.transform.localPosition = new Vector3(wp.x, wp.y + 0.002f, wp.z);
                        fq.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        fq.transform.localScale = new Vector3(0.992f, 0.992f, 1f);
                        fq.GetComponent<Renderer>().sharedMaterial = ctx.tileMats[TileKind.Flower];
                    }

                    if (cell.ramp != RampDir.None)
                        BuildStaircase(ctx, wp, x, z, cell.elev, cell.ramp);
                }
            }

            BuildMergedWaterfalls(ctx, data.waterfalls);
            foreach (var sb in data.slideBlocks) BuildSlideBlock(ctx, sb);
            foreach (var el in data.elevators) BuildElevator(ctx, el);
            foreach (var br in data.bridges) BuildBridge(ctx, br);
            foreach (var pl in data.pluckPatches) if (!pl.plucked) BuildPluckRibbon(ctx, pl);
            foreach (var r in data.roses) if (!r.collected) BuildRose(ctx, r);
            foreach (var c in data.chests) BuildChest(ctx, c);
            foreach (var cr in data.creatures) BuildCreature(ctx, cr);
            foreach (var prp in data.props) BuildProp(ctx, prp);
            if (data.castle != null) Build3DPinkCastle(ctx, data.castle);
        }

        private void BuildStaircase(WorldContext ctx, Vector3 wp, int x, int z, int elev, RampDir dir)
        {
            const float stepH = DioramaGameController.StepH;
            var g = new GameObject("Stairs");
            g.transform.SetParent(ctx.worldRoot, false);
            g.transform.localPosition = wp;
            for (int s = 0; s < 3; s++)
            {
                float sh = ((s + 1) / 3f) * stepH;
                var tread = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tread.transform.SetParent(g.transform, false);
                tread.transform.localPosition = new Vector3(0f, sh * 0.5f - 0.01f, 0.33f - s * 0.33f);
                tread.transform.localScale = new Vector3(0.86f, sh, 0.34f);
                tread.GetComponent<Renderer>().sharedMaterial = ctx.stepMat;
                tread.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var hp = tread.AddComponent<HitProxy>();
                hp.info = new HitInfo { kind = HitKind.Tile, x = x, z = z, elev = elev };
            }
            if (dir == RampDir.S) g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            else if (dir == RampDir.E) g.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            else if (dir == RampDir.W) g.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        private static Mesh MakeWorldUvTopQuad(float wx, float wz, float size, float uvScale)
        {
            float hs = size * 0.5f;
            float u0 = (wx - hs) * uvScale;
            float u1 = (wx + hs) * uvScale;
            float v0 = (wz - hs) * uvScale;
            float v1 = (wz + hs) * uvScale;
            var m = new Mesh { name = "WaterTopWorldUV" };
            m.vertices = new[]
            {
                new Vector3(-hs, 0f, -hs),
                new Vector3( hs, 0f, -hs),
                new Vector3( hs, 0f,  hs),
                new Vector3(-hs, 0f,  hs),
            };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[]
            {
                new Vector2(u0, v0),
                new Vector2(u1, v0),
                new Vector2(u1, v1),
                new Vector2(u0, v1),
            };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        private void BuildSeamlessWaterTile(WorldContext ctx, DioramaData data, int x, int z, int elev, Vector3 wp)
        {
            // Continuous world-space XZ UVs eliminate ALL grid borders between adjacent water tiles!
            var top = new GameObject($"WaterTop_{x}_{z}");
            top.transform.SetParent(ctx.worldRoot, false);
            top.transform.localPosition = new Vector3(wp.x, wp.y + 0.002f, wp.z);
            top.AddComponent<MeshFilter>().sharedMesh = MakeWorldUvTopQuad(wp.x, wp.z, 1.016f, 0.36f);
            top.AddComponent<MeshRenderer>().sharedMaterial = ctx.tileMats[TileKind.Water];

            if (ctx.waterShimmerMat != null)
            {
                var shim = new GameObject($"WaterShimmer_{x}_{z}");
                shim.transform.SetParent(ctx.worldRoot, false);
                shim.transform.localPosition = new Vector3(wp.x, wp.y + 0.015f, wp.z);
                shim.AddComponent<MeshFilter>().sharedMesh = MakeWorldUvTopQuad(wp.x, wp.z, 1.016f, 0.44f);
                shim.AddComponent<MeshRenderer>().sharedMaterial = ctx.waterShimmerMat;
            }

            // Soft recessed water skirt block using smooth solid-tinted material (ZERO cracked-ice vertical side Voronoi!)
            var skirt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            skirt.name = $"WaterSkirt_{x}_{z}";
            ctx.safeDestroy(skirt.GetComponent<Collider>());
            skirt.transform.SetParent(ctx.worldRoot, false);
            skirt.transform.localPosition = new Vector3(wp.x, wp.y - 0.07f, wp.z);
            skirt.transform.localScale = new Vector3(1.008f, 0.138f, 1.008f);
            skirt.GetComponent<Renderer>().sharedMaterial = ctx.waterSkirtMat != null ? ctx.waterSkirtMat : ctx.tileMats[TileKind.Water];

            // Subtle land-edge contact foam ONLY where water touches solid land tiles (flush, soft, zero white speckles!)
            var dirs = new (int dx, int dz, Vector3 off, Vector3 scl)[]
            {
                ( 1,  0, new Vector3( 0.472f, 0.008f,  0f), new Vector3(0.056f, 0.006f, 1.00f)),
                (-1,  0, new Vector3(-0.472f, 0.008f,  0f), new Vector3(0.056f, 0.006f, 1.00f)),
                ( 0,  1, new Vector3( 0f, 0.008f,  0.472f), new Vector3(1.00f, 0.006f, 0.056f)),
                ( 0, -1, new Vector3( 0f, 0.008f, -0.472f), new Vector3(1.00f, 0.006f, 0.056f)),
            };
            foreach (var (dx, dz, off, scl) in dirs)
            {
                int nx = x + dx, nz = z + dz;
                if (nx < 0 || nz < 0 || nx >= data.size || nz >= data.size) continue;
                var nb = data.cells[nz, nx];
                if (nb.tile != TileKind.Void && nb.tile != TileKind.Water && nb.elev >= elev)
                {
                    var fm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    fm.name = $"WaterEdgeFoam_{x}_{z}";
                    ctx.safeDestroy(fm.GetComponent<Collider>());
                    fm.transform.SetParent(ctx.worldRoot, false);
                    fm.transform.localPosition = wp + off;
                    fm.transform.localScale = scl;
                    fm.GetComponent<Renderer>().sharedMaterial = ctx.waterfallDropMat;
                }
            }
        }

        private static Mesh MakeParabolicWaterfallMesh(float width, float dropH, float lipBack = 0.24f, float arcR = 0.18f, float outBow = 0.20f)
        {
            // Single unified seamless mesh: horizontal water lip (v=1.0..0.90) -> quarter-arc roll-over (0.90..0.78) -> curved drop (0.78..0.0)
            const int cols = 12;
            const int rows = 14;
            var verts = new Vector3[(cols + 1) * (rows + 1)];
            var uvs = new Vector2[(cols + 1) * (rows + 1)];
            var norms = new Vector3[(cols + 1) * (rows + 1)];
            var tris = new int[cols * rows * 6];
            int vi = 0;
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows; // 0 = top-back lip, 1 = bottom mist fade
                float vUv = 1f - t;        // v=1 at back lip, v=0 at bottom mist
                float y, z;
                if (t <= 0.12f)
                {
                    // Flat horizontal lip extending slightly back over top water tile
                    float k = t / 0.12f;
                    y = 0.014f;
                    z = Mathf.Lerp(lipBack, 0.02f, k);
                }
                else if (t <= 0.28f)
                {
                    // Smooth rounded quarter-arc roll-over over cliff corner
                    float k = (t - 0.12f) / 0.16f;
                    float ang = k * Mathf.PI * 0.5f;
                    y = 0.014f - (1f - Mathf.Cos(ang)) * arcR;
                    z = 0.02f - Mathf.Sin(ang) * arcR;
                }
                else
                {
                    // Gentle parabolic free-fall arc curving slightly outward (-Z)
                    float k = (t - 0.28f) / 0.72f;
                    y = (0.014f - arcR) - k * (dropH - arcR);
                    z = (0.02f - arcR) - (k * k) * outBow;
                }
                float flare = 1f + Mathf.Sin(t * Mathf.PI) * 0.03f;
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float x = (u - 0.5f) * width * flare;
                    verts[vi] = new Vector3(x, y, z);
                    uvs[vi] = new Vector2(u, vUv);
                    norms[vi] = Vector3.back;
                    vi++;
                }
            }
            int ti = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * (cols + 1) + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + (cols + 1);
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }
            var m = new Mesh { name = "ParabolicWaterfall" };
            m.vertices = verts;
            m.uv = uvs;
            m.normals = norms;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        private void BuildMergedWaterfalls(WorldContext ctx, List<WaterfallData> list)
        {
            if (list == null || list.Count == 0) return;
            var used = new bool[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                if (used[i]) continue;
                var seed = list[i];
                var run = new List<WaterfallData> { seed };
                used[i] = true;
                bool horizontalRun = (seed.face == RampDir.N || seed.face == RampDir.S);
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    for (int j = 0; j < list.Count; j++)
                    {
                        if (used[j]) continue;
                        var cand = list[j];
                        if (cand.face != seed.face || cand.topElev != seed.topElev) continue;
                        foreach (var r in run)
                        {
                            bool adj = horizontalRun
                                ? (cand.z == r.z && Mathf.Abs(cand.x - r.x) == 1)
                                : (cand.x == r.x && Mathf.Abs(cand.z - r.z) == 1);
                            if (adj) { run.Add(cand); used[j] = true; grew = true; break; }
                        }
                    }
                }
                BuildWaterfallRun(ctx, run);
            }
        }

        private void BuildWaterfallRun(WorldContext ctx, List<WaterfallData> run)
        {
            const float stepH = DioramaGameController.StepH;
            var wf0 = run[0];
            float minX = 999f, maxX = -999f, minZ = 999f, maxZ = -999f;
            foreach (var r in run)
            {
                if (r.x < minX) minX = r.x;
                if (r.x > maxX) maxX = r.x;
                if (r.z < minZ) minZ = r.z;
                if (r.z > maxZ) maxZ = r.z;
            }
            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            int count = run.Count;
            float width = count * 1.00f;
            float dropH = wf0.topElev * stepH + 1.05f;
            Vector3 wp = ctx.gridToWorld(cx, cz, wf0.topElev);

            float fx = wp.x, fz = wp.z;
            Quaternion sheetRot = Quaternion.identity;
            Vector3 outDir = Vector3.back;
            if (wf0.face == RampDir.E) { fx += 0.505f; sheetRot = Quaternion.Euler(0f, -90f, 0f); outDir = Vector3.right; }
            else if (wf0.face == RampDir.W) { fx -= 0.505f; sheetRot = Quaternion.Euler(0f, 90f, 0f); outDir = Vector3.left; }
            else if (wf0.face == RampDir.S) { fz += 0.505f; sheetRot = Quaternion.Euler(0f, 180f, 0f); outDir = Vector3.forward; }
            else { fz -= 0.505f; outDir = Vector3.back; }

            // Single unified seamless parabolic waterfall mesh (ZERO center seam, ZERO white cylinder rod!)
            var sheet = new GameObject($"WaterfallRun_{wf0.face}_{count}");
            sheet.transform.SetParent(ctx.worldRoot, false);
            sheet.transform.localRotation = sheetRot;
            sheet.transform.localPosition = new Vector3(fx, wp.y + 0.005f, fz);
            sheet.AddComponent<MeshFilter>().sharedMesh = MakeParabolicWaterfallMesh(width, dropH, 0.28f, 0.19f, 0.20f);
            var mr = sheet.AddComponent<MeshRenderer>();
            if (ctx.waterfallSheetMat != null)
            {
                var runMat = new Material(ctx.waterfallSheetMat);
                runMat.name = $"WaterfallRunMat_{count}";
                if (runMat.HasProperty("_TilesX")) runMat.SetFloat("_TilesX", count);
                ctx.worldMaterials.Add(runMat);
                mr.sharedMaterial = runMat;
                if (ctx.waterfallRunMats != null) ctx.waterfallRunMats.Add(runMat);
            }

            // Sculpted asymmetric 3D cloud-mist puffs echoing the toybox sky clouds (softly emissive per TOD, zero dark blobs or sphere creases!)
            Vector3 basePos = new Vector3(fx, wp.y - dropH + 0.30f, fz) + outDir * 0.18f;
            int puffCount = Mathf.Max(5, count * 4);
            var mistMat = ctx.cloneLit(ctx.baseLitEmissiveMat != null ? ctx.baseLitEmissiveMat : ctx.cloudMat, Palette.PureWhite, 0.10f, Palette.PureWhite, 0.22f);
            for (int mi = 0; mi < puffCount; mi++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = "MistPuff3D";
                ctx.safeDestroy(puff.GetComponent<Collider>());
                puff.transform.SetParent(ctx.worldRoot, false);
                var pr = puff.GetComponent<Renderer>();
                pr.sharedMaterial = mistMat;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pr.receiveShadows = false;
                float tLine = mi / (float)Mathf.Max(1, puffCount - 1);
                float spread = Mathf.Lerp(-width * 0.38f, width * 0.38f, tLine);
                float asymY = (mi % 3 == 0 ? 0.16f : (mi % 3 == 1 ? -0.04f : 0.07f));
                float dx = (wf0.face == RampDir.N || wf0.face == RampDir.S) ? spread : outDir.x * ((mi % 2) * 0.08f);
                float dz = (wf0.face == RampDir.E || wf0.face == RampDir.W) ? spread : outDir.z * ((mi % 2) * 0.08f);
                float baseSz = (mi == 0 || mi == puffCount - 1) ? 0.44f : (mi % 2 == 0 ? 0.66f : 0.56f);
                ctx.splashes.Add(new SplashRt
                {
                    tr = puff.transform, mat = mistMat, isRing = false,
                    basePos = basePos + new Vector3(dx, asymY, dz),
                    t = mi / (float)puffCount, speed = 0.55f + (mi % 3) * 0.12f,
                    phase = mi * 1.4f, driftX = outDir.x * 0.03f, driftZ = outDir.z * 0.03f,
                    maxScale = baseSz, riseH = 0.09f, baseAlpha = 1.0f, tint = Palette.PureWhite,
                });
            }
        }

        private void BuildSlideBlock(WorldContext ctx, SlideBlockData sb)
        {
            const float stepH = DioramaGameController.StepH;
            var g = new GameObject("SlideBlock_" + sb.id);
            g.transform.SetParent(ctx.worldRoot, false);
            var hit = new HitInfo { kind = HitKind.SlideBlock, id = sb.id };

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(g.transform, false);
            body.transform.localPosition = new Vector3(0f, -stepH * 0.46f, 0f);
            body.transform.localScale = new Vector3(0.98f, stepH * 0.92f, 0.98f);
            body.GetComponent<Renderer>().sharedMaterial = ctx.cloneLit(ctx.cliffMat, sb.color, 0.45f, null, 0f);
            body.AddComponent<HitProxy>().info = hit;

            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.transform.SetParent(g.transform, false);
            trim.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            trim.transform.localScale = new Vector3(1.04f, 0.14f, 1.04f);
            trim.GetComponent<Renderer>().sharedMaterial = ctx.cloudMat;
            trim.AddComponent<HitProxy>().info = hit;

            var badge = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            badge.transform.SetParent(g.transform, false);
            badge.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            badge.transform.localScale = new Vector3(0.46f, 0.04f, 0.46f);
            badge.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
            badge.AddComponent<HitProxy>().info = hit;

            int cx = sb.extended ? sb.bx : sb.ax;
            int cz = sb.extended ? sb.bz : sb.az;
            g.transform.localPosition = ctx.gridToWorld(cx, cz, sb.elev);
            ctx.slides[sb.id] = new SlideRt { def = sb, go = g, t = sb.extended ? 1f : 0f, targetT = sb.extended ? 1f : 0f, glow = badge.GetComponent<Renderer>() };
        }

        private void BuildElevator(WorldContext ctx, ElevatorData el)
        {
            const float stepH = DioramaGameController.StepH;
            var plat = new GameObject("Elevator_" + el.id);
            plat.transform.SetParent(ctx.worldRoot, false);
            var hit = new HitInfo { kind = HitKind.Elevator, id = el.id };

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(plat.transform, false);
            disc.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            disc.transform.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            disc.GetComponent<Renderer>().sharedMaterial = ctx.cloneLit(ctx.cliffMat, Palette.FlowerPink, 0.4f, null, 0f);
            disc.AddComponent<HitProxy>().info = hit;

            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ctx.safeDestroy(p.GetComponent<Collider>());
                p.transform.SetParent(plat.transform, false);
                p.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.46f, -0.04f, Mathf.Sin(a) * 0.46f);
                p.transform.localScale = new Vector3(0.32f, 0.14f, 0.32f);
                p.GetComponent<Renderer>().sharedMaterial = ctx.stepMat;
            }

            plat.transform.localPosition = ctx.gridToWorld(el.x, el.z, el.currentUp ? el.highElev : el.lowElev);

            float trackH = (el.highElev - el.lowElev + 1.2f) * stepH;
            var track = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ctx.safeDestroy(track.GetComponent<Collider>());
            track.transform.SetParent(ctx.worldRoot, false);
            var tb = ctx.gridToWorld(el.x, el.z, el.lowElev);
            track.transform.localPosition = new Vector3(tb.x, tb.y + trackH * 0.5f - stepH * 0.8f, tb.z);
            track.transform.localScale = new Vector3(0.18f, trackH * 0.5f, 0.18f);
            track.GetComponent<Renderer>().sharedMaterial = ctx.cloneTransparentUnlit(null, Palette.StepMarble, 0.32f, ctx.worldMaterials);
            var trackCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ctx.safeDestroy(trackCap.GetComponent<Collider>());
            trackCap.transform.SetParent(ctx.worldRoot, false);
            trackCap.transform.localPosition = new Vector3(tb.x, tb.y + trackH - stepH * 0.8f, tb.z);
            trackCap.transform.localScale = new Vector3(0.28f, 0.04f, 0.28f);
            trackCap.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;

            var hub = BuildFlowerWheel(ctx, el.wheelX, el.wheelZ, el.wheelElev, new HitInfo { kind = HitKind.ElevWheel, id = el.id });
            ctx.elevs[el.id] = new ElevRt { def = el, platform = plat, wheelHub = hub, t = el.currentUp ? 1f : 0f, targetT = el.currentUp ? 1f : 0f };
        }

        private void BuildBridge(WorldContext ctx, BridgeData br)
        {
            var rt = new BridgeRt { def = br, t = br.open ? 1f : 0f, targetT = br.open ? 1f : 0f };
            foreach (var tile in br.tiles)
            {
                Vector3 wp = ctx.gridToWorld(tile.x, tile.y, tile.z);
                for (int i = 0; i < 6; i++)
                {
                    var slat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slat.transform.SetParent(ctx.worldRoot, false);
                    slat.transform.localPosition = new Vector3(wp.x, wp.y - 0.06f, wp.z - 0.4f + i * 0.16f);
                    slat.transform.localScale = br.open ? new Vector3(0.96f, 0.12f, 0.16f) : Vector3.one * 0.01f;
                    slat.SetActive(br.open);
                    slat.GetComponent<Renderer>().sharedMaterial = ctx.cloneLit(ctx.cliffMat, Palette.Rainbow[i % Palette.Rainbow.Length], 0.5f, Palette.Rainbow[i % Palette.Rainbow.Length], 0.25f);
                    slat.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Tile, x = tile.x, z = tile.y, elev = tile.z };
                    rt.slats.Add(slat);
                }
            }
            rt.wheelHub = BuildFlowerWheel(ctx, br.wheelX, br.wheelZ, br.wheelElev, new HitInfo { kind = HitKind.BridgeWheel, id = br.id });
            ctx.bridges[br.id] = rt;
        }

        private Transform BuildFlowerWheel(WorldContext ctx, int x, int z, int elev, HitInfo hit)
        {
            var g = new GameObject("Wheel_" + hit.id);
            g.transform.SetParent(ctx.worldRoot, false);
            g.transform.localPosition = ctx.gridToWorld(x, z, elev);

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.transform.SetParent(g.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            post.transform.localScale = new Vector3(0.18f, 0.36f, 0.18f);
            post.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
            post.AddComponent<HitProxy>().info = hit;

            var hub = new GameObject("Hub").transform;
            hub.SetParent(g.transform, false);
            hub.localPosition = new Vector3(0f, 0.74f, 0f);
            var center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            center.transform.SetParent(hub, false);
            center.transform.localScale = Vector3.one * 0.26f;
            center.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
            center.AddComponent<HitProxy>().info = hit;

            var petalMat = ctx.cloneLit(ctx.cliffMat, Palette.FlowerPink, 0.45f, Palette.RibbonGlow, 0.25f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                knob.transform.SetParent(hub, false);
                knob.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.32f, 0f, Mathf.Sin(a) * 0.32f);
                knob.transform.localScale = Vector3.one * 0.18f;
                knob.GetComponent<Renderer>().sharedMaterial = petalMat;
                knob.AddComponent<HitProxy>().info = hit;
            }
            return hub;
        }

        private void BuildPluckRibbon(WorldContext ctx, PluckData pl)
        {
            var g = new GameObject("Pluck_" + pl.id);
            g.transform.SetParent(ctx.worldRoot, false);
            g.transform.localPosition = ctx.gridToWorld(pl.x, pl.z, pl.elev);
            var hit = new HitInfo { kind = HitKind.Pluck, id = pl.id };

            var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ctx.safeDestroy(mound.GetComponent<Collider>());
            mound.transform.SetParent(g.transform, false);
            mound.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            mound.transform.localScale = new Vector3(0.46f, 0.22f, 0.46f);
            mound.GetComponent<Renderer>().sharedMaterial = ctx.cloneLit(ctx.cliffMat, Palette.SoilMound, 0.1f, null, 0f);

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.transform.SetParent(g.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            stem.transform.localScale = new Vector3(0.10f, 0.14f, 0.10f);
            stem.GetComponent<Renderer>().sharedMaterial = ctx.cloneLit(ctx.cliffMat, Palette.StemGreen, 0.2f, null, 0f);
            stem.AddComponent<HitProxy>().info = hit;

            var bowMat = ctx.cloneLit(ctx.cliffMat, Palette.RibbonPink, 0.4f, Palette.RibbonGlow, 0.28f);
            for (int side = -1; side <= 1; side += 2)
            {
                var loop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                loop.transform.SetParent(g.transform, false);
                loop.transform.localPosition = new Vector3(side * 0.13f, 0.36f, 0f);
                loop.transform.localScale = new Vector3(0.24f, 0.16f, 0.14f);
                loop.GetComponent<Renderer>().sharedMaterial = bowMat;
                loop.AddComponent<HitProxy>().info = hit;
            }
            var gem = CreateShapeGO("Gem", MeshHelper.Octahedron(), true);
            gem.transform.SetParent(g.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            gem.transform.localScale = Vector3.one * 0.16f;
            gem.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
            gem.AddComponent<HitProxy>().info = hit;

            ctx.plucks[pl.id] = g;
        }

        private void BuildRose(WorldContext ctx, RoseData r)
        {
            var g = new GameObject("Rose_" + r.id);
            g.transform.SetParent(ctx.worldRoot, false);
            g.transform.localPosition = ctx.gridToWorld(r.x, r.z, r.elev);
            var col = g.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.30f, 0f);
            col.radius = 0.38f;
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Rose, id = r.id, x = r.x, z = r.z };

            var prefab = ctx.loadModelPrefab("rose_3d");
            if (prefab != null)
            {
                var inst = UnityEngine.Object.Instantiate(prefab, g.transform, false);
                inst.transform.localScale = Vector3.one * 0.92f;
                ctx.normalizeModelMaterials(inst);
            }
            ctx.roses[r.id] = g;
        }

        private void BuildChest(WorldContext ctx, ChestData c)
        {
            float s = c.isCrownFinale ? 1.22f : 1.0f;
            var g = new GameObject("Chest_" + c.id);
            g.transform.SetParent(ctx.worldRoot, false);
            Vector3 wp = ctx.gridToWorld(c.x, c.z, c.elev);
            g.transform.localPosition = wp;
            var col = g.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f * s, 0f);
            col.size = new Vector3(0.84f * s, 0.72f * s, 0.62f * s);
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Chest, id = c.id, x = c.x, z = c.z };

            Transform lidTr = null;
            Quaternion lidBaseRot = Quaternion.identity;
            var prefab = ctx.loadModelPrefab("chest_3d");
            if (prefab != null)
            {
                var inst = UnityEngine.Object.Instantiate(prefab, g.transform, false);
                inst.transform.localScale = inst.transform.localScale * s;
                ctx.normalizeModelMaterials(inst);
                lidTr = FindChildDeep(inst.transform, "Lid");
                if (lidTr != null)
                {
                    lidBaseRot = lidTr.localRotation;
                    if (c.opened) lidTr.localRotation = lidBaseRot * Quaternion.Euler(-105f, 0f, 0f);
                }
            }

            GameObject halo = null, crown = null;
            if (!c.opened)
            {
                halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ctx.safeDestroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(ctx.worldRoot, false);
                halo.transform.localPosition = wp + Vector3.up * 0.03f;
                halo.transform.localScale = new Vector3(0.92f, 0.015f, 0.92f);
                halo.GetComponent<Renderer>().sharedMaterial = ctx.cloneTransparentUnlit(null, c.isCrownFinale ? Palette.GoldAccent : Palette.FlowerPink, 0.55f, ctx.worldMaterials);

                if (c.isCrownFinale)
                {
                    crown = CreateShapeGO("CrownGem", MeshHelper.Octahedron());
                    crown.transform.SetParent(ctx.worldRoot, false);
                    crown.transform.localPosition = wp + Vector3.up * 0.96f;
                    crown.transform.localScale = Vector3.one * 0.24f;
                    crown.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
                }
            }
            float startAng = c.opened ? -105f : 0f;
            ctx.chests[c.id] = new ChestRt { def = c, go = g, lidTr = lidTr, lidBaseRot = lidBaseRot, lidAngle = startAng, targetLidAngle = startAng, halo = halo, crown = crown, crownBaseY = wp.y + 1.48f };
        }

        private void BuildCreature(WorldContext ctx, CreatureData cr)
        {
            var g = new GameObject("Creature_" + cr.id);
            g.transform.SetParent(ctx.worldRoot, false);
            g.transform.localPosition = ctx.gridToWorld(cr.x, cr.z, cr.elev);
            ctx.addContactShadow(g.transform, 0.65f * cr.scale);

            var col = g.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.45f * cr.scale, 0f);
            col.radius = 0.48f * cr.scale;
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Creature, id = cr.id, x = Mathf.RoundToInt(cr.x), z = Mathf.RoundToInt(cr.z), voiceKey = cr.voiceKey };

            Transform visualTr = g.transform;
            Transform wingL = null, wingR = null, tail = null;
            Quaternion wingLBase = Quaternion.identity, wingRBase = Quaternion.identity, tailBase = Quaternion.identity;
            float baseY = cr.isFairy ? 0.55f : 0f;

            var prefab = ctx.loadModelPrefab("creature_" + cr.sprite);
            if (prefab != null)
            {
                var pivot = new GameObject("CreaturePivot");
                pivot.transform.SetParent(g.transform, false);
                pivot.transform.localPosition = new Vector3(0f, baseY, 0f);
                pivot.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                var inst = UnityEngine.Object.Instantiate(prefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * cr.scale;
                ctx.normalizeModelMaterials(inst);
                visualTr = pivot.transform;
                wingL = FindChildDeep(inst.transform, "WingL");
                wingR = FindChildDeep(inst.transform, "WingR");
                tail = FindChildDeep(inst.transform, "Tail");
                if (wingL != null) wingLBase = wingL.localRotation;
                if (wingR != null) wingRBase = wingR.localRotation;
                if (tail != null) tailBase = tail.localRotation;
            }
            ctx.creatures[cr.id] = new CreatureRt { def = cr, visualTr = visualTr, wingL = wingL, wingR = wingR, tail = tail, wingLBase = wingLBase, wingRBase = wingRBase, tailBase = tailBase, baseY = baseY, phase = UnityEngine.Random.Range(0f, 6.28f) };
        }

        private void BuildProp(WorldContext ctx, PropData p)
        {
            var g = new GameObject("Prop_" + p.id);
            g.transform.SetParent(ctx.worldRoot, false);
            Vector3 wp = ctx.gridToWorld(p.x, p.z, p.elev);
            g.transform.localPosition = wp;

            // Issue #12: compact lower trunk collider so tree canopies never steal taps from tiles behind them!
            bool isTree = !string.IsNullOrEmpty(p.kind) && p.kind.StartsWith("tree_", StringComparison.Ordinal);
            var col = g.AddComponent<CapsuleCollider>();
            if (isTree)
            {
                col.center = new Vector3(0f, 0.26f * p.scale, 0f);
                col.radius = 0.24f * p.scale;
                col.height = 0.52f * p.scale;
            }
            else
            {
                col.center = new Vector3(0f, 0.36f * p.scale, 0f);
                col.radius = 0.34f * p.scale;
                col.height = 0.72f * p.scale;
            }
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Prop, id = p.id, propKind = p.kind, x = Mathf.RoundToInt(p.x), z = Mathf.RoundToInt(p.z), elev = p.elev };

            Transform swingSeat = null;
            Quaternion seatBaseRot = Quaternion.identity;
            var prefab = ctx.loadModelPrefab("prop_" + p.kind);
            if (prefab != null)
            {
                var pivot = new GameObject("PropPivot");
                pivot.transform.SetParent(g.transform, false);
                var inst = UnityEngine.Object.Instantiate(prefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * p.scale;
                ctx.normalizeModelMaterials(inst);
                if (p.kind == "magic_swing")
                {
                    swingSeat = FindChildDeep(inst.transform, "Seat");
                    if (swingSeat != null) seatBaseRot = swingSeat.localRotation;
                }
            }
            ctx.props[p.id] = new PropRt { def = p, tr = g.transform, swingSeat = swingSeat, seatBaseRot = seatBaseRot };

            if (p.kind == "decor_lantern")
            {
                var lGo = new GameObject("LanternLight");
                lGo.transform.SetParent(g.transform, false);
                lGo.transform.localPosition = new Vector3(0.24f * p.scale, 0.85f * p.scale, 0f);
                var light = lGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Palette.WandLight;
                light.range = 3.0f;
                light.intensity = 0.35f;
                ctx.lanternLights.Add(light);
            }
        }

        private void Build3DPinkCastle(WorldContext ctx, CastleData cfg)
        {
            var castle = new GameObject("FairytalePinkCastle3D");
            castle.transform.SetParent(ctx.worldRoot, false);
            castle.transform.localPosition = ctx.gridToWorld(cfg.x, cfg.z, cfg.elev);
            ctx.castleWorldPos = castle.transform.position;

            var castlePrefab = ctx.loadModelPrefab("castle_3d");
            if (castlePrefab != null)
            {
                var pivot = new GameObject("CastlePivot");
                pivot.transform.SetParent(castle.transform, false);
                var inst = UnityEngine.Object.Instantiate(castlePrefab, pivot.transform, false);
                inst.name = "Castle3DVisual";
                ctx.normalizeModelMaterials(inst);

                foreach (var rend in inst.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in rend.sharedMaterials)
                    {
                        if (m == null) continue;
                        if ((m.name.Contains("castle_glass_tex") || m.name.Contains("CastleWindowGlass") || m.name.Contains("CastleWindowGlow")) && !ctx.castleWindowMats.Contains(m))
                            ctx.castleWindowMats.Add(m);
                        else if (m.name.Contains("castle_door_tex") && !ctx.castleDoorMats.Contains(m))
                            ctx.castleDoorMats.Add(m);
                        else if ((m.name.Contains("CastleFlagPink") || m.name.Contains("castle_flag_tex")) && !ctx.castleFlagMats.Contains(m))
                            ctx.castleFlagMats.Add(m);
                        else if (m.name.Contains("castle_clock_tex") && !ctx.castleClockMats.Contains(m))
                            ctx.castleClockMats.Add(m);
                    }
                }

                var foundFlags = new List<Transform>();
                foreach (var tr in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("Flag_", StringComparison.Ordinal))
                        foundFlags.Add(tr);
                }
                foreach (var fl in foundFlags)
                {
                    var fp = new GameObject("FlagPivot_" + fl.name);
                    fp.transform.SetParent(castle.transform, false);
                    fp.transform.position = fl.position;
                    fp.transform.localRotation = Quaternion.identity;
                    fl.SetParent(fp.transform, true);
                    ctx.castleFlags.Add(fp.transform);
                }

                var gateHit = new GameObject("CastleGateTrigger");
                gateHit.transform.SetParent(castle.transform, false);
                gateHit.transform.localPosition = new Vector3(0f, 0.60f, 0.88f);
                var box = gateHit.AddComponent<BoxCollider>();
                box.size = new Vector3(0.86f, 1.18f, 0.48f);
                gateHit.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.CastleGate, x = Mathf.RoundToInt(cfg.gateX), z = Mathf.RoundToInt(cfg.gateZ) };

                foreach (var lx in new[] { -0.62f, 0.62f })
                {
                    var lg = new GameObject(lx < 0f ? "LanternLight_L" : "LanternLight_R");
                    lg.transform.SetParent(castle.transform, false);
                    lg.transform.localPosition = new Vector3(lx, 0.72f, 1.18f);
                    var ll = lg.AddComponent<Light>();
                    ll.type = LightType.Point;
                    ll.color = Palette.Hex("#FFAC42");
                    ll.range = 2.6f;
                    ll.intensity = 0.10f;
                    ctx.castleLanternLights.Add(ll);
                }

                var fbxGateLight = new GameObject("GateLight");
                fbxGateLight.transform.SetParent(castle.transform, false);
                fbxGateLight.transform.localPosition = new Vector3(0f, 0.45f, 1.55f);
                var fbxLight = fbxGateLight.AddComponent<Light>();
                fbxLight.type = LightType.Point;
                fbxLight.color = Palette.Hex("#FFB85C");
                fbxLight.range = 3.2f;
                fbxLight.intensity = 0.20f;
                ctx.castlePortalLight = fbxLight;

                var sLight = new GameObject("SpireGlowLight");
                sLight.transform.SetParent(castle.transform, false);
                sLight.transform.localPosition = new Vector3(0f, 2.85f, 1.38f);
                var sl = sLight.AddComponent<Light>();
                sl.type = LightType.Point;
                sl.color = Palette.Hex("#FFC870");
                sl.range = 4.0f;
                sl.intensity = 0.15f;
                ctx.castleSpireLight = sl;
                return;
            }

            // Fallback primitive castle if FBX is somehow missing
            var wallMat = ctx.cloneLit(ctx.cliffMat, Palette.CastleCream, 0.3f, null, 0f);
            var trimMat = ctx.cloneLit(ctx.cliffMat, Palette.CastleTrim, 0.35f, null, 0f);
            var roofMat = ctx.cloneLit(ctx.cliffMat, Palette.CastleRoof, 0.4f, null, 0f);
            var gateMat = ctx.cloneTransparentUnlit(null, Palette.GateGoldGlow, 1f, ctx.worldMaterials);
            var winMat = ctx.cloneTransparentUnlit(null, Palette.WindowWarm, 1f, ctx.worldMaterials);

            var keep = GameObject.CreatePrimitive(PrimitiveType.Cube);
            keep.transform.SetParent(castle.transform, false);
            keep.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            keep.transform.localScale = new Vector3(1.9f, 1.85f, 1.35f);
            keep.GetComponent<Renderer>().sharedMaterial = wallMat;

            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ctx.safeDestroy(band.GetComponent<Collider>());
            band.transform.SetParent(castle.transform, false);
            band.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            band.transform.localScale = new Vector3(2.0f, 0.16f, 1.45f);
            band.GetComponent<Renderer>().sharedMaterial = trimMat;

            Vector2[] corners = { new Vector2(-0.95f, -0.65f), new Vector2(0.95f, -0.65f), new Vector2(-0.95f, 0.65f), new Vector2(0.95f, 0.65f) };
            foreach (var c in corners)
            {
                var tw = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tw.transform.SetParent(castle.transform, false);
                tw.transform.localPosition = new Vector3(c.x, 1.18f, c.y);
                tw.transform.localScale = new Vector3(0.68f, 1.18f, 0.68f);
                tw.GetComponent<Renderer>().sharedMaterial = trimMat;

                var rf = CreateShapeGO("TurretRoof", MeshHelper.Cone(14));
                rf.transform.SetParent(castle.transform, false);
                rf.transform.localPosition = new Vector3(c.x, 2.84f, c.y);
                rf.transform.localScale = new Vector3(0.92f, 1.05f, 0.92f);
                rf.GetComponent<Renderer>().sharedMaterial = roofMat;

                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ctx.safeDestroy(ball.GetComponent<Collider>());
                ball.transform.SetParent(castle.transform, false);
                ball.transform.localPosition = new Vector3(c.x, 3.42f, c.y);
                ball.transform.localScale = Vector3.one * 0.18f;
                ball.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;
            }

            var mid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mid.transform.SetParent(castle.transform, false);
            mid.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            mid.transform.localScale = new Vector3(0.94f, 1.55f, 0.94f);
            mid.GetComponent<Renderer>().sharedMaterial = wallMat;

            var midRoof = CreateShapeGO("MidRoof", MeshHelper.Cone(16));
            midRoof.transform.SetParent(castle.transform, false);
            midRoof.transform.localPosition = new Vector3(0f, 4.18f, 0f);
            midRoof.transform.localScale = new Vector3(1.24f, 1.35f, 1.24f);
            midRoof.GetComponent<Renderer>().sharedMaterial = roofMat;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ctx.safeDestroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(castle.transform, false);
            pole.transform.localPosition = new Vector3(0f, 5.1f, 0f);
            pole.transform.localScale = new Vector3(0.06f, 0.34f, 0.06f);
            pole.GetComponent<Renderer>().sharedMaterial = ctx.goldMat;

            var flag = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ctx.safeDestroy(flag.GetComponent<Collider>());
            flag.transform.SetParent(castle.transform, false);
            flag.transform.localPosition = new Vector3(0.24f, 5.26f, 0f);
            flag.transform.localScale = new Vector3(0.48f, 0.25f, 1f);
            flag.GetComponent<Renderer>().sharedMaterial = ctx.cloneTransparentUnlit(null, Palette.CastleFlag, 1f, ctx.worldMaterials);
            ctx.castleFlags.Add(flag.transform);

            var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.transform.SetParent(castle.transform, false);
            gate.transform.localPosition = new Vector3(0f, 0.45f, 0.72f);
            gate.transform.localScale = new Vector3(0.68f, 0.9f, 0.12f);
            gate.GetComponent<Renderer>().sharedMaterial = gateMat;
            gate.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.CastleGate, x = Mathf.RoundToInt(cfg.gateX), z = Mathf.RoundToInt(cfg.gateZ) };

            Vector3[] wins =
            {
                new Vector3(-0.5f, 1.35f, 0.69f), new Vector3(0.5f, 1.35f, 0.69f),
                new Vector3(-0.5f, 1.35f, -0.69f), new Vector3(0.5f, 1.35f, -0.69f),
                new Vector3(0f, 3.05f, 0.48f), new Vector3(0f, 3.05f, -0.48f),
            };
            foreach (var w in wins)
            {
                var wg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ctx.safeDestroy(wg.GetComponent<Collider>());
                wg.transform.SetParent(castle.transform, false);
                wg.transform.localPosition = w;
                wg.transform.localScale = new Vector3(0.22f, 0.30f, 0.08f);
                wg.GetComponent<Renderer>().sharedMaterial = winMat;
            }

            var gLight = new GameObject("GateLight");
            gLight.transform.SetParent(castle.transform, false);
            gLight.transform.localPosition = new Vector3(0f, 0.8f, 1.2f);
            var l = gLight.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = Palette.WandLight;
            l.range = 5f;
            l.intensity = 1.4f;
            ctx.lanternLights.Add(l);
        }
    }

    internal static class MeshHelper
    {
        private static Mesh _octa;
        private static readonly Dictionary<int, Mesh> _cones = new Dictionary<int, Mesh>();

        public static Mesh Octahedron()
        {
            if (_octa != null) return _octa;
            Vector3 top = new Vector3(0, 0.5f, 0), bot = new Vector3(0, -0.5f, 0);
            Vector3 px = new Vector3(0.5f, 0, 0), nx = new Vector3(-0.5f, 0, 0);
            Vector3 pz = new Vector3(0, 0, 0.5f), nz = new Vector3(0, 0, -0.5f);
            Vector3[] verts = { top, pz, px, top, px, nz, top, nz, nx, top, nx, pz, bot, px, pz, bot, nz, px, bot, nx, nz, bot, pz, nx };
            int[] tris = new int[verts.Length];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            _octa = new Mesh { name = "Octahedron", vertices = verts, triangles = tris };
            _octa.RecalculateNormals();
            return _octa;
        }

        public static Mesh Cone(int segs = 14)
        {
            if (_cones.TryGetValue(segs, out var existing)) return existing;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            Vector3 apex = new Vector3(0f, 0.5f, 0f);
            Vector3 baseCenter = new Vector3(0f, -0.5f, 0f);
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                int idx = verts.Count;
                verts.Add(apex); verts.Add(p1); verts.Add(p0);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                int bi = verts.Count;
                verts.Add(baseCenter); verts.Add(p0); verts.Add(p1);
                tris.Add(bi); tris.Add(bi + 1); tris.Add(bi + 2);
            }
            var m = new Mesh { name = "Cone_" + segs, vertices = verts.ToArray(), triangles = tris.ToArray() };
            m.RecalculateNormals();
            _cones[segs] = m;
            return m;
        }
    }
}

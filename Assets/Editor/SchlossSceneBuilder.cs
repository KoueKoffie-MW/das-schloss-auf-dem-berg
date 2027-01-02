using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Schloss.Editor
{
    /// <summary>
    /// Automates crisp sprite import settings, Android Landscape player settings,
    /// URP Visual Baseline (Global Volume, ACES, Bloom, Vignette, Color Adjustments, Soft Key Light),
    /// and Main.unity scene assembly.
    /// </summary>
    public static class SchlossSceneBuilder
    {
        public static void ConfigureTextures()
        {
            string[] dirs = { "Assets/Resources/Sprites" };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var file in Directory.GetFiles(d, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; changed = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                    if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; changed = true; }
                    if (assetPath.EndsWith("tv_banner.png", StringComparison.OrdinalIgnoreCase) && imp.npotScale != TextureImporterNPOTScale.None)
                    {
                        imp.npotScale = TextureImporterNPOTScale.None;
                        changed = true;
                    }
                    if (changed) imp.SaveAndReimport();
                }
            }
        }

        private static Material CreateOrUpdateMaterial(string assetPath, string shaderName, Action<Material> configure)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null)
                throw new Exception($"Required shader not found in Editor: {shaderName}");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(sh);
                configure(mat);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = sh;
                configure(mat);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void EnsureTemplateMaterials(out Material litOpaque, out Material litEmissive, out Material litNormal, out Material unlitTransparent, out Material unlitCutout)
        {
            const string matDir = "Assets/Resources/Materials";
            if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);

            Texture2D sampleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Sprites/rose_collectible.png");

            litOpaque = CreateOrUpdateMaterial(matDir + "/BaseLitOpaque.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_Smoothness", 0.25f);
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", null);
                m.DisableKeyword("_EMISSION");
                m.renderQueue = -1;
            });

            litEmissive = CreateOrUpdateMaterial(matDir + "/BaseLitEmissive.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_Smoothness", 0.45f);
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", null);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.2f, 1f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                m.renderQueue = -1;
            });

            Texture2D sampleNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Models/Textures/castle_stone_nrm.png");
            litNormal = CreateOrUpdateMaterial(matDir + "/BaseLitNormal.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_Smoothness", 0.28f);
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", null);
                m.DisableKeyword("_EMISSION");
                m.EnableKeyword("_NORMALMAP");
                if (sampleNormal != null && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", sampleNormal);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.9f);
                m.renderQueue = -1;
            });

            unlitTransparent = CreateOrUpdateMaterial(matDir + "/BaseUnlitTransparent.mat", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.75f));
                m.SetTexture("_BaseMap", sampleTex);
            });

            unlitCutout = CreateOrUpdateMaterial(matDir + "/BaseUnlitCutout.mat", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.35f);
                m.SetFloat("_Cull", 0f);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", sampleTex);
            });
        }

        public static void ConfigureModels()
        {
            const string texDir = "Assets/Resources/Models/Textures";
            if (Directory.Exists(texDir))
            {
                foreach (var file in Directory.GetFiles(texDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool isNormal = assetPath.EndsWith("_nrm.png", StringComparison.OrdinalIgnoreCase);
                    TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    bool wantAlphaTrans = !isNormal;
                    bool changed = false;
                    if (imp.textureType != wantType) { imp.textureType = wantType; changed = true; }
                    if (imp.alphaIsTransparency != wantAlphaTrans) { imp.alphaIsTransparency = wantAlphaTrans; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; changed = true; }
                    if (imp.maxTextureSize != 512) { imp.maxTextureSize = 512; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string modelsDir = "Assets/Resources/Models";
            if (Directory.Exists(modelsDir))
            {
                foreach (var file in Directory.GetFiles(modelsDir, "*.fbx"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                    if (imp == null) continue;
                    bool changed = false;
                    if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
                    {
                        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                        changed = true;
                    }
                    if (imp.materialLocation != ModelImporterMaterialLocation.InPrefab)
                    {
                        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                        changed = true;
                    }
                    if (imp.importAnimation) { imp.importAnimation = false; changed = true; }
                    if (imp.meshCompression != ModelImporterMeshCompression.Medium) { imp.meshCompression = ModelImporterMeshCompression.Medium; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }
        }

        public static void SetupProjectAndBuildScene()
        {
            ConfigureTextures();
            ConfigureModels();

            // Android Landscape-Locked Player Settings
            PlayerSettings.companyName = "JanseVanRensburg";
            PlayerSettings.productName = "Das Schloss auf dem Berg";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.jansevanrensburg.dasschlossaufdemberg");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // NVIDIA Shield TV / Android TV compatibility & 320x180 banner
            PlayerSettings.Android.androidTVCompatibility = true;
            PlayerSettings.Android.androidBannerEnabled = true;
            PlayerSettings.Android.gamepadSupportLevel = AndroidGamepadSupportLevel.SupportsGamepad;
            PlayerSettings.Android.predictiveBackSupport = false;
            var tvBanner = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Sprites/tv_banner.png");
            if (tvBanner != null)
            {
                var banners = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.AdaptiveBanner);
                for (int i = 0; i < banners.Length; i++)
                    banners[i].SetTexture(tvBanner);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.AdaptiveBanner, banners);

                var psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (psAssets != null && psAssets.Length > 0)
                {
                    var so = new SerializedObject(psAssets[0]);
                    var bannerProp = so.FindProperty("m_AndroidBanners.banner");
                    if (bannerProp != null)
                    {
                        bannerProp.objectReferenceValue = tvBanner;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            // Quality tier: match mobile target cleanly
            string[] tiers = QualitySettings.names;
            if (tiers.Length > 0)
            {
                int pick = 0;
                for (int i = 0; i < tiers.Length; i++)
                {
                    if (tiers[i].ToLowerInvariant().Contains("mobile") || tiers[i].ToLowerInvariant().Contains("perform"))
                    {
                        pick = i;
                        break;
                    }
                }
                QualitySettings.SetQualityLevel(pick, true);
            }

            // Ensure Settings & Scenes folders exist
            if (!Directory.Exists("Assets/Settings")) Directory.CreateDirectory("Assets/Settings");
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists("Assets/Materials")) Directory.CreateDirectory("Assets/Materials");

            // Build or update Global Volume Profile in-place (avoids churned fileIDs across batchmode runs!)
            string profilePath = "Assets/Settings/FairytaleVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>(true);
                AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(tone);

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.16f;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.25f;
            EditorUtility.SetDirty(bloom);

            if (!profile.TryGet<Vignette>(out var vig))
            {
                vig = profile.Add<Vignette>(true);
                AssetDatabase.AddObjectToAsset(vig, profile);
            }
            vig.intensity.overrideState = true; vig.intensity.value = 0.14f;
            EditorUtility.SetDirty(vig);

            if (!profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(ca, profile);
            }
            ca.saturation.overrideState = true; ca.saturation.value = 12f;
            ca.contrast.overrideState = true; ca.contrast.value = 10f;
            EditorUtility.SetDirty(ca);

            EditorUtility.SetDirty(profile);

            // Persist serialized URP template materials so shader stripping keeps all variants on Android.
            EnsureTemplateMaterials(out var baseLitOpaque, out var baseLitEmissive, out var baseLitNormal, out var baseUnlitTransparent, out var baseUnlitCutout);
            AssetDatabase.SaveAssets();

            // Procedural Skybox Material so no default skybox remains
            string skyPath = "Assets/Materials/FairytaleSky.mat";
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skyMat == null)
            {
                var sh = Shader.Find("Skybox/Procedural");
                skyMat = new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Unlit"));
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", Palette.SkyMorning);
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", Palette.UiPinkSoft);
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }

            // Build fresh Main.unity
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyMorning;
            RenderSettings.ambientEquatorColor = Palette.CourtyardCream;
            RenderSettings.ambientGroundColor = Palette.HemiGroundMorn;

            // Main Camera + Orbit Rig
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 140f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyMorning;
            var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            camGo.transform.position = new Vector3(9.16f, 11.81f, 9.16f);
            camGo.transform.LookAt(new Vector3(0f, 1.55f, 0f));
            camGo.AddComponent<AudioListener>();
            var camRig = camGo.AddComponent<DioramaCameraRig>();

            // Warm Key Directional Light
            var lightGo = new GameObject("SunLight");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.SunMorning;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            // Global Volume (use sharedProfile so reference persists in scene asset)
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // EventSystem with InputSystemUIInputModule (never legacy StandaloneInputModule!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Hidden ShaderPreloadAnchor so URP shader stripping keeps every template variant in Main.unity
            var anchor = new GameObject("ShaderPreloadAnchor");
            anchor.transform.position = new Vector3(0f, -120f, 0f);
            var preloadMats = new[] { baseLitOpaque, baseLitEmissive, baseLitNormal, baseUnlitTransparent, baseUnlitCutout };
            for (int i = 0; i < preloadMats.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Preload_" + preloadMats[i].name;
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(anchor.transform, false);
                q.transform.localPosition = new Vector3(i * 0.01f, 0f, 0f);
                q.transform.localScale = Vector3.one * 0.001f;
                q.GetComponent<Renderer>().sharedMaterial = preloadMats[i];
            }

            // GameRoot with clean 1-MonoBehaviour-per-file controllers
            var rootGo = new GameObject("GameRoot");
            var audio = rootGo.AddComponent<DioramaAudio>();
            var dollhouse = rootGo.AddComponent<CastleDollhouse3D>();
            var ctrl = rootGo.AddComponent<DioramaGameController>();
            var hud = rootGo.AddComponent<DioramaHudController>();
            var inputCtrl = rootGo.AddComponent<DioramaInputController>();
            ctrl.InjectReferences(audio, camRig, sun, cam);
            ctrl.InjectDollhouse(dollhouse);
            ctrl.InjectTemplateMaterials(baseLitOpaque, baseLitEmissive, baseUnlitTransparent, baseUnlitCutout);
            dollhouse.InjectReferences(ctrl, audio, camRig, cam);
            hud.InjectReferences(ctrl, cam);
            inputCtrl.InjectReferences(ctrl, hud, dollhouse, camRig);
            EditorUtility.SetDirty(dollhouse);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(hud);
            EditorUtility.SetDirty(inputCtrl);
            EditorUtility.SetDirty(vol);
            EditorSceneManager.MarkSceneDirty(scene);

            string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SchlossSceneBuilder] SetupProjectAndBuildScene complete.");
        }

        private static void RenderToPng(Camera cam, int w, int h, string outPath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        private static void RenderWithHud(Camera cam, DioramaHudController hud, int w, int h, string outPath)
        {
            var rt3d = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var rtUi = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var uiCamGo = new GameObject("TempUiCaptureCam");
            var uiCam = uiCamGo.AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << 5;
            uiCam.orthographic = true;
            uiCam.orthographicSize = 5f;
            uiCam.nearClipPlane = 0.1f;
            uiCam.farClipPlane = 20f;
            uiCamGo.transform.position = new Vector3(0f, 0f, -5f);
            uiCamGo.transform.rotation = Quaternion.identity;
            var uiUac = uiCamGo.AddComponent<UniversalAdditionalCameraData>();
            uiUac.renderPostProcessing = false;

            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            int prevMask = cam.cullingMask;

            try
            {
                hud.SetCaptureUiLayer(true);
                hud.SetCaptureCamera(uiCam);
                Canvas.ForceUpdateCanvases();

                cam.cullingMask = prevMask & ~(1 << 5);
                cam.targetTexture = rt3d;
                cam.Render();

                uiCam.targetTexture = rtUi;
                uiCam.Render();

                RenderTexture.active = rt3d;
                var bgTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                bgTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);

                RenderTexture.active = rtUi;
                var uiTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                uiTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);

                var bgPx = bgTex.GetPixels32();
                var uiPx = uiTex.GetPixels32();
                for (int i = 0; i < bgPx.Length; i++)
                {
                    float dstA = uiPx[i].a / 255f;
                    if (dstA <= 0.002f) continue;
                    float a = Mathf.Clamp01(Mathf.Sqrt(dstA));
                    float inv = 1f - a;
                    bgPx[i].r = (byte)Mathf.Clamp(Mathf.RoundToInt(bgPx[i].r * inv + uiPx[i].r), 0, 255);
                    bgPx[i].g = (byte)Mathf.Clamp(Mathf.RoundToInt(bgPx[i].g * inv + uiPx[i].g), 0, 255);
                    bgPx[i].b = (byte)Mathf.Clamp(Mathf.RoundToInt(bgPx[i].b * inv + uiPx[i].b), 0, 255);
                }
                bgTex.SetPixels32(bgPx);
                bgTex.Apply();
                File.WriteAllBytes(outPath, bgTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(bgTex);
                UnityEngine.Object.DestroyImmediate(uiTex);
            }
            finally
            {
                cam.cullingMask = prevMask;
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                hud.SetCaptureUiLayer(false);
                UnityEngine.Object.DestroyImmediate(uiCamGo);
                UnityEngine.Object.DestroyImmediate(rt3d);
                UnityEngine.Object.DestroyImmediate(rtUi);
            }
        }

        private static void FrameOrbit(Camera cam, float az, float pol, float dist, float targetY)
        {
            cam.transform.position = new Vector3(
                Mathf.Sin(pol) * Mathf.Sin(az) * dist,
                Mathf.Cos(pol) * dist + targetY,
                Mathf.Sin(pol) * Mathf.Cos(az) * dist
            );
            cam.transform.LookAt(new Vector3(0f, targetY, 0f));
        }

        public static void RenderCharacterPortraits()
        {
            ConfigureModels();
            AssetDatabase.Refresh();

            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            if (ctrl == null) throw new Exception("RenderCharacterPortraits FAIL: DioramaGameController not found");
            ctrl.EnsureInitialized();

            var cam = Camera.main;
            if (cam == null) throw new Exception("RenderCharacterPortraits FAIL: Main Camera missing");

            string outDir = "Assets/Resources/Sprites";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            // Soft pastel studio backdrop color during portrait render
            Color prevBg = cam.backgroundColor;
            var prevClear = cam.clearFlags;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.UiPinkSoft;

            static void PreparePortraitStage(DioramaGameController c)
            {
                c.PreviewClearAmbientBubbles();
                var arch = GameObject.Find("Prop_rf_arch");
                if (arch != null) arch.SetActive(false);
                var fairy = GameObject.Find("Creature_rf_fairy");
                if (fairy != null) fairy.SetActive(false);
            }

            try
            {
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);

                // 1. Hero card portrait: Ansunet + Hobbi (consistent 3/4 portrait angle, zero arch/fountain tangent)
                ctrl.PreviewSetHero(HeroId.Ansunet);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                PreparePortraitStage(ctrl);
                ctrl.PreviewPlaceHero(4.35f, 7.2f, 1, -0.84f, 0.08f);
                ctrl.PreviewFaceCharactersFront();
                Vector3 aPos = ctrl.GetAnsunetWorldPosition();
                Vector3 hPos = ctrl.GetHobbiWorldPosition();
                Vector3 midA = Vector3.Lerp(aPos, hPos, 0.52f) + Vector3.up * 0.72f;
                cam.transform.position = midA + new Vector3(-0.98f, 0.24f, 2.95f);
                cam.transform.LookAt(midA);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, 512, 512, Path.Combine(outDir, "hero_card_ansunet.png"));

                // 2. Ansunet unified 3D studio wardrobe portraits for all 6 outfits
                foreach (OutfitId oid in DioramaLevels.AllOutfits)
                {
                    ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, oid);
                    PreparePortraitStage(ctrl);
                    ctrl.PreviewPlaceHero(4.0f, 7.2f, 1, 2.40f, 0.0f);
                    ctrl.PreviewFaceCharactersFront();
                    Vector3 ap = ctrl.GetAnsunetWorldPosition() + Vector3.up * 0.78f;
                    cam.transform.position = ap + new Vector3(-0.92f, 0.22f, 3.05f);
                    cam.transform.LookAt(ap);
                    ctrl.PositionSkyBackdrop();
                    RenderToPng(cam, 512, 512, Path.Combine(outDir, $"ansunet_{oid}.png"));
                }

                // 3. Hero card portrait: Mathilda + Owley (matched framing to Ansunet card, full Owley wings unclipped)
                ctrl.PreviewSetHero(HeroId.Mathilda);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                PreparePortraitStage(ctrl);
                ctrl.PreviewPlaceHero(4.38f, 7.2f, 1, -0.88f, 0.08f);
                ctrl.PreviewFaceCharactersFront();
                Vector3 mPos = ctrl.GetAnsunetWorldPosition();
                Vector3 oPos = ctrl.GetHobbiWorldPosition();
                Vector3 midM = Vector3.Lerp(mPos, oPos, 0.54f) + Vector3.up * 0.72f;
                cam.transform.position = midM + new Vector3(-0.98f, 0.24f, 3.05f);
                cam.transform.LookAt(midM);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, 512, 512, Path.Combine(outDir, "hero_card_mathilda.png"));

                // 4. Mathilda unified 3D studio wardrobe portraits for all 6 outfits
                foreach (OutfitId oid in DioramaLevels.AllOutfits)
                {
                    ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, oid);
                    PreparePortraitStage(ctrl);
                    ctrl.PreviewPlaceHero(4.0f, 7.2f, 1, 2.40f, 0.0f);
                    ctrl.PreviewFaceCharactersFront();
                    Vector3 mp = ctrl.GetAnsunetWorldPosition() + Vector3.up * 0.80f;
                    cam.transform.position = mp + new Vector3(-0.92f, 0.22f, 3.12f);
                    cam.transform.LookAt(mp);
                    ctrl.PositionSkyBackdrop();
                    RenderToPng(cam, 512, 512, Path.Combine(outDir, $"mathilda_{oid}.png"));
                }

                Debug.Log("[SchlossSceneBuilder] RenderCharacterPortraits PASS: 14 unified 3D portrait PNGs rendered to Assets/Resources/Sprites/.");
            }
            finally
            {
                cam.backgroundColor = prevBg;
                cam.clearFlags = prevClear;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            AssetDatabase.Refresh();
            ConfigureTextures();
            AssetDatabase.Refresh();
        }

        public static void VerifySceneRender()
        {
            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            if (ctrl == null) throw new Exception("VerifySceneRender FAIL: DioramaGameController not found in Main.unity");
            var hud = UnityEngine.Object.FindAnyObjectByType<DioramaHudController>();
            if (hud == null) throw new Exception("VerifySceneRender FAIL: DioramaHudController not found in Main.unity");

            ctrl.EnsureInitialized();
            var snap = ctrl.GetSnapshot();
            if (ctrl.WorldChildCount <= 50)
                throw new Exception($"VerifySceneRender FAIL: WorldChildCount too low ({ctrl.WorldChildCount})");
            if (snap.chestsTotal != 3)
                throw new Exception($"VerifySceneRender FAIL: expected 3 chestsTotal, got {snap.chestsTotal}");

            var cam = Camera.main;
            if (cam == null) throw new Exception("VerifySceneRender FAIL: Main Camera missing");
            var camRig = cam.GetComponent<DioramaCameraRig>();

            if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");
            const int w = 1280;
            const int h = 720;

            try
            {
                // Verify Ansunet has no raycast-blocking collider on _playerGroup
                var ansunetGo = GameObject.Find("Ansunet");
                if (ansunetGo == null) throw new Exception("VerifySceneRender FAIL: Ansunet object missing");
                if (ansunetGo.GetComponent<Collider>() != null)
                    throw new Exception("VerifySceneRender FAIL: Ansunet still has a Collider blocking taps!");

                // 1. Island 1 - Rose Fountain (Ansunet starter outfit) + ToyDock check
                ctrl.PreviewSetHero(HeroId.Ansunet);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewFaceCharactersFront();
                var snap1 = ctrl.GetSnapshot();
                if (snap1.toys == null || snap1.toys.Count != 3)
                    throw new Exception($"VerifySceneRender FAIL: Island I expected 3 toys, got {snap1.toys?.Count ?? -1}");

                // #12 checks: smooth corner-cutting, forgiving Island I west slide block & compact tree colliders
                var smoothTestPath = ctrl.VerifyPath(2f, 7f, 4, 6);
                if (smoothTestPath.Count == 0 || smoothTestPath.Count > 2)
                    throw new Exception($"VerifySceneRender FAIL: #12 expected smoothed path (1-2 waypoints) from (2,7) to (4,6), got {smoothTestPath.Count}");

                ctrl.ActivateToy(ToyKind.SlideBlock, "rf_block_west");
                ctrl.PreviewSnapSlideBlock("rf_block_west");
                var toggledWest = ctrl.GetSnapshot().toys.Find(t => t.id == "rf_block_west");
                if (toggledWest == null || !toggledWest.isActive)
                    throw new Exception("VerifySceneRender FAIL: ActivateToy failed to extend rf_block_west");
                var westBridgePath = ctrl.VerifyPath(2f, 7f, 0, 4);
                if (westBridgePath.Count == 0)
                    throw new Exception("VerifySceneRender FAIL: #12 Island I west slide block at B=(1,6) did not bridge (2,7)->(0,4)");
                ctrl.ActivateToy(ToyKind.SlideBlock, "rf_block_west");
                ctrl.PreviewSnapSlideBlock("rf_block_west");

                var treeGo = GameObject.Find("Prop_rf_t2");
                var treeCol = treeGo != null ? treeGo.GetComponent<CapsuleCollider>() : null;
                if (treeCol == null || treeCol.height > 0.70f)
                    throw new Exception($"VerifySceneRender FAIL: #12 Prop_rf_t2 collider too tall ({treeCol?.height ?? -1f})");
                float treeColH = treeCol.height;

                if (camRig != null) camRig.SnapImmediate();
                else FrameOrbit(cam, Mathf.PI * 0.25f, 0.90f, 13.4f, 1.55f);
                RenderToPng(cam, w, h, "Builds/verify_island1_rose_fountain.png");

                // 2. Unobstructed close-up of 3D Ansunet (starter) & 3D Hobbi
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                Vector3 aPos = ctrl.GetAnsunetWorldPosition();
                Vector3 hPos = ctrl.GetHobbiWorldPosition();
                Vector3 mid = (aPos + hPos) * 0.5f + Vector3.up * 0.68f;
                cam.transform.position = mid + new Vector3(0.15f, 0.28f, 2.75f);
                cam.transform.LookAt(mid);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_closeup_ansunet_hobbi.png");

                // 2b. Tight close-up of 3D Ansunet in pleated Crown Gown & 3D Hobbi
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.crown_gown);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_closeup_crown_gown.png");

                // 2c. Tight close-up of 3D Mathilda (starter) & 3D Owley (2-color yellow+red leopard owl)
                ctrl.PreviewSetHero(HeroId.Mathilda);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                Vector3 mPos = ctrl.GetAnsunetWorldPosition();
                Vector3 oPos = ctrl.GetHobbiWorldPosition();
                Vector3 midM = (mPos + oPos) * 0.5f + Vector3.up * 0.72f;
                cam.transform.position = midM + new Vector3(0.15f, 0.28f, 2.75f);
                cam.transform.LookAt(midM);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_closeup_mathilda_owley.png");

                // 2d. Tight close-up of 3D Mathilda in pleated Crown Gown & 3D Owley
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.crown_gown);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_closeup_mathilda_crown.png");

                // Switch back to Ansunet cleanly
                ctrl.PreviewSetHero(HeroId.Ansunet);

                // 3. Island 2 - Rainbow Elevator
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RainbowElevator, OutfitId.unicorn_gown);
                ctrl.PreviewFaceCharactersFront();
                var snap2 = ctrl.GetSnapshot();
                if (snap2.toys == null || snap2.toys.Count != 3)
                    throw new Exception($"VerifySceneRender FAIL: Island II expected 3 toys, got {snap2.toys?.Count ?? -1}");
                if (camRig != null) camRig.SnapImmediate();
                else FrameOrbit(cam, Mathf.PI * 0.22f, 0.88f, 15.2f, 2.0f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_island2_rainbow_elevator.png");

                // 4. Island 3 - Castle Tower (crown gown) + clean 3D capture
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.CastleTower, OutfitId.crown_gown);
                ctrl.PreviewFaceCharactersFront();
                var snap3 = ctrl.GetSnapshot();
                if (snap3.toys == null || snap3.toys.Count != 4)
                    throw new Exception($"VerifySceneRender FAIL: Island III expected 4 toys, got {snap3.toys?.Count ?? -1}");
                if (camRig != null) camRig.SnapImmediate();
                else FrameOrbit(cam, Mathf.PI * 0.20f, 0.88f, 16.6f, 2.45f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_island3_castle_tower.png");

                // 5. Zero-reading HUD + ToyDock captures + Celebration card + Splash picker
                hud.PreviewShowHudForCapture(cam);
                RenderWithHud(cam, hud, w, h, "Builds/verify_hud_island3_toydock.png");

                // 5a. #16 TV Overscan + Adaptive Zero-Reading Gamepad Badges + Focus Ring capture
                hud.PreviewSetBadgesForCapture(true, true, false, true);
                RenderWithHud(cam, hud, w, h, "Builds/verify_hud_tv_gamepad.png");
                hud.PreviewSetBadgesForCapture(false, false, false, false);

                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewFaceCharactersFront();
                if (camRig != null) camRig.SnapImmediate();
                else FrameOrbit(cam, Mathf.PI * 0.25f, 0.90f, 13.4f, 1.55f);
                hud.PreviewShowHudForCapture(cam);
                RenderWithHud(cam, hud, w, h, "Builds/verify_hud_island1_toydock.png");

                hud.PreviewShowCelebrationForCapture(cam, DioramaId.RoseFountain);
                RenderWithHud(cam, hud, w, h, "Builds/verify_hud_celebration.png");

                hud.PreviewShowSplashForCapture(cam);
                RenderWithHud(cam, hud, w, h, "Builds/verify_hud_splash_picker.png");

                // 5b. Live 3D Cutaway Castle Dollhouse captures (Salon, Tea Party, Bedroom) & #17 checks
                ctrl.SetDollhouseOpen(true, DollhouseRoom.Salon);
                if (GameObject.Find("SkyGradientBackdrop") != null)
                    throw new Exception("VerifySceneRender FAIL: #17 SkyGradientBackdrop remained active inside Dollhouse");
                if (camRig != null) camRig.SnapImmediate();
                hud.PreviewShowDollhouseHudForCapture(cam, DollhouseRoom.Salon);
                RenderWithHud(cam, hud, w, h, "Builds/verify_dollhouse_salon.png");

                ctrl.SwitchDollhouseRoom(DollhouseRoom.Tea);
                if (ctrl.Dollhouse != null)
                {
                    Vector3 blockedTea = ctrl.Dollhouse.ResolveWalkPos(new Vector3(0.05f, 0f, -0.35f));
                    if (Vector2.Distance(new Vector2(blockedTea.x, blockedTea.z), new Vector2(0.05f, -0.35f)) < 1.0f)
                        throw new Exception($"VerifySceneRender FAIL: #17 TeaTable collision failed ({blockedTea})");
                    ctrl.Dollhouse.PreviewTeaBurstForCapture();
                }
                if (camRig != null) camRig.SnapImmediate();
                hud.PreviewShowDollhouseHudForCapture(cam, DollhouseRoom.Tea);
                RenderWithHud(cam, hud, w, h, "Builds/verify_dollhouse_tea.png");

                ctrl.SwitchDollhouseRoom(DollhouseRoom.Bedroom);
                if (ctrl.Dollhouse != null)
                {
                    Vector3 blockedBed = ctrl.Dollhouse.ResolveWalkPos(new Vector3(-0.55f, 0f, -0.95f), false);
                    if (Mathf.Abs(blockedBed.x - (-0.55f)) < 1.2f && Mathf.Abs(blockedBed.z - (-0.95f)) < 0.9f)
                        throw new Exception($"VerifySceneRender FAIL: #17 Bed collision failed ({blockedBed})");
                }
                if (camRig != null) camRig.SnapImmediate();
                hud.PreviewShowDollhouseHudForCapture(cam, DollhouseRoom.Bedroom);
                RenderWithHud(cam, hud, w, h, "Builds/verify_dollhouse_bedroom.png");

                ctrl.SetDollhouseOpen(false);
                if (GameObject.Find("SkyGradientBackdrop") == null)
                    throw new Exception("VerifySceneRender FAIL: #17 SkyGradientBackdrop was not restored after closing Dollhouse");

                // 6. Verify Castle 3D, 6 Dollhouse furniture FBXs, and 16 kept sprites imported cleanly
                string[] requiredModels =
                {
                    "castle_3d",
                    "doll_throne_3d", "doll_mirror_3d", "doll_tea_table_3d",
                    "doll_tea_chair_3d", "doll_bed_3d", "doll_lamp_3d",
                };
                foreach (var mk in requiredModels)
                {
                    var go = Resources.Load<GameObject>($"Models/{mk}");
                    if (go == null)
                        throw new Exception($"VerifySceneRender FAIL: missing Model Models/{mk}");
                }

                string[] requiredSprites =
                {
                    "rose_collectible", "icon-512", "hero_card_ansunet", "hero_card_mathilda",
                    "ansunet_starter", "ansunet_rose_sundress", "ansunet_fairy_tutu",
                    "ansunet_unicorn_gown", "ansunet_starlight_gown", "ansunet_crown_gown",
                    "mathilda_starter", "mathilda_rose_sundress", "mathilda_fairy_tutu",
                    "mathilda_unicorn_gown", "mathilda_starlight_gown", "mathilda_crown_gown",
                };
                foreach (var sk in requiredSprites)
                {
                    var tex = Resources.Load<Texture2D>($"Sprites/{sk}");
                    if (tex == null)
                        throw new Exception($"VerifySceneRender FAIL: missing Sprite Sprites/{sk}");
                }

                // 7. Verify DE / AF / EN voice parity and Mathilda + Owley voice clips imported cleanly
                string[] requiredVoiceKeys =
                {
                    "welcome", "welcome_mathilda", "rose_2", "rose_2_mathilda",
                    "owley", "owley_2", "eat_cupcake_mathilda", "tuck_bed_mathilda",
                    "bridge_open", "stairs_up", "day_night", "animal_fawn",
                    "animal_fox", "animal_hedgehog", "animal_squirrel", "frog_ribbit",
                    "twirl_2", "rose_3", "rose_4", "owl", "pour_tea", "butterfly",
                };
                foreach (var lang in new[] { "de", "af", "en" })
                {
                    foreach (var vk in requiredVoiceKeys)
                    {
                        var ac = Resources.Load<AudioClip>($"Audio/{lang}/{vk}");
                        if (ac == null)
                            throw new Exception($"VerifySceneRender FAIL: missing AudioClip Audio/{lang}/{vk}");
                    }
                }

                // #20 checks: DressBanner blocks/dismisses cleanly, Crown Finale skips DressBanner and plays celebrate, rounded portrait Masks present
                if (hud.GetComponentsInChildren<UnityEngine.UI.Mask>(true).Length < 3)
                    throw new Exception("VerifySceneRender FAIL: #20 expected rounded Mask components on Splash and Celebration portraits");
                var audioComp = ctrl.Audio;
                if (audioComp == null)
                    throw new Exception("VerifySceneRender FAIL: #13 DioramaAudio missing");
                audioComp.EnsureSources();
                audioComp.SetMuted(false);

                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.ResetProgress();
                hud.HandleBackAction();
                ctrl.PreviewOpenChest("rf_chest_2");
                if (!hud.IsDressBannerOpen || !ctrl.ModalOpen)
                    throw new Exception($"VerifySceneRender FAIL: #20 non-finale dress chest should open DressBanner and lock ModalOpen (banner={hud.IsDressBannerOpen}, modal={ctrl.ModalOpen})");
                hud.HandleBackAction();
                if (hud.IsDressBannerOpen || ctrl.ModalOpen)
                    throw new Exception($"VerifySceneRender FAIL: #20 DressBanner did not dismiss cleanly (banner={hud.IsDressBannerOpen}, modal={ctrl.ModalOpen})");

                ctrl.PreviewOpenChest("rf_crown");
                if (hud.IsDressBannerOpen || !hud.IsCelebrationOpen || !ctrl.ModalOpen)
                    throw new Exception($"VerifySceneRender FAIL: #20 Crown Finale chest modal mismatch (banner={hud.IsDressBannerOpen}, celeb={hud.IsCelebrationOpen}, modal={ctrl.ModalOpen})");
                if (audioComp.LastVoiceKey != "celebrate")
                    throw new Exception($"VerifySceneRender FAIL: #20 Crown Finale expected celebrate voice, got '{audioComp.LastVoiceKey}'");
                hud.HandleBackAction();

                // #13 checks: ResetProgress updates visual outfit & DioramaAudio caches SFX clips
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.crown_gown);
                ctrl.ResetProgress();
                if (!ctrl.IsOutfitGroupActive(OutfitId.starter) || ctrl.IsOutfitGroupActive(OutfitId.crown_gown))
                    throw new Exception("VerifySceneRender FAIL: #13 ResetProgress did not visually restore starter outfit");

                audioComp.PlayChime("rose");
                int cacheAfterFirst = audioComp.CachedSfxCount;
                audioComp.PlayChime("rose");
                int cacheAfterSecond = audioComp.CachedSfxCount;
                if (cacheAfterFirst < 1 || cacheAfterSecond != cacheAfterFirst)
                    throw new Exception($"VerifySceneRender FAIL: #13 SFX clip caching failed ({cacheAfterFirst} -> {cacheAfterSecond})");

                // #16 checks: Android TV compatibility, 320x180 TV banner, DioramaInputController & direct controller actions
                if (!PlayerSettings.Android.androidTVCompatibility)
                    throw new Exception("VerifySceneRender FAIL: #16 androidTVCompatibility is false");
                var tvBannerTex = Resources.Load<Texture2D>("Sprites/tv_banner");
                if (tvBannerTex == null || tvBannerTex.width != 320 || tvBannerTex.height != 180)
                    throw new Exception($"VerifySceneRender FAIL: #16 expected 320x180 Sprites/tv_banner, got {tvBannerTex?.width}x{tvBannerTex?.height}");
                var inputCtrlComp = UnityEngine.Object.FindAnyObjectByType<DioramaInputController>();
                if (inputCtrlComp == null)
                    throw new Exception("VerifySceneRender FAIL: #16 DioramaInputController missing from Main.unity");
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                Vector3 beforeMove = ctrl.GetAnsunetWorldPosition();
                ctrl.MoveHeroDirect(new Vector2(1f, 0f), 0.15f);
                ctrl.TryInteractContext();
                ctrl.CycleAndActivateToy();
                Vector3 afterMove = ctrl.GetAnsunetWorldPosition();
                if (Vector3.Distance(beforeMove, afterMove) < 0.05f)
                    throw new Exception("VerifySceneRender FAIL: #16 MoveHeroDirect did not move hero");

                // #18 checks: blocked MoveHeroDirect does not trigger walk-in-place, Island 3 maxDist >= 26, particle material pooling
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewPlaceHero(2f, 8f, 1);
                ctrl.MoveHeroDirect(new Vector2(-1f, 0f), 0.15f);
                if (ctrl.IsHeroMoving)
                    throw new Exception("VerifySceneRender FAIL: #18 blocked MoveHeroDirect against void edge set IsHeroMoving=true");

                ctrl.PreviewSetDioramaAndOutfit(DioramaId.CastleTower, OutfitId.starter);
                var camRigComp = cam.GetComponent<DioramaCameraRig>();
                if (camRigComp == null || camRigComp.MaxDistance < 26.0f)
                    throw new Exception($"VerifySceneRender FAIL: #18 Island 3 world MaxDistance expected >= 26, got {camRigComp?.MaxDistance}");
                camRigComp.ApplyZoomDelta(0.5f);
                if (camRigComp.TargetDistance < 24.0f)
                    throw new Exception($"VerifySceneRender FAIL: #18 Island 3 camera snapped inward to {camRigComp.TargetDistance:F2}");

                ctrl.PreviewSpawnParticleShowcase();
                int pCount1 = ctrl.ActiveParticleCount;
                int pMats1 = ctrl.ParticleCachedMaterialCount;
                ctrl.PreviewSpawnParticleShowcase();
                int pMats2 = ctrl.ParticleCachedMaterialCount;
                if (pCount1 < 20 || pMats1 < 1 || pMats1 > 4 || pMats2 != pMats1)
                    throw new Exception($"VerifySceneRender FAIL: #18 particle material pooling broken (active={pCount1}, mats={pMats1}->{pMats2})");

                Debug.Log($"[SchlossSceneBuilder] VerifySceneRender PASS: worldChildren={ctrl.WorldChildCount}, toys=(3,3,4), heroes=(Ansunet,Mathilda), smoothPath={smoothTestPath.Count}, westBridge={westBridgePath.Count}, treeColH={treeColH:F2}, sfxCache={cacheAfterSecond}, particleMats={pMats2}, camMaxDist={camRigComp.MaxDistance:F1}, androidTV=true, tvBanner=320x180, dollhouseModels={requiredModels.Length}, sprites={requiredSprites.Length}, voices=3x{requiredVoiceKeys.Length}+, PNGs written to Builds/.");
            }
            finally
            {
                // Reopen a clean empty scene without saving Main.unity so runtime objects never pollute the scene asset.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        public static void VerifyCastleRender()
        {
            ConfigureModels();
            AssetDatabase.Refresh();

            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            if (ctrl == null) throw new Exception("VerifyCastleRender FAIL: DioramaGameController not found in Main.unity");
            var cam = Camera.main;
            if (cam == null) throw new Exception("VerifyCastleRender FAIL: Main Camera missing");
            var camRig = cam.GetComponent<DioramaCameraRig>();

            ctrl.EnsureInitialized();
            if (Resources.Load<GameObject>("Models/castle_3d") == null)
                throw new Exception("VerifyCastleRender FAIL: missing Models/castle_3d");

            if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");
            const int w = 1280;
            const int h = 720;

            try
            {
                ctrl.PreviewSetHero(HeroId.Ansunet);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.CastleTower, OutfitId.crown_gown);
                ctrl.PreviewClearAmbientBubbles();
                ctrl.PreviewFaceCharactersFront();

                // Verify CastleGate HitProxy collider is present
                var castleGo = GameObject.Find("FairytalePinkCastle3D");
                if (castleGo == null) throw new Exception("VerifyCastleRender FAIL: FairytalePinkCastle3D missing");
                bool hasGate = false;
                foreach (var hp in castleGo.GetComponentsInChildren<HitProxy>(true))
                {
                    if (hp.info.kind == HitKind.CastleGate && hp.GetComponent<Collider>() != null)
                        hasGate = true;
                }
                if (!hasGate) throw new Exception("VerifyCastleRender FAIL: CastleGate HitProxy collider missing");

                Vector3 cPos = ctrl.GetCastleWorldPosition();
                Vector3 lookHero = cPos + new Vector3(0f, 2.85f, 0f);

                // 1. Full Front 3/4 Hero Close-up (100% carpet-to-flag-tip with clean ~10% headroom!)
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                cam.transform.position = cPos + new Vector3(5.65f, 4.10f, 9.10f);
                cam.transform.LookAt(lookHero);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_closeup_front34.png");

                // 2. Straight-on Front Architectural Close-up (full height margin)
                cam.transform.position = cPos + new Vector3(0f, 3.15f, 10.6f);
                cam.transform.LookAt(lookHero);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_closeup_front.png");

                // 3. Rear/Side 3/4 Close-up (Secret Rose Garden alcove & 360-degree craft, full height)
                cam.transform.position = cPos + new Vector3(-5.85f, 3.95f, -8.95f);
                cam.transform.LookAt(lookHero);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_closeup_back34.png");

                // 3b. Tight low-angle Entrance + Balcony + Flowerbox + 3D Gold Door detail shot (clear of path lamp)
                cam.transform.position = cPos + new Vector3(1.55f, 1.52f, 3.85f);
                cam.transform.LookAt(cPos + new Vector3(0f, 1.18f, 0.35f));
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_closeup_door.png");

                // 3c. Front 3/4 Starlight Close-up (full height, zero blowout & warm glowing hearth windows!)
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Starlight);
                cam.transform.position = cPos + new Vector3(5.65f, 4.10f, 9.10f);
                cam.transform.LookAt(lookHero);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_closeup_starlight.png");

                // 4. Island III Full Framing — Morning
                if (camRig != null) camRig.SnapImmediate();
                else FrameOrbit(cam, Mathf.PI * 0.25f, 0.88f, 23.0f, 3.25f);
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_morning.png");

                // 5. Island III Full Framing — Sunset
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Sunset);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_sunset.png");

                // 6. Island III Full Framing — Starlight
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Starlight);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_castle_starlight.png");

                Debug.Log($"[SchlossSceneBuilder] VerifyCastleRender PASS: castlePos={cPos}, gateTrigger=OK, 8 PNGs written to Builds/.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        public static void VerifyCharactersAndFxRender()
        {
            ConfigureModels();
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            var cam = Camera.main;
            if (ctrl == null || cam == null) throw new Exception("VerifyCharactersAndFxRender FAIL: missing controller/camera");

            try
            {
                ctrl.EnsureInitialized();
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                const int w = 1280, h = 720;

                // 1. Ansunet starter front + Hobbi
                ctrl.PreviewSetHero(HeroId.Ansunet);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                Vector3 aPos = ctrl.GetAnsunetWorldPosition();
                Vector3 lookA = aPos + new Vector3(0.18f, 0.72f, 0f);
                cam.transform.position = lookA + new Vector3(0.05f, 0.14f, 2.55f);
                cam.transform.LookAt(lookA);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_ansunet_starter_front.png");

                // 2. Ansunet starter side 3/4 (clean unobstructed sightline past oak tree & lantern, full sneakers & headroom!)
                ctrl.PreviewPlaceHero(3.45f, 7.25f, 1, 0.90f, 0.0f);
                ctrl.PreviewFaceCharactersFront();
                Vector3 sidePos = ctrl.GetAnsunetWorldPosition();
                cam.transform.position = sidePos + new Vector3(-2.55f, 0.78f, -0.58f);
                cam.transform.LookAt(sidePos + new Vector3(0.28f, 0.65f, 0.0f));
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_ansunet_starter_side.png");
                // Restore hero placement for Crown shot
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);

                // 3. Ansunet Crown Gown + Hobbi
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.crown_gown);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                cam.transform.position = lookA + new Vector3(0.32f, 0.22f, 2.65f);
                cam.transform.LookAt(lookA);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_ansunet_crown.png");

                // 4. Mathilda starter front + Owley (check ShirtSleeveL/R & HairLongBack!)
                ctrl.PreviewSetHero(HeroId.Mathilda);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                Vector3 mPos = ctrl.GetAnsunetWorldPosition();
                Vector3 lookM = mPos + new Vector3(0.20f, 0.72f, 0f);
                cam.transform.position = lookM + new Vector3(0.05f, 0.14f, 2.55f);
                cam.transform.LookAt(lookM);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_mathilda_starter.png");

                // 4b. Mathilda starter side 3/4 (clean unobstructed sightline past oak tree & lantern, full shoes & headroom!)
                ctrl.PreviewPlaceHero(3.45f, 7.25f, 1, 0.90f, 0.0f);
                ctrl.PreviewFaceCharactersFront();
                Vector3 mSidePos = ctrl.GetAnsunetWorldPosition();
                cam.transform.position = mSidePos + new Vector3(-2.55f, 0.78f, -0.58f);
                cam.transform.LookAt(mSidePos + new Vector3(0.28f, 0.65f, 0.0f));
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_mathilda_starter_side.png");
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);

                // 5. Mathilda Crown Gown + Owley
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.crown_gown);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                cam.transform.position = lookM + new Vector3(0.32f, 0.22f, 2.65f);
                cam.transform.LookAt(lookM);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i10_mathilda_crown.png");

                // 6. Fairytale particle sprites showcase (Hearts, Sparkle Stars, Rose Petals, Water Drops)
                ctrl.PreviewSetHero(HeroId.Ansunet);
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.fairy_tutu);
                ctrl.PreviewPlaceHero(3.6f, 7.2f, 1);
                ctrl.PreviewFaceCharactersFront();
                Vector3 fxLook = ctrl.GetAnsunetWorldPosition() + Vector3.up * 1.38f;
                cam.transform.position = fxLook + new Vector3(0.26f, 0.14f, 5.15f);
                cam.transform.LookAt(fxLook);
                ctrl.PositionSkyBackdrop();
                ctrl.PreviewSpawnParticleShowcase();
                ctrl.PreviewAdvanceEffects(0.18f);
                RenderToPng(cam, w, h, "Builds/verify_i10_particles_showcase.png");

                Debug.Log("[SchlossSceneBuilder] VerifyCharactersAndFxRender PASS: 7 PNGs written to Builds/.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        public static void VerifyWaterAndWaterfallRender()
        {
            ConfigureModels();
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            var cam = Camera.main;
            var camRig = cam != null ? cam.GetComponent<DioramaCameraRig>() : null;
            if (ctrl == null || cam == null) throw new Exception("VerifyWaterAndWaterfallRender FAIL: missing controller/camera");

            try
            {
                ctrl.EnsureInitialized();
                const int w = 1280, h = 720;

                // 1 & 2. Island I animated water & double waterfall t0 vs t1 (advance AFTER camera lookAt so billboards face camera!)
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RoseFountain, OutfitId.starter);
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                Vector3 lookI1 = new Vector3(3.1f, 0.9f, 0.5f);
                cam.transform.position = new Vector3(8.1f, 4.1f, 4.9f);
                cam.transform.LookAt(lookI1);
                ctrl.PreviewAdvanceEffects(0.45f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island1_water_t0.png");

                ctrl.PreviewAdvanceEffects(0.75f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island1_water_t1.png");

                // 3. Island II Rainbow Elevator real 3-tier sky waterfall (full unicorn, rainbow, trees & 3D mist!)
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.RainbowElevator, OutfitId.unicorn_gown);
                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                Vector3 lookI2 = new Vector3(-3.8f, 1.85f, -0.3f);
                cam.transform.position = new Vector3(-15.2f, 5.1f, 7.2f);
                cam.transform.LookAt(lookI2);
                ctrl.PreviewAdvanceEffects(0.45f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island2_waterfall.png");

                // 4, 5, 6. Island III river & waterfall — Morning, Sunset, Starlight (full castle spires & mist inside frame!)
                ctrl.PreviewSetDioramaAndOutfit(DioramaId.CastleTower, OutfitId.crown_gown);
                Vector3 lookI3 = new Vector3(0.4f, 2.05f, 1.5f);
                cam.transform.position = new Vector3(10.8f, 6.8f, 15.8f);
                cam.transform.LookAt(lookI3);

                ctrl.PreviewSetTimeOfDay(TimeOfDay.Morning);
                ctrl.PreviewAdvanceEffects(0.45f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island3_river_morning.png");

                ctrl.PreviewSetTimeOfDay(TimeOfDay.Sunset);
                ctrl.PreviewAdvanceEffects(0.35f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island3_river_sunset.png");

                ctrl.PreviewSetTimeOfDay(TimeOfDay.Starlight);
                ctrl.PreviewAdvanceEffects(0.35f);
                ctrl.PositionSkyBackdrop();
                RenderToPng(cam, w, h, "Builds/verify_i11_island3_river_starlight.png");

                Debug.Log("[SchlossSceneBuilder] VerifyWaterAndWaterfallRender PASS: 6 PNGs written to Builds/.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        public static void BuildAndroidApk()
        {
            // Ensure Unity uses its own bundled OpenJDK, SDK (with CMake 3.22.1), and NDK
            string androidPlayerRoot = Path.Combine(
                EditorApplication.applicationContentsPath,
                "PlaybackEngines",
                "AndroidPlayer"
            );
            EditorPrefs.SetBool("JdkUseEmbedded", true);
            EditorPrefs.SetBool("SdkUseEmbedded", true);
            EditorPrefs.SetBool("NdkUseEmbedded", true);
            EditorPrefs.SetString("JdkPath", Path.Combine(androidPlayerRoot, "OpenJDK"));
            EditorPrefs.SetString("AndroidSdkRoot", Path.Combine(androidPlayerRoot, "SDK"));
            EditorPrefs.SetString("AndroidNdkRootR27c", Path.Combine(androidPlayerRoot, "NDK"));
            EditorPrefs.SetString("AndroidNdkRoot", Path.Combine(androidPlayerRoot, "NDK"));

            const string scenePath = "Assets/Scenes/Main.unity";
            if (!File.Exists(scenePath))
            {
                SetupProjectAndBuildScene();
            }

            if (!Directory.Exists("Builds"))
            {
                Directory.CreateDirectory("Builds");
            }

            const string outputPath = "Builds/DasSchlossAufDemBerg.apk";
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                long sizeBytes = File.Exists(outputPath) ? new FileInfo(outputPath).Length : (long)summary.totalSize;
                Debug.Log($"[SchlossSceneBuilder] Android APK succeeded: {Path.GetFullPath(outputPath)} ({sizeBytes} bytes)");
                return;
            }

            string errors = $"Android APK build failed with result={summary.result}, errors={summary.totalErrors}";
            foreach (var step in report.steps)
            {
                foreach (var msg in step.messages)
                {
                    if (msg.type == LogType.Error || msg.type == LogType.Exception)
                    {
                        errors += "\n - " + msg.content;
                    }
                }
            }
            Debug.LogError(errors);
            throw new Exception(errors);
        }

        public static void BuildWindowsStandalone()
        {
            const string scenePath = "Assets/Scenes/Main.unity";
            if (!File.Exists(scenePath))
                SetupProjectAndBuildScene();

            const string outDir = "Builds/Windows";
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            string exePath = Path.Combine(outDir, "DasSchlossAufDemBerg.exe");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[SchlossSceneBuilder] Windows Standalone succeeded: {Path.GetFullPath(exePath)}");
                return;
            }
            throw new Exception($"Windows Standalone build failed with result={report.summary.result}, errors={report.summary.totalErrors}");
        }
    }
}

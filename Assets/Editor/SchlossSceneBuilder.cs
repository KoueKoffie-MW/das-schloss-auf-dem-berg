using System;
using System.IO;
using UnityEditor;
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
            string[] dirs = { "Assets/Resources/Sprites", "Assets/Resources/Walk" };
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

        private static void EnsureTemplateMaterials(out Material litOpaque, out Material litEmissive, out Material unlitTransparent, out Material unlitCutout)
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

        public static void SetupProjectAndBuildScene()
        {
            ConfigureTextures();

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

            // Build Global Volume Profile (scene-lighting.md baseline!)
            // Sub-assets must be added with AssetDatabase.AddObjectToAsset so they persist cleanly.
            string profilePath = "Assets/Settings/FairytaleVolumeProfile.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null)
            {
                AssetDatabase.DeleteAsset(profilePath);
            }
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tone, profile);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.28f;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.18f;
            AssetDatabase.AddObjectToAsset(vig, profile);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.overrideState = true; ca.saturation.value = 8f;
            ca.contrast.overrideState = true; ca.contrast.value = 5f;
            AssetDatabase.AddObjectToAsset(ca, profile);

            EditorUtility.SetDirty(profile);

            // Persist serialized URP template materials so shader stripping keeps all variants on Android.
            EnsureTemplateMaterials(out var baseLitOpaque, out var baseLitEmissive, out var baseUnlitTransparent, out var baseUnlitCutout);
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
            var preloadMats = new[] { baseLitOpaque, baseLitEmissive, baseUnlitTransparent, baseUnlitCutout };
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
            var ctrl = rootGo.AddComponent<DioramaGameController>();
            var hud = rootGo.AddComponent<DioramaHudController>();
            ctrl.InjectReferences(audio, camRig, sun, cam);
            ctrl.InjectTemplateMaterials(baseLitOpaque, baseLitEmissive, baseUnlitTransparent, baseUnlitCutout);
            hud.InjectReferences(ctrl, cam);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(hud);
            EditorUtility.SetDirty(vol);
            EditorSceneManager.MarkSceneDirty(scene);

            string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SchlossSceneBuilder] SetupProjectAndBuildScene complete.");
        }

        public static void VerifySceneRender()
        {
            const string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var ctrl = UnityEngine.Object.FindAnyObjectByType<DioramaGameController>();
            if (ctrl == null) throw new Exception("VerifySceneRender FAIL: DioramaGameController not found in Main.unity");

            ctrl.EnsureInitialized();
            var snap = ctrl.GetSnapshot();
            if (ctrl.WorldChildCount <= 50)
                throw new Exception($"VerifySceneRender FAIL: WorldChildCount too low ({ctrl.WorldChildCount})");
            if (snap.chestsTotal != 3)
                throw new Exception($"VerifySceneRender FAIL: expected 3 chestsTotal, got {snap.chestsTotal}");

            var cam = Camera.main;
            if (cam == null) throw new Exception("VerifySceneRender FAIL: Main Camera missing");

            float az = Mathf.PI * 0.25f;
            float pol = 0.90f;
            float dist = 16.5f;
            float targetY = 1.55f;
            cam.transform.position = new Vector3(
                Mathf.Sin(pol) * Mathf.Sin(az) * dist,
                Mathf.Cos(pol) * dist + targetY,
                Mathf.Sin(pol) * Mathf.Cos(az) * dist
            );
            cam.transform.LookAt(new Vector3(0f, targetY, 0f));

            const int w = 1280;
            const int h = 720;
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

                if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");
                string outPath = "Builds/verify_diorama_preview.png";
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log($"[SchlossSceneBuilder] VerifySceneRender PASS: worldChildren={ctrl.WorldChildCount}, chestsTotal={snap.chestsTotal}, preview={Path.GetFullPath(outPath)}");
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.DestroyImmediate(rt);
                // Reopen a clean empty scene without saving Main.unity so runtime objects never pollute the scene asset.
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
    }
}

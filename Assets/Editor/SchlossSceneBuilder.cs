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
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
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
            string profilePath = "Assets/Settings/FairytaleVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.28f;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.18f;

            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.overrideState = true; ca.saturation.value = 8f;
            ca.contrast.overrideState = true; ca.contrast.value = 5f;

            EditorUtility.SetDirty(profile);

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

            // Global Volume
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.profile = profile;

            // EventSystem with InputSystemUIInputModule (never legacy StandaloneInputModule!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameRoot with clean 1-MonoBehaviour-per-file controllers
            var rootGo = new GameObject("GameRoot");
            var audio = rootGo.AddComponent<DioramaAudio>();
            var ctrl = rootGo.AddComponent<DioramaGameController>();
            var hud = rootGo.AddComponent<DioramaHudController>();
            ctrl.InjectReferences(audio, camRig, sun, cam);
            hud.InjectReferences(ctrl, cam);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(hud);
            EditorSceneManager.MarkSceneDirty(scene);

            string scenePath = "Assets/Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SchlossSceneBuilder] SetupProjectAndBuildScene complete.");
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

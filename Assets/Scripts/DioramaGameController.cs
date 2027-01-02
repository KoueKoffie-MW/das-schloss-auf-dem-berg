using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Schloss
{
    /// <summary>
    /// Core 3D Captain Toad Fairytale Diorama engine for Unity 6 URP.
    /// - Reuses cached materials/textures across island switches (zero GPU memory leaks).
    /// - Ansunet rides both Slide Blocks AND Pink Petal Elevators (zero stranding!).
    /// - Rainbow Drawbridges playfully bounce instead of folding out from under Ansunet.
    /// - Unreachable taps & Fairy Hint highlight the actual switch/block/elevator needed.
    /// - Anchored sine animations (zero framerate-dependent drift).
    /// </summary>
    public class DioramaGameController : MonoBehaviour
    {
        public const float StepH = 0.72f;
        private const string SaveKey = "das_schloss_unity_v1";

        public event Action<HudSnapshot> OnHudUpdated;
        public event Action<OutfitId> OnOutfitUnlocked;
        public event Action OnOpenDollhouse;
        public event Action<DioramaId> OnIslandCompleted;

        [SerializeField] private DioramaAudio _audio;
        [SerializeField] private DioramaCameraRig _camRig;
        [SerializeField] private Light _sunLight;
        [SerializeField] private Camera _mainCam;
        [SerializeField] private CastleDollhouse3D _dollhouse;
        [SerializeField] private Material _baseLitMat;
        [SerializeField] private Material _baseLitEmissiveMat;
        [SerializeField] private Material _baseUnlitTransparentMat;
        [SerializeField] private Material _baseUnlitCutoutMat;

        public int WorldChildCount => _worldRoot != null ? _worldRoot.childCount : 0;

        public DioramaAudio Audio => _audio;
        public DioramaCameraRig CamRig => _camRig;

        public bool Started { get; private set; }
        public bool DollhouseOpen { get; private set; }
        public CastleDollhouse3D Dollhouse => _dollhouse;
        public bool ModalOpen { get; set; }

        private DioramaId _currentId = DioramaId.RoseFountain;
        private DioramaData _data;
        private HeroId _selectedHero = HeroId.Ansunet;
        public HeroId SelectedHero => _selectedHero;
        private readonly HashSet<OutfitId> _unlockedOutfits = new HashSet<OutfitId> { OutfitId.starter };
        private OutfitId _equippedOutfit = OutfitId.starter;
        private readonly HashSet<string> _openedChests = new HashSet<string>();
        private readonly HashSet<string> _collectedRoses = new HashSet<string>();
        private readonly HashSet<string> _pluckedPatches = new HashSet<string>();
        private readonly HashSet<DioramaId> _completedDioramas = new HashSet<DioramaId>();
        private TimeOfDay _timeOfDay = TimeOfDay.Morning;
        private bool _freeRoam;

        // Cached shared GPU assets + tracked runtime material buckets (ZERO GPU memory leaks!)
        private readonly Dictionary<TileKind, Material> _tileMats = new Dictionary<TileKind, Material>();
        private readonly Dictionary<string, GameObject> _modelPrefabCache = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Texture2D> _modelTexCache = new Dictionary<string, Texture2D>();
        private readonly List<Material> _sharedMaterials = new List<Material>();
        private readonly List<Material> _worldMaterials = new List<Material>();
        private readonly List<Material> _heroMaterials = new List<Material>();
        private Material _cliffMat;
        private Material _cliffAccentMat;
        private Material _plinthMat;
        private Material _stepMat;
        private Material _goldMat;
        private Material _cloudMat;
        private Material _waterfallSheetMat;
        private Material _waterfallFoamMat;
        private Material _waterfallDropMat;
        private Material _waterShimmerMat;
        private Material _waterSkirtMat;
        private Texture2D _waterBaseTex;
        private Texture2D _waterShimmerTex;
        private Texture2D _waterfallCascadeTex;
        private Texture2D _waterfallFoamTex;
        private Texture2D _splashRingTex;
        private Texture2D _mistPuffTex;
        private Texture2D _waterSideTex;
        private float _fxSimTime;
        private Material _bubbleMat;
        private Texture2D _shadowTex;
        private Material _shadowMat;
        private Material _skyMat;

        private Transform _islandRoot;
        private Transform _worldRoot;
        private Transform _fxRoot;
        private Transform _cloudRoot;
        private Transform _starRoot;
        private Light _wandLight;

        private readonly DioramaWorldBuilder _worldBuilder = new DioramaWorldBuilder();
        private DioramaParticles _particles;

        private readonly Dictionary<string, SlideRt> _slides = new Dictionary<string, SlideRt>();
        private readonly Dictionary<string, ElevRt> _elevs = new Dictionary<string, ElevRt>();
        private readonly Dictionary<string, BridgeRt> _bridges = new Dictionary<string, BridgeRt>();
        private readonly Dictionary<string, GameObject> _plucks = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> _roses = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, ChestRt> _chests = new Dictionary<string, ChestRt>();
        private readonly Dictionary<string, CreatureRt> _creatures = new Dictionary<string, CreatureRt>();
        private readonly Dictionary<string, PropRt> _props = new Dictionary<string, PropRt>();
        private readonly List<Light> _lanternLights = new List<Light>();
        private readonly List<Transform> _castleFlags = new List<Transform>();
        private readonly List<Material> _castleWindowMats = new List<Material>();
        private readonly List<Material> _castleDoorMats = new List<Material>();
        private readonly List<Material> _castleFlagMats = new List<Material>();
        private readonly List<Material> _castleClockMats = new List<Material>();
        private readonly List<Light> _castleLanternLights = new List<Light>();
        private Light _castlePortalLight;
        private Light _castleSpireLight;
        private Light _moonRimLight;
        private Light _moonRimLeftLight;
        private GameObject _moonGo;
        private GameObject _moonHaloGo;
        private Texture2D _moonGlowTex;
        private Texture2D _moonFaceTex;
        private Texture2D _starSparkleTex;
        private GameObject _skyBackdrop;
        private Renderer _skyBackdropRend;
        private Material _skyMorningMat;
        private Material _skySunsetMat;
        private Material _skyStarlightMat;
        private Texture2D _skyMorningTex;
        private Texture2D _skySunsetTex;
        private Texture2D _skyStarlightTex;
        private Vector3 _castleWorldPos;
        private readonly List<DropRt> _drops = new List<DropRt>();
        private readonly List<SplashRt> _splashes = new List<SplashRt>();
        private readonly List<Material> _waterfallRunMats = new List<Material>();
        private readonly List<CloudRt> _clouds = new List<CloudRt>();
        private readonly List<Renderer> _starRends = new List<Renderer>();
        private readonly List<Material> _starMats = new List<Material>();
        private readonly List<Color> _starBaseColors = new List<Color>();
        private readonly List<Transform> _starQuads = new List<Transform>();
        private float _lastStarAlpha;

        private Transform _tapRing;
        private Renderer _tapRingRend;
        private float _tapRingTimer;

        private GameObject _fairyOrb;
        private Vector3 _fairyTarget;
        private bool _fairyActive;
        private float _fairyTimer;

        // Characters (Full 3D articulated toybox models wrapped in VisualPivot to preserve FBX import orientation!)
        private GameObject _playerGroup;
        private Transform _playerVisual;
        private Transform _pTorso, _pHead, _pArmL, _pArmR, _pLegL, _pLegR, _pPantL, _pPantR;
        private Vector3 _pTorsoBasePos;
        private Quaternion _pArmLBase, _pArmRBase, _pLegLBase, _pLegRBase;
        private readonly Dictionary<OutfitId, GameObject> _outfitGroups = new Dictionary<OutfitId, GameObject>();
        private float _px, _pz, _pElev = 1f, _pDirX, _pDirZ = 1f, _walkPhase, _twirlTimer, _directMoveTimer;
        private bool _pMoving;
        private Vector2Int _lastStandingCell = new Vector2Int(-1, -1);
        private int _activeToyCycleIdx = -1;
        private readonly List<Vector2> _path = new List<Vector2>();
        private string _ridingElevId;
        private string _ridingSlideId;
        private HitInfo? _pendingAction;

        private GameObject _hobbiGroup;
        private Transform _hobbiVisual;
        private Transform _hBody, _hEarL, _hEarR, _hTail, _hWingL, _hWingR;
        private Quaternion _hEarLBase, _hEarRBase, _hTailBase, _hWingLBase, _hWingRBase;
        private float _hx, _hz, _hElev = 1f, _hDirX, _hDirZ = 1f, _hopPhase, _hobbiHappyTimer;

        private int _bubbleStreak;
        private float _lastBubblePopTime;
        private int _marimbaIdx;
        private float _castleCooldown;
        private bool _initialized;

        public int ParticleCachedMaterialCount => _particles?.CachedMaterialCount ?? 0;
        public int ActiveParticleCount => _particles?.ActiveParticleCount ?? 0;
        public bool IsHeroMoving => _pMoving;

        public void InjectReferences(DioramaAudio audio, DioramaCameraRig camRig, Light sunLight, Camera mainCam)
        {
            _audio = audio;
            _camRig = camRig;
            _sunLight = sunLight;
            _mainCam = mainCam;
        }

        public void InjectDollhouse(CastleDollhouse3D dollhouse)
        {
            _dollhouse = dollhouse;
        }

        public void InjectTemplateMaterials(Material litOpaque, Material litEmissive, Material unlitTransparent, Material unlitCutout)
        {
            _baseLitMat = litOpaque;
            _baseLitEmissiveMat = litEmissive;
            _baseUnlitTransparentMat = unlitTransparent;
            _baseUnlitCutoutMat = unlitCutout;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void Awake()
        {
            if (Application.isPlaying)
                Application.targetFrameRate = 60;
            EnsureInitialized();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _initialized) SaveState();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _initialized) SaveState();
        }

        private void OnApplicationQuit()
        {
            if (_initialized) SaveState();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _particles = new DioramaParticles(SafeDestroy);

            if (_audio == null) _audio = GetComponent<DioramaAudio>();
            if (_dollhouse == null) _dollhouse = GetComponent<CastleDollhouse3D>();
            if (_mainCam == null) _mainCam = Camera.main;
            if (_camRig == null && _mainCam != null) _camRig = _mainCam.GetComponent<DioramaCameraRig>();
            if (_sunLight == null)
            {
                foreach (var l in FindObjectsByType<Light>())
                {
                    if (l.type == LightType.Directional) { _sunLight = l; break; }
                }
            }

            if (_camRig != null)
            {
                _camRig.OnTapScreen = HandleWorldTap;
                _camRig.IsInteractionBlocked = () => !Started || ModalOpen;
            }
            if (_dollhouse != null)
                _dollhouse.InjectReferences(this, _audio, _camRig, _mainCam);

            LoadState();
            _audio?.SetHero(_selectedHero);
            InitSharedAssets();
            InitRoots();
            BuildAmbientClouds();
            BuildStarfield();
            BuildCharacters();
            BuildDiorama(_currentId);
            ApplyTimeOfDay(false);
            _initialized = true;
        }

        private Material ResolveTemplateMaterial(Material serialized, string resourcesPath, Material fallbackMat)
        {
            if (serialized != null) return serialized;
            var loaded = Resources.Load<Material>(resourcesPath);
            if (loaded != null) return loaded;
            if (fallbackMat != null) return fallbackMat;
            var defaultRp = GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.defaultMaterial
                : null;
            if (defaultRp != null) return defaultRp;
            var spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null) return new Material(spriteShader);
            return null;
        }

        private void InitSharedAssets()
        {
            GraphicsSettings.useScriptableRenderPipelineBatching = false;
            var litTemplate = ResolveTemplateMaterial(_baseLitMat, "Materials/BaseLitOpaque", null);
            _baseLitMat = litTemplate;
            _baseLitEmissiveMat = ResolveTemplateMaterial(_baseLitEmissiveMat, "Materials/BaseLitEmissive", litTemplate);
            _baseUnlitTransparentMat = ResolveTemplateMaterial(_baseUnlitTransparentMat, "Materials/BaseUnlitTransparent", litTemplate);
            _baseUnlitCutoutMat = ResolveTemplateMaterial(_baseUnlitCutoutMat, "Materials/BaseUnlitCutout", _baseUnlitTransparentMat);

            _cliffMat       = CloneLit(_baseLitMat, Palette.CliffRose, 0.25f, null, 0f, _sharedMaterials);
            _cliffAccentMat = CloneLit(_baseLitMat, Palette.CliffAccent, 0.25f, null, 0f, _sharedMaterials);
            _plinthMat      = CloneLit(_baseLitMat, Palette.CliffPlinth, 0.2f, null, 0f, _sharedMaterials);
            _stepMat        = CloneLit(_baseLitMat, Palette.StepMarble, 0.35f, null, 0f, _sharedMaterials);
            _goldMat        = CloneLit(_baseLitEmissiveMat, Palette.GoldAccent, 0.6f, Palette.GoldEmissive, 0.35f, _sharedMaterials);
            _cloudMat       = CloneLit(_baseLitMat, Palette.CloudWhite, 0.1f, null, 0f, _sharedMaterials);

            _waterBaseTex        = Palette.MakeWaterBaseTexture(256);
            _waterShimmerTex     = Palette.MakeWaterShimmerTexture(256);
            _waterfallCascadeTex = Palette.MakeWaterfallCascadeTexture(256);
            _waterfallFoamTex    = Palette.MakeWaterfallFoamTexture(256);
            _splashRingTex       = Palette.MakeSplashRingTexture(128);
            _mistPuffTex         = Palette.MakeMistPuffTexture(128);
            _waterSideTex        = Palette.MakeWaterSideTexture(64);

            foreach (TileKind kind in Enum.GetValues(typeof(TileKind)))
            {
                if (kind == TileKind.Void) continue;
                var tex = kind == TileKind.Water ? _waterBaseTex : Palette.MakeSquareTileTexture(kind);
                Material mat;
                if (kind == TileKind.Water)
                {
                    mat = CloneTransparentUnlit(tex, Palette.PureWhite, 0.90f, _sharedMaterials);
                }
                else
                {
                    mat = CloneLit(_baseLitMat, Palette.PureWhite, 0.18f, null, 0f, _sharedMaterials);
                    if (mat != null)
                    {
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                        mat.mainTexture = tex;
                    }
                }
                _tileMats[kind] = mat;
            }

            _waterShimmerMat   = CloneTransparentUnlit(_waterShimmerTex, Palette.PureWhite, 0.58f, _sharedMaterials);
            _waterSkirtMat     = CloneTransparentUnlit(_waterSideTex, Palette.WaterDeep, 0.90f, _sharedMaterials);
            var wfShader = Resources.Load<Shader>("Shaders/SchlossWaterfall") ?? Shader.Find("Schloss/FairytaleWaterfall");
            if (wfShader != null)
            {
                _waterfallSheetMat = new Material(wfShader) { name = "FairytaleWaterfallShaderMat" };
                _sharedMaterials.Add(_waterfallSheetMat);
            }
            else
            {
                _waterfallSheetMat = CloneTransparentUnlit(_waterfallCascadeTex, Palette.PureWhite, 0.90f, _sharedMaterials);
            }
            _waterfallFoamMat  = CloneTransparentUnlit(_waterfallFoamTex, Palette.PureWhite, 0.85f, _sharedMaterials);
            _waterfallDropMat  = CloneTransparentUnlit(null, Palette.WaterFoam, 0.44f, _sharedMaterials);
            _bubbleMat         = CloneTransparentUnlit(Palette.MakeBubbleTexture(), Palette.PureWhite, 0.68f, _sharedMaterials);
            _shadowTex         = Palette.MakeShadowTexture();
            _shadowMat         = CloneTransparentUnlit(_shadowTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyMat            = RenderSettings.skybox;

            // Rich 3-stop gradient sky backdrops for vivid figure-ground separation in Morning, Sunset & Starlight!
            _skyMorningTex   = DioramaWorldBuilder.MakeSkyGradientTex(Palette.Hex("#5BB4F0"), Palette.Hex("#9AD4FA"), Palette.Hex("#E3F4FF"));
            _skySunsetTex    = DioramaWorldBuilder.MakeSkyGradientTex(Palette.Hex("#5B4288"), Palette.Hex("#C27494"), Palette.Hex("#FFBC6C"));
            _skyStarlightTex = DioramaWorldBuilder.MakeSkyGradientTex(Palette.Hex("#1A1E4E"), Palette.Hex("#30387E"), Palette.Hex("#5B589E"));
            _skyMorningMat   = CloneTransparentUnlit(_skyMorningTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skySunsetMat    = CloneTransparentUnlit(_skySunsetTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyStarlightMat = CloneTransparentUnlit(_skyStarlightTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyBackdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _skyBackdrop.name = "SkyGradientBackdrop";
            SafeDestroy(_skyBackdrop.GetComponent<Collider>());
            _skyBackdrop.transform.localScale = new Vector3(180f, 115f, 1f);
            _skyBackdropRend = _skyBackdrop.GetComponent<Renderer>();
            _skyBackdropRend.sharedMaterial = _skyMorningMat;
        }

        private static void ClearMaterialBucket(List<Material> bucket)
        {
            if (bucket == null) return;
            for (int i = 0; i < bucket.Count; i++)
                SafeDestroy(bucket[i]);
            bucket.Clear();
        }

        public Material CreateNormalizedLit(Color color, float smoothness, Texture tex, Color? emissive, float emissiveMul, List<Material> bucket)
        {
            var m = CloneLit(emissive.HasValue ? _baseLitEmissiveMat : _baseLitMat, color, smoothness, emissive, emissiveMul, bucket);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
            }
            return m;
        }

        public Material CreateUnlitTransparent(Texture2D tex, Color color, float alpha, List<Material> bucket)
        {
            return CloneTransparentUnlit(tex, color, alpha, bucket);
        }

        private Material CloneLit(Material template, Color color, float smoothness, Color? emissive = null, float emissiveMul = 0f, List<Material> bucket = null)
        {
            Material source = emissive.HasValue
                ? (_baseLitEmissiveMat != null ? _baseLitEmissiveMat : template)
                : (_baseLitMat != null ? _baseLitMat : template);
            if (source == null) source = ResolveTemplateMaterial(null, "Materials/BaseLitOpaque", null);
            var m = source != null && source.shader != null ? new Material(source.shader) : new Material(source);
            m.name = "FairytaleLit_" + ColorUtility.ToHtmlStringRGB(color);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            m.mainTexture = null;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emissive.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissive.Value * emissiveMul);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            if (bucket != null) bucket.Add(m);
            else if (_worldMaterials != null && _initialized) _worldMaterials.Add(m);
            return m;
        }

        private Material CloneTransparentUnlit(Texture2D tex, Color color, float alpha, List<Material> bucket = null)
        {
            Material source = _baseUnlitTransparentMat != null ? _baseUnlitTransparentMat : ResolveTemplateMaterial(null, "Materials/BaseUnlitTransparent", _baseLitMat);
            var m = new Material(source);
            m.name = tex != null ? "FairytaleTransTex_" + tex.name : "FairytaleTrans_" + ColorUtility.ToHtmlStringRGB(color);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // Double-sided
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            Color c = color;
            c.a = alpha;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (bucket != null) bucket.Add(m);
            return m;
        }

        private Material MakeCutoutSpriteMaterial(Texture2D tex, bool isStrip)
        {
            Material source = _baseUnlitCutoutMat != null ? _baseUnlitCutoutMat : ResolveTemplateMaterial(null, "Materials/BaseUnlitCutout", _baseUnlitTransparentMat);
            var m = new Material(source);
            m.name = tex != null ? "FairytaleCutout_" + tex.name : "FairytaleCutout";
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f); // Opaque cutout -> rock-solid depth sorting in 3D!
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.35f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Palette.PureWhite);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Palette.PureWhite);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", isStrip ? new Vector2(1f / 8f, 1f) : Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            m.mainTexture = tex;
            m.mainTextureScale = isStrip ? new Vector2(1f / 8f, 1f) : Vector2.one;
            m.mainTextureOffset = Vector2.zero;
            return m;
        }

        private void InitRoots()
        {
            _islandRoot = new GameObject("IslandRoot").transform;
            _islandRoot.SetParent(transform, false);
            if (_skyBackdrop != null)
            {
                _skyBackdrop.transform.SetParent(_islandRoot, false);
                PositionSkyBackdrop();
            }

            _worldRoot = new GameObject("WorldContent").transform;
            _worldRoot.SetParent(_islandRoot, false);

            _fxRoot = new GameObject("FxRoot").transform;
            _fxRoot.SetParent(_islandRoot, false);

            _cloudRoot = new GameObject("CloudRoot").transform;
            _cloudRoot.SetParent(transform, false);

            _starRoot = new GameObject("StarRoot").transform;
            _starRoot.SetParent(transform, false);

            var wandGo = new GameObject("FairyWandLight");
            wandGo.transform.SetParent(_islandRoot, false);
            _wandLight = wandGo.AddComponent<Light>();
            _wandLight.type = LightType.Point;
            _wandLight.color = Palette.WandLight;
            _wandLight.range = 8.5f;
            _wandLight.intensity = 0f;

            // Tap ring
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TapRing";
            SafeDestroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(_fxRoot, false);
            ring.transform.localScale = new Vector3(0.65f, 0.02f, 0.65f);
            _tapRingRend = ring.GetComponent<Renderer>();
            _tapRingRend.sharedMaterial = CloneTransparentUnlit(null, Palette.GoldAccent, 0f, _sharedMaterials);
            _tapRing = ring.transform;

            // Fairy hint orb
            _fairyOrb = new GameObject("FairyHintOrb");
            _fairyOrb.transform.SetParent(_fxRoot, false);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SafeDestroy(core.GetComponent<Collider>());
            core.transform.SetParent(_fairyOrb.transform, false);
            core.transform.localScale = Vector3.one * 0.34f;
            core.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, Palette.WindowWarm, 1f, _sharedMaterials);
            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SafeDestroy(halo.GetComponent<Collider>());
            halo.transform.SetParent(_fairyOrb.transform, false);
            halo.transform.localScale = Vector3.one * 0.62f;
            halo.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, Palette.FlowerPink, 0.42f, _sharedMaterials);
            _fairyOrb.SetActive(false);
        }

        private void BuildAmbientClouds()
        {
            _worldBuilder.BuildAmbientClouds(_cloudRoot, _cloudMat, _clouds);
        }

        private void BuildStarfield()
        {
            _worldBuilder.BuildStarfield(
                _starRoot,
                _sharedMaterials,
                CloneTransparentUnlit,
                SafeDestroy,
                _starRends,
                _starMats,
                _starBaseColors,
                _starQuads,
                out _moonRimLight,
                out _moonRimLeftLight,
                out _moonGo,
                out _moonHaloGo,
                out _moonGlowTex,
                out _moonFaceTex,
                out _starSparkleTex);
        }

        private GameObject LoadModelPrefab(string name)
        {
            if (_modelPrefabCache.TryGetValue(name, out var cached)) return cached;
            var loaded = Resources.Load<GameObject>("Models/" + name);
            _modelPrefabCache[name] = loaded;
            return loaded;
        }

        private Texture2D LoadModelTex(string name)
        {
            if (_modelTexCache.TryGetValue(name, out var cached)) return cached;
            var loaded = Resources.Load<Texture2D>("Models/Textures/" + name);
            _modelTexCache[name] = loaded;
            return loaded;
        }

        public void NormalizeModelMaterialsInto(GameObject root, List<Material> bucket)
        {
            if (root == null) return;
            foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
            {
                var srcMats = rend.sharedMaterials;
                var newMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    var sm = srcMats[i];
                    if (sm == null) continue;
                    string mName = sm.name.Replace(" (Instance)", "");
                    bool hasEmissive = false;
                    Color emCol = Color.black;
                    if (sm.HasProperty("_EmissionColor"))
                    {
                        emCol = sm.GetColor("_EmissionColor");
                        if (emCol.r + emCol.g + emCol.b > 0.08f) hasEmissive = true;
                    }

                    Color baseCol = Palette.PureWhite;
                    if (sm.HasProperty("_BaseColor")) baseCol = sm.GetColor("_BaseColor");
                    else if (sm.HasProperty("_Color")) baseCol = sm.GetColor("_Color");

                    Texture tex = null;
                    if (mName.StartsWith("MatTex_"))
                    {
                        string texKey = mName.Substring("MatTex_".Length);
                        tex = LoadModelTex(texKey);
                        baseCol = Palette.PureWhite;
                    }
                    if (tex == null)
                    {
                        if (sm.HasProperty("_BaseMap")) tex = sm.GetTexture("_BaseMap");
                        if (tex == null) tex = sm.mainTexture;
                    }

                    float smooth = 0.36f;
                    float metallic = 0f;
                    if (mName.Contains("CastleGold")) { smooth = 0.78f; metallic = 0.84f; }
                    else if (mName.Contains("castle_glass_tex")) { smooth = 0.62f; metallic = 0.04f; }
                    else if (mName.Contains("CastleWindowGlass")) { smooth = 0.62f; metallic = 0.04f; }
                    else if (mName.Contains("CastleFlagPink") || mName.Contains("castle_flag_tex")) { smooth = 0.32f; }
                    else if (mName.Contains("castle_trim_tex")) { smooth = 0.44f; }
                    else if (mName.Contains("castle_door_tex")) { smooth = 0.46f; metallic = 0.22f; }
                    else if (mName.Contains("castle_roof_tex")) { smooth = 0.30f; }
                    else if (mName.Contains("castle_stone_tex")) { smooth = 0.36f; }

                    var mat = CloneLit(hasEmissive ? _baseLitEmissiveMat : _baseLitMat, baseCol, smooth, hasEmissive ? emCol : (Color?)null, hasEmissive ? 1.0f : 0f, bucket);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                    // Bind real tangent-space normal maps on satin-ceramic stonework, trim plaster & roof shingles!
                    if (mName.Contains("castle_stone_tex"))
                    {
                        var nrm = LoadModelTex("castle_stone_nrm");
                        if (nrm != null && mat.HasProperty("_BumpMap"))
                        {
                            mat.EnableKeyword("_NORMALMAP");
                            mat.SetTexture("_BumpMap", nrm);
                            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.65f);
                        }
                    }
                    else if (mName.Contains("castle_roof_tex"))
                    {
                        var nrm = LoadModelTex("castle_roof_nrm");
                        if (nrm != null && mat.HasProperty("_BumpMap"))
                        {
                            mat.EnableKeyword("_NORMALMAP");
                            mat.SetTexture("_BumpMap", nrm);
                            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                        }
                    }
                    else if (mName.Contains("castle_trim_tex"))
                    {
                        var nrm = LoadModelTex("castle_trim_nrm");
                        if (nrm != null && mat.HasProperty("_BumpMap"))
                        {
                            mat.EnableKeyword("_NORMALMAP");
                            mat.SetTexture("_BumpMap", nrm);
                            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.18f);
                        }
                    }
                    mat.name = "Norm3D_" + mName;
                    if (tex != null)
                    {
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                        mat.mainTexture = tex;
                    }
                    newMats[i] = mat;
                }
                rend.sharedMaterials = newMats;
            }
        }

        private void NormalizeModelMaterials(GameObject root)
        {
            NormalizeModelMaterialsInto(root, _worldMaterials);
        }

        private static Transform FindChildDeep(Transform parent, string targetName)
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

        private void ApplyAnsunetOutfit(OutfitId outfit)
        {
            foreach (var kv in _outfitGroups)
                if (kv.Value != null) kv.Value.SetActive(kv.Key == outfit);
            bool isStarter = outfit == OutfitId.starter;
            if (_pPantL != null) _pPantL.gameObject.SetActive(isStarter);
            if (_pPantR != null) _pPantR.gameObject.SetActive(isStarter);
        }

        public Vector3 GetAnsunetWorldPosition() => _playerGroup != null ? _playerGroup.transform.position : Vector3.zero;
        public Vector3 GetHobbiWorldPosition() => _hobbiGroup != null ? _hobbiGroup.transform.position : Vector3.zero;
        public Vector3 GetCastleWorldPosition() => _castleWorldPos;

        public void PreviewSetTimeOfDay(TimeOfDay tod)
        {
            _timeOfDay = tod;
            ApplyTimeOfDay(false);
        }

        public void PreviewSetDioramaAndOutfit(DioramaId id, OutfitId outfit)
        {
            _currentId = id;
            _equippedOutfit = outfit;
            BuildDiorama(id);
            ApplyAnsunetOutfit(outfit);
            ApplyTimeOfDay(false);
            UpdateCharacters(0f);
        }

        public void PreviewFaceCharactersFront()
        {
            _pDirX = 0.25f; _pDirZ = 0.96f;
            _hDirX = 0.15f; _hDirZ = 0.98f;
            if (_playerVisual != null) _playerVisual.localRotation = Quaternion.LookRotation(new Vector3(_pDirX, 0f, _pDirZ).normalized, Vector3.up);
            if (_hobbiVisual != null) _hobbiVisual.localRotation = Quaternion.LookRotation(new Vector3(_hDirX, 0f, _hDirZ).normalized, Vector3.up);
        }

        public void PreviewSetHero(HeroId hero)
        {
            _selectedHero = hero;
            RebuildHeroVisuals();
            UpdateCharacters(0f);
        }

        private void BuildCharacters()
        {
            _playerGroup = new GameObject("Ansunet");
            _playerGroup.transform.SetParent(_islandRoot, false);
            // No collider on hero so world taps pass cleanly through to the tile/block/elevator beneath her.
            // Twirling is controlled via the dedicated bottom-right pink Spin HUD button.
            AddContactShadow(_playerGroup.transform, 0.96f);

            _hobbiGroup = new GameObject("Hobbi");
            _hobbiGroup.transform.SetParent(_islandRoot, false);
            var hCol = _hobbiGroup.AddComponent<SphereCollider>();
            hCol.center = new Vector3(0f, 0.28f, 0f);
            hCol.radius = 0.28f;
            _hobbiGroup.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Hobbi };
            AddContactShadow(_hobbiGroup.transform, 0.62f);

            RebuildHeroVisuals();
        }

        private void RebuildHeroVisuals()
        {
            if (_playerGroup == null || _hobbiGroup == null) return;

            ClearMaterialBucket(_heroMaterials);
            if (_playerVisual != null) { SafeDestroy(_playerVisual.gameObject); _playerVisual = null; }
            if (_hobbiVisual != null) { SafeDestroy(_hobbiVisual.gameObject); _hobbiVisual = null; }

            bool isMathilda = _selectedHero == HeroId.Mathilda;
            string heroModel = isMathilda ? "mathilda_3d" : "ansunet_3d";
            string compModel = isMathilda ? "owley_3d" : "hobbi_3d";

            _pTorso = _pHead = _pArmL = _pArmR = _pLegL = _pLegR = _pPantL = _pPantR = null;
            _outfitGroups.Clear();
            var heroPrefab = LoadModelPrefab(heroModel);
            if (heroPrefab != null)
            {
                var pivot = new GameObject(isMathilda ? "MathildaPivot" : "AnsunetPivot");
                pivot.transform.SetParent(_playerGroup.transform, false);
                var inst = Instantiate(heroPrefab, pivot.transform, false);
                inst.name = isMathilda ? "Mathilda3DVisual" : "Ansunet3DVisual";
                inst.transform.localScale = inst.transform.localScale * 0.95f;
                NormalizeModelMaterialsInto(inst, _heroMaterials);
                _playerVisual = pivot.transform;
                _pTorso = FindChildDeep(inst.transform, "Torso");
                _pHead  = FindChildDeep(inst.transform, "Head");
                _pArmL  = FindChildDeep(inst.transform, "ArmL");
                _pArmR  = FindChildDeep(inst.transform, "ArmR");
                _pLegL  = FindChildDeep(inst.transform, "LegL");
                _pLegR  = FindChildDeep(inst.transform, "LegR");
                _pPantL = FindChildDeep(inst.transform, "PantL");
                _pPantR = FindChildDeep(inst.transform, "PantR");
                if (_pTorso != null) _pTorsoBasePos = _pTorso.localPosition;
                if (_pArmL != null) _pArmLBase = _pArmL.localRotation;
                if (_pArmR != null) _pArmRBase = _pArmR.localRotation;
                if (_pLegL != null) _pLegLBase = _pLegL.localRotation;
                if (_pLegR != null) _pLegRBase = _pLegR.localRotation;
                foreach (OutfitId oid in DioramaLevels.AllOutfits)
                {
                    var grp = FindChildDeep(inst.transform, "Outfit_" + oid);
                    if (grp != null) _outfitGroups[oid] = grp.gameObject;
                }
                ApplyAnsunetOutfit(_equippedOutfit);
            }

            _hBody = _hEarL = _hEarR = _hTail = _hWingL = _hWingR = null;
            var compPrefab = LoadModelPrefab(compModel);
            if (compPrefab != null)
            {
                var pivot = new GameObject(isMathilda ? "OwleyPivot" : "HobbiPivot");
                pivot.transform.SetParent(_hobbiGroup.transform, false);
                var inst = Instantiate(compPrefab, pivot.transform, false);
                inst.name = isMathilda ? "Owley3DVisual" : "Hobbi3DVisual";
                inst.transform.localScale = inst.transform.localScale * (isMathilda ? 0.86f : 0.88f);
                NormalizeModelMaterialsInto(inst, _heroMaterials);
                _hobbiVisual = pivot.transform;
                _hBody  = FindChildDeep(inst.transform, "Body");
                _hEarL  = FindChildDeep(inst.transform, "EarL");
                _hEarR  = FindChildDeep(inst.transform, "EarR");
                _hTail  = FindChildDeep(inst.transform, "Tail");
                _hWingL = FindChildDeep(inst.transform, "WingL");
                _hWingR = FindChildDeep(inst.transform, "WingR");
                if (_hEarL != null)  _hEarLBase  = _hEarL.localRotation;
                if (_hEarR != null)  _hEarRBase  = _hEarR.localRotation;
                if (_hTail != null)  _hTailBase  = _hTail.localRotation;
                if (_hWingL != null) _hWingLBase = _hWingL.localRotation;
                if (_hWingR != null) _hWingRBase = _hWingR.localRotation;
            }
        }

        public void SelectHero(HeroId hero, bool playFeedback = true)
        {
            if (_selectedHero == hero && _playerVisual != null)
            {
                EmitHud();
                return;
            }
            _selectedHero = hero;
            _audio?.SetHero(hero);
            RebuildHeroVisuals();
            UpdateCharacters(0f);
            if (playFeedback && Started)
            {
                _hobbiHappyTimer = 1.3f;
                var wp = GridToWorld(_px, _pz, _pElev);
                SpawnBurst(wp + Vector3.up * 0.9f, 16, hero == HeroId.Mathilda ? Palette.ParticleOwley : Palette.ParticleHearts);
                if (hero == HeroId.Mathilda)
                {
                    _audio?.PlayOwlHoot();
                    _audio?.PlayVoice("owley", true);
                }
                else
                {
                    _audio?.PlayChime("hop");
                    _audio?.PlayVoice("hobbi", true);
                }
            }
            SaveState();
            EmitHud();
        }

        private void AddContactShadow(Transform parent, float size)
        {
            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SafeDestroy(sh.GetComponent<Collider>());
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(size, size, 1f);
            sh.GetComponent<Renderer>().sharedMaterial = _shadowMat;
        }

        public void StartGame()
        {
            EnsureInitialized();
            Started = true;
            _audio.SetMusicForDiorama(_currentId);
            _audio.PlayChime("bridge");
            _audio.PlayVoice("welcome", true);
            EmitHud();
        }

        public void SetDollhouseOpen(bool open, DollhouseRoom initialRoom = DollhouseRoom.Salon)
        {
            DollhouseOpen = open;
            if (_dollhouse == null) _dollhouse = GetComponent<CastleDollhouse3D>();
            if (open)
            {
                if (_islandRoot != null) _islandRoot.gameObject.SetActive(false);
                if (_cloudRoot != null) _cloudRoot.gameObject.SetActive(false);
                if (_starRoot != null) _starRoot.gameObject.SetActive(false);
                if (_sunLight != null) _sunLight.shadows = LightShadows.None;
                if (_dollhouse != null)
                {
                    _dollhouse.InjectReferences(this, _audio, _camRig, _mainCam);
                    _dollhouse.Open(_selectedHero, _equippedOutfit, initialRoom);
                    if (_camRig != null) _camRig.OnTapScreen = _dollhouse.HandleTap;
                }
            }
            else
            {
                if (_dollhouse != null) _dollhouse.Close();
                if (_islandRoot != null) _islandRoot.gameObject.SetActive(true);
                if (_cloudRoot != null) _cloudRoot.gameObject.SetActive(true);
                if (_starRoot != null) _starRoot.gameObject.SetActive(true);
                if (_camRig != null)
                {
                    _camRig.OnTapScreen = HandleWorldTap;
                    _camRig.SetDollhouseMode(false, Vector3.zero);
                    _camRig.SetFramingForDiorama(_currentId);
                }
                ApplyTimeOfDay(false);
                _audio?.SetMusicForDiorama(_currentId);
            }
        }

        public void SwitchDollhouseRoom(DollhouseRoom room)
        {
            _dollhouse?.SwitchRoom(room);
        }

        public void SwitchDiorama(DioramaId id)
        {
            if (id == _currentId) return;
            _currentId = id;
            BuildDiorama(id);
            _audio.PlayChime("bridge");
            _audio.SetMusicForDiorama(id);
            _audio.PlayVoice(id == DioramaId.CastleTower ? "castle_arrive" : "welcome", true);
            SaveState();
            EmitHud();
        }

        public void SwitchToNextDiorama()
        {
            var order = DioramaLevels.Order;
            int idx = Array.IndexOf(order, _currentId);
            SwitchDiorama(order[(idx + 1) % order.Length]);
        }

        public void SwitchToNextHero()
        {
            SelectHero(_selectedHero == HeroId.Ansunet ? HeroId.Mathilda : HeroId.Ansunet, true);
        }

        public void RotateCamera(int deltaSteps)
        {
            _camRig.RotateBySteps(deltaSteps);
            _audio.PlayChime("tap");
        }

        public void CycleTimeOfDay()
        {
            _timeOfDay = (TimeOfDay)(((int)_timeOfDay + 1) % 3);
            ApplyTimeOfDay(true);
            _audio.PlayChime("tap");
            _audio.PlayVoice("day_night", true);
            SaveState();
            EmitHud();
        }

        public void ToggleMute()
        {
            _audio.SetMuted(!_audio.Muted);
            SaveState();
            EmitHud();
        }

        public void SetLanguage(VoiceLang lang)
        {
            _audio.SetLanguage(lang);
            _audio.PlayVoice("welcome", true);
            SaveState();
            EmitHud();
        }

        public void SetFreeRoam(bool enabled)
        {
            _freeRoam = enabled;
            if (enabled)
            {
                foreach (var o in DioramaLevels.AllOutfits)
                    _unlockedOutfits.Add(o);
            }
            SaveState();
            EmitHud();
        }

        public void EquipOutfit(OutfitId id)
        {
            if (!_unlockedOutfits.Contains(id) && !_freeRoam) return;
            _equippedOutfit = id;
            ApplyAnsunetOutfit(id);
            if (DollhouseOpen && _dollhouse != null) _dollhouse.RefreshHero(_selectedHero, _equippedOutfit);
            TriggerTwirl(true);
            _audio.PlayChime("dress");
            _audio.PlayRandomVoice(new[] { "dress_twirl", "twirl_2" }, true);
            SaveState();
            EmitHud();
        }

        public void TriggerTwirl(bool silent = false)
        {
            _twirlTimer = 0.9f;
            _hobbiHappyTimer = 1.2f;
            var wp = GridToWorld(_px, _pz, _pElev);
            SpawnBurst(wp + Vector3.up * 0.9f, 16, new[] { Palette.OutfitAccent(_equippedOutfit), Palette.GoldAccent, Palette.PureWhite });
            SpawnBurst(wp + Vector3.up * 0.6f, 10, Palette.ParticlePetals);
            if (!silent)
            {
                _audio.PlayChime("dress");
                _audio.PlayRandomVoice(new[] { "dress_twirl", "twirl_2" });
            }
        }

        public void ActivateToy(ToyKind kind, string id)
        {
            if (_data == null || string.IsNullOrEmpty(id)) return;
            Vector3? focusWp = null;
            switch (kind)
            {
                case ToyKind.SlideBlock:
                    ToggleSlideBlock(id);
                    if (_slides.TryGetValue(id, out var sRt))
                    {
                        int bx = sRt.def.extended ? sRt.def.bx : sRt.def.ax;
                        int bz = sRt.def.extended ? sRt.def.bz : sRt.def.az;
                        focusWp = GridToWorld(bx, bz, sRt.def.elev);
                    }
                    break;
                case ToyKind.Elevator:
                    ToggleElevator(id);
                    if (_elevs.TryGetValue(id, out var eRt))
                        focusWp = GridToWorld(eRt.def.x, eRt.def.z, eRt.def.currentUp ? eRt.def.highElev : eRt.def.lowElev);
                    break;
                case ToyKind.Bridge:
                    ToggleBridge(id);
                    if (_bridges.TryGetValue(id, out var bRt) && bRt.def.tiles.Count > 0)
                    {
                        var t0 = bRt.def.tiles[0];
                        focusWp = GridToWorld(t0.x, t0.y, t0.z);
                    }
                    break;
            }
            if (focusWp.HasValue && _camRig != null && Started)
                _camRig.FocusBrieflyOn(focusWp.Value, 1.3f);
        }

        public void SummonFairyHint()
        {
            // Smart Captain Toad hint: point to the actual SWITCH/BLOCK/ELEVATOR blocking the next chest!
            ChestData targetChest = null;
            foreach (var c in _data.chests)
            {
                if (!c.opened && !c.isCrownFinale) { targetChest = c; break; }
            }
            if (targetChest == null)
            {
                foreach (var c in _data.chests) { if (!c.opened) { targetChest = c; break; } }
            }

            if (targetChest == null)
            {
                _audio.PlayChime("dress");
                return;
            }

            var path = FindPath(_px, _pz, targetChest.x, targetChest.z);
            Vector3 targetWp = GridToWorld(targetChest.x, targetChest.z, targetChest.elev) + Vector3.up * 1.2f;

            if (path.Count == 0 && Vector2.Distance(new Vector2(_px, _pz), new Vector2(targetChest.x, targetChest.z)) > 1.25f)
            {
                Vector3? helper = HighlightRelevantMechanism(targetChest);
                if (helper.HasValue) targetWp = helper.Value;
            }

            _fairyTarget = targetWp;
            _fairyOrb.transform.position = GridToWorld(_px, _pz, _pElev) + Vector3.up * 1.4f;
            _fairyOrb.SetActive(true);
            _fairyActive = true;
            _fairyTimer = 4.2f;
            _camRig.NudgeTowardWorldPoint(targetWp);
            _audio.PlayChime("bridge");
            _audio.PlayVoice("fairy_hint", true);
        }

        public void RequestEnterCastle()
        {
            if (_castleCooldown > 0f) return;
            _castleCooldown = 1.4f;
            _audio.PlayChime("bridge");
            OnOpenDollhouse?.Invoke();
        }

        public void MoveHeroDirect(Vector2 worldDir, float dt)
        {
            if (_data == null || DollhouseOpen || _ridingElevId != null || _ridingSlideId != null) return;
            if (worldDir.sqrMagnitude < 0.001f) return;

            _path.Clear();
            _pendingAction = null;

            Vector2 dir = worldDir.normalized;
            const float spd = 3.55f;
            float nextPx = Mathf.Clamp(_px + dir.x * spd * dt, 0f, _data.size - 1);
            float nextPz = Mathf.Clamp(_pz + dir.y * spd * dt, 0f, _data.size - 1);

            int curX = Mathf.RoundToInt(_px);
            int curZ = Mathf.RoundToInt(_pz);

            bool CanOccupy(float gx, float gz)
            {
                int tx = Mathf.RoundToInt(gx);
                int tz = Mathf.RoundToInt(gz);
                if (tx == curX && tz == curZ) return SurfaceAt(tx, tz).HasValue;
                if (Mathf.Abs(tx - curX) + Mathf.Abs(tz - curZ) == 1)
                    return CanStep(curX, curZ, tx, tz);
                return (CanStep(curX, curZ, tx, curZ) && CanStep(tx, curZ, tx, tz))
                    || (CanStep(curX, curZ, curX, tz) && CanStep(curX, tz, tx, tz));
            }

            bool moved = false;
            if (CanOccupy(nextPx, nextPz))
            {
                _px = nextPx;
                _pz = nextPz;
                moved = true;
            }
            else if (Mathf.Abs(dir.x) > 0.12f && CanOccupy(nextPx, _pz))
            {
                _px = nextPx;
                moved = true;
            }
            else if (Mathf.Abs(dir.y) > 0.12f && CanOccupy(_px, nextPz))
            {
                _pz = nextPz;
                moved = true;
            }

            _pDirX = Mathf.Lerp(_pDirX, dir.x, Mathf.Clamp01(dt * 14f));
            _pDirZ = Mathf.Lerp(_pDirZ, dir.y, Mathf.Clamp01(dt * 14f));

            if (moved)
            {
                _directMoveTimer = 0.12f;
                _walkPhase += dt * 11f;
                var surf = SurfaceAt(Mathf.RoundToInt(_px), Mathf.RoundToInt(_pz));
                if (surf.HasValue) _pElev = Mathf.Lerp(_pElev, surf.Value.elev, Mathf.Clamp01(dt * 10f));

                var cell = new Vector2Int(Mathf.RoundToInt(_px), Mathf.RoundToInt(_pz));
                if (cell != _lastStandingCell)
                {
                    _lastStandingCell = cell;
                    EmitHud();
                }

                CollectNearbyAtHero(0.78f, 0.85f, 0.82f);
            }
            if (!Application.isPlaying) UpdateCharacters(0f);
        }

        private void CollectNearbyAtHero(float roseDist, float chestDist, float pluckDist)
        {
            if (_data == null) return;
            foreach (var r in _data.roses)
                if (!r.collected && Mathf.Abs(_px - r.x) < roseDist && Mathf.Abs(_pz - r.z) < roseDist && Mathf.Abs(_pElev - r.elev) < 0.6f)
                    CollectRose(r.id);
            foreach (var c in _data.chests)
                if (!c.opened && Mathf.Abs(_px - c.x) < chestDist && Mathf.Abs(_pz - c.z) < chestDist && Mathf.Abs(_pElev - c.elev) < 0.6f)
                    OpenChest(c.id);
            foreach (var pl in _data.pluckPatches)
                if (!pl.plucked && Mathf.Abs(_px - pl.x) < pluckDist && Mathf.Abs(_pz - pl.z) < pluckDist && Mathf.Abs(_pElev - pl.elev) < 0.6f)
                    PluckPatch(pl.id);
        }

        public void TryInteractContext()
        {
            if (_data == null) return;
            if (DollhouseOpen)
            {
                _dollhouse?.InteractNearest();
                return;
            }

            // 1. Castle Gate proximity on Castle Tower
            if (_data.castle != null && Mathf.Abs(_pElev - _data.castle.elev) < 0.55f)
            {
                if (Vector2.Distance(new Vector2(_px, _pz), new Vector2(_data.castle.gateX, _data.castle.gateZ)) < 1.75f)
                {
                    RequestEnterCastle();
                    return;
                }
            }

            // 2. Nearby unopened Chest
            foreach (var c in _data.chests)
            {
                if (!c.opened && Mathf.Abs(_pElev - c.elev) < 0.65f && Vector2.Distance(new Vector2(_px, _pz), new Vector2(c.x, c.z)) < 1.55f)
                {
                    OpenChest(c.id);
                    return;
                }
            }

            // 3. Nearby unplucked Patch
            foreach (var pl in _data.pluckPatches)
            {
                if (!pl.plucked && Mathf.Abs(_pElev - pl.elev) < 0.65f && Vector2.Distance(new Vector2(_px, _pz), new Vector2(pl.x, pl.z)) < 1.45f)
                {
                    PluckPatch(pl.id);
                    return;
                }
            }

            // 4. Nearby Creature (Unicorn, Fairy, Woodland friend)
            foreach (var cr in _creatures.Values)
            {
                if (Mathf.Abs(_pElev - cr.def.elev) < 0.9f && Vector2.Distance(new Vector2(_px, _pz), new Vector2(cr.def.x, cr.def.z)) < 1.75f)
                {
                    cr.reactTimer = 1.25f;
                    SpawnBurst(cr.visualTr.position + Vector3.up * 0.5f, 12, Palette.ParticleHearts);
                    _audio?.PlayChime(cr.def.isUnicorn ? "bridge" : "hop");
                    _audio?.PlayVoice(cr.def.voiceKey, true);
                    if (cr.def.isFairy) SummonFairyHint();
                    return;
                }
            }

            // 5. Nearby Mechanism Wheel or Standing-On Elevator/SlideBlock
            foreach (var el in _data.elevators)
            {
                bool nearWheel = Mathf.Abs(_pElev - el.wheelElev) < 0.65f && Vector2.Distance(new Vector2(_px, _pz), new Vector2(el.wheelX, el.wheelZ)) < 1.55f;
                bool onElev = Mathf.RoundToInt(_px) == el.x && Mathf.RoundToInt(_pz) == el.z;
                if (nearWheel || onElev)
                {
                    ActivateToy(ToyKind.Elevator, el.id);
                    return;
                }
            }
            foreach (var br in _data.bridges)
            {
                if (Mathf.Abs(_pElev - br.wheelElev) < 0.65f && Vector2.Distance(new Vector2(_px, _pz), new Vector2(br.wheelX, br.wheelZ)) < 1.55f)
                {
                    ActivateToy(ToyKind.Bridge, br.id);
                    return;
                }
            }
            foreach (var sb in _data.slideBlocks)
            {
                int sx = sb.extended ? sb.bx : sb.ax;
                int sz = sb.extended ? sb.bz : sb.az;
                if (Mathf.RoundToInt(_px) == sx && Mathf.RoundToInt(_pz) == sz && Mathf.Abs(_pElev - sb.elev) < 0.35f)
                {
                    ActivateToy(ToyKind.SlideBlock, sb.id);
                    return;
                }
            }

            // 6. Cheerful Twirl!
            TriggerTwirl();
        }

        public void CycleAndActivateToy()
        {
            var toys = GetSnapshot().toys;
            if (toys == null || toys.Count == 0) return;
            int idx = toys.FindIndex(t => t.playerStandingOn);
            if (idx < 0) idx = toys.FindIndex(t => t.highlighted);
            if (idx < 0)
            {
                _activeToyCycleIdx = (_activeToyCycleIdx + 1) % toys.Count;
                idx = _activeToyCycleIdx;
            }
            var chosen = toys[idx];
            ActivateToy(chosen.kind, chosen.id);
        }

        public void ResetProgress()
        {
            _unlockedOutfits.Clear();
            _unlockedOutfits.Add(OutfitId.starter);
            _equippedOutfit = OutfitId.starter;
            ApplyAnsunetOutfit(_equippedOutfit);
            _openedChests.Clear();
            _collectedRoses.Clear();
            _pluckedPatches.Clear();
            _completedDioramas.Clear();
            _freeRoam = false;
            _currentId = DioramaId.RoseFountain;
            _audio?.SetHero(_selectedHero);
            BuildDiorama(_currentId);
            _audio.SetMusicForDiorama(_currentId);
            SaveState();
            EmitHud();
        }

        public List<Vector2> VerifyPath(float sx, float sz, int tx, int tz) => FindPath(sx, sz, tx, tz);
        public bool IsOutfitGroupActive(OutfitId id) => _outfitGroups.TryGetValue(id, out var go) && go != null && go.activeSelf;
        public void PreviewOpenChest(string id) => OpenChest(id);
        public void PreviewSnapSlideBlock(string id)
        {
            if (!_slides.TryGetValue(id, out var rt)) return;
            rt.t = rt.targetT;
            int x = rt.def.extended ? rt.def.bx : rt.def.ax;
            int z = rt.def.extended ? rt.def.bz : rt.def.az;
            rt.go.transform.localPosition = GridToWorld(x, z, rt.def.elev);
        }

        public void PreviewPlaceHero(float gx, float gz, int elev, float compDx = 0.90f, float compDz = 0.08f)
        {
            _px = gx;
            _pz = gz;
            _pElev = elev;
            _hx = gx + compDx;
            _hz = gz + compDz;
            _hElev = elev;
            _path.Clear();
            UpdateCharacters(0f);
        }

        public void PreviewClearAmbientBubbles()
        {
            if (_fxRoot != null)
            {
                for (int i = _fxRoot.childCount - 1; i >= 0; i--)
                    if (_fxRoot.GetChild(i).name == "Bubble")
                        SafeDestroy(_fxRoot.GetChild(i).gameObject);
            }
            _particles?.ClearBubbles();
        }

        public void PreviewSpawnParticleShowcase()
        {
            if (_particles == null) _particles = new DioramaParticles(SafeDestroy);
            _particles.ClearParticles();
            Vector3 wp = GridToWorld(_px, _pz, _pElev);
            // Four crisp, cleanly separated open-sky zones — comfortably inside frame with generous top sky margin!
            _particles.SpawnBurst(_fxRoot, wp + new Vector3(1.18f, 1.72f, 0.25f), 6, Palette.ParticlePetals, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha), ParticleKind.Petal);
            _particles.SpawnBurst(_fxRoot, wp + new Vector3(-0.08f, 1.62f, 0.25f), 8, new[] { Palette.GoldAccent, Palette.PureWhite, Palette.BubbleGold }, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha), ParticleKind.Sparkle);
            _particles.SpawnBurst(_fxRoot, wp + new Vector3(-0.95f, 1.68f, 0.25f), 6, Palette.ParticleHearts, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha), ParticleKind.Heart);
            _particles.SpawnBurst(_fxRoot, wp + new Vector3(0.65f, 1.74f, 0.25f), 6, Palette.ParticleWater, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha), ParticleKind.WaterDrop);
            // Five crisp iridescent soap bubbles in open upper-left & upper-right sky
            _particles.SpawnBubbleAt(_fxRoot, _bubbleMat, wp + new Vector3(-1.58f, 1.92f, 0.15f), 0.26f);
            _particles.SpawnBubbleAt(_fxRoot, _bubbleMat, wp + new Vector3(-0.82f, 2.08f, 0.15f), 0.24f);
            _particles.SpawnBubbleAt(_fxRoot, _bubbleMat, wp + new Vector3(1.55f, 1.95f, 0.15f), 0.28f);
            _particles.SpawnBubbleAt(_fxRoot, _bubbleMat, wp + new Vector3(0.98f, 2.12f, 0.15f), 0.24f);
            _particles.SpawnBubbleAt(_fxRoot, _bubbleMat, wp + new Vector3(0.20f, 2.08f, 0.15f), 0.26f);
        }

        public void PreviewAdvanceEffects(float simSeconds)
        {
            const float step = 0.04f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(simSeconds / step));
            float dt = simSeconds / steps;
            Quaternion camRot = _mainCam != null ? _mainCam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < steps; i++)
            {
                _fxSimTime += dt;
                UpdateWaterAndWaterfalls(dt, _fxSimTime);
                _particles?.Tick(dt, _fxSimTime, FaceCameraY, camRot);
            }
        }

        public HudSnapshot GetSnapshot()
        {
            if (_data == null)
            {
                return new HudSnapshot
                {
                    currentDiorama = _currentId,
                    completedDioramas = new List<DioramaId>(_completedDioramas),
                    chestsFound = 0,
                    chestsTotal = 0,
                    crownFound = false,
                    totalRoses = _collectedRoses.Count,
                    unlockedOutfits = new List<OutfitId>(_unlockedOutfits),
                    equippedOutfit = _equippedOutfit,
                    selectedHero = _selectedHero,
                    timeOfDay = _timeOfDay,
                    muted = _audio != null && _audio.Muted,
                    lang = _audio != null ? _audio.Language : VoiceLang.de,
                    freeRoam = _freeRoam,
                };
            }
            int regTotal = 0, regFound = 0;
            bool crownFound = false;
            foreach (var c in _data.chests)
            {
                if (c.isCrownFinale) { if (c.opened) crownFound = true; }
                else { regTotal++; if (c.opened) regFound++; }
            }
            var toys = new List<ToyControlInfo>();
            int rpx = Mathf.RoundToInt(_px);
            int rpz = Mathf.RoundToInt(_pz);
            foreach (var el in _data.elevators)
            {
                toys.Add(new ToyControlInfo
                {
                    id = el.id,
                    kind = ToyKind.Elevator,
                    color = Palette.FlowerPink,
                    isActive = el.currentUp,
                    playerStandingOn = (_ridingElevId == el.id) || (rpx == el.x && rpz == el.z),
                    highlighted = _elevs.TryGetValue(el.id, out var ert) && ert.hintTimer > 0f,
                });
            }
            foreach (var sb in _data.slideBlocks)
            {
                int sx = sb.extended ? sb.bx : sb.ax;
                int sz = sb.extended ? sb.bz : sb.az;
                toys.Add(new ToyControlInfo
                {
                    id = sb.id,
                    kind = ToyKind.SlideBlock,
                    color = sb.color,
                    isActive = sb.extended,
                    playerStandingOn = (_ridingSlideId == sb.id) || (rpx == sx && rpz == sz && Mathf.Abs(_pElev - sb.elev) < 0.25f),
                    highlighted = _slides.TryGetValue(sb.id, out var srt) && srt.hintTimer > 0f,
                    isVertical = Mathf.Abs(sb.bz - sb.az) > Mathf.Abs(sb.bx - sb.ax),
                });
            }
            foreach (var br in _data.bridges)
            {
                toys.Add(new ToyControlInfo
                {
                    id = br.id,
                    kind = ToyKind.Bridge,
                    color = Palette.GoldAccent,
                    isActive = br.open,
                    playerStandingOn = false,
                    highlighted = _bridges.TryGetValue(br.id, out var brt) && brt.hintTimer > 0f,
                });
            }
            return new HudSnapshot
            {
                currentDiorama = _currentId,
                completedDioramas = new List<DioramaId>(_completedDioramas),
                chestsFound = regFound,
                chestsTotal = regTotal,
                crownFound = crownFound,
                totalRoses = _collectedRoses.Count,
                unlockedOutfits = new List<OutfitId>(_unlockedOutfits),
                equippedOutfit = _equippedOutfit,
                selectedHero = _selectedHero,
                timeOfDay = _timeOfDay,
                muted = _audio != null && _audio.Muted,
                lang = _audio != null ? _audio.Language : VoiceLang.de,
                freeRoam = _freeRoam,
                toys = toys,
            };
        }

        private void EmitHud() => OnHudUpdated?.Invoke(GetSnapshot());

        private Vector3 GridToWorld(float gx, float gz, float elev)
        {
            float half = (_data.size - 1) * 0.5f;
            return new Vector3(gx - half, elev * StepH, gz - half);
        }

        private void ClearWorld()
        {
            for (int i = _worldRoot.childCount - 1; i >= 0; i--)
                SafeDestroy(_worldRoot.GetChild(i).gameObject);

            if (_fxRoot != null)
            {
                for (int i = _fxRoot.childCount - 1; i >= 0; i--)
                    if (_fxRoot.GetChild(i).name == "Bubble")
                        SafeDestroy(_fxRoot.GetChild(i).gameObject);
            }
            _particles?.ClearBubbles();
            ClearMaterialBucket(_worldMaterials);
            _slides.Clear();
            _elevs.Clear();
            _bridges.Clear();
            _plucks.Clear();
            _roses.Clear();
            _chests.Clear();
            _creatures.Clear();
            _props.Clear();
            _lanternLights.Clear();
            _castleFlags.Clear();
            _castleWindowMats.Clear();
            _castleDoorMats.Clear();
            _castleFlagMats.Clear();
            _castleClockMats.Clear();
            _castleLanternLights.Clear();
            _castlePortalLight = null;
            _castleSpireLight = null;
            _drops.Clear();
            _splashes.Clear();
            _waterfallRunMats.Clear();
            _directMoveTimer = 0f;
            _pMoving = false;
        }

        private void BuildDiorama(DioramaId id)
        {
            ClearWorld();
            _data = DioramaLevels.Create(id);
            foreach (var c in _data.chests) c.opened = _openedChests.Contains(c.id);
            foreach (var r in _data.roses) r.collected = _collectedRoses.Contains(r.id);
            foreach (var p in _data.pluckPatches) p.plucked = _pluckedPatches.Contains(p.id);

            var worldCtx = new DioramaWorldBuilder.WorldContext
            {
                worldRoot = _worldRoot,
                baseLitEmissiveMat = _baseLitEmissiveMat,
                plinthMat = _plinthMat,
                cliffMat = _cliffMat,
                cliffAccentMat = _cliffAccentMat,
                stepMat = _stepMat,
                cloudMat = _cloudMat,
                goldMat = _goldMat,
                waterShimmerMat = _waterShimmerMat,
                waterSkirtMat = _waterSkirtMat,
                waterfallSheetMat = _waterfallSheetMat,
                waterfallFoamMat = _waterfallFoamMat,
                waterfallDropMat = _waterfallDropMat,
                splashRingTex = _splashRingTex,
                mistPuffTex = _mistPuffTex,
                tileMats = _tileMats,
                sharedMaterials = _sharedMaterials,
                worldMaterials = _worldMaterials,
                slides = _slides,
                elevs = _elevs,
                bridges = _bridges,
                plucks = _plucks,
                roses = _roses,
                chests = _chests,
                creatures = _creatures,
                props = _props,
                lanternLights = _lanternLights,
                castleLanternLights = _castleLanternLights,
                castleFlags = _castleFlags,
                castleWindowMats = _castleWindowMats,
                castleDoorMats = _castleDoorMats,
                castleFlagMats = _castleFlagMats,
                castleClockMats = _castleClockMats,
                drops = _drops,
                splashes = _splashes,
                waterfallRunMats = _waterfallRunMats,
                gridToWorld = GridToWorld,
                cloneLit = (tpl, col, sm, em, emStr) => CloneLit(tpl, col, sm, em, emStr, _worldMaterials),
                cloneTransparentUnlit = CloneTransparentUnlit,
                normalizeModelMaterials = NormalizeModelMaterials,
                loadModelPrefab = LoadModelPrefab,
                addContactShadow = AddContactShadow,
                safeDestroy = SafeDestroy,
            };
            _worldBuilder.BuildDioramaWorld(_data, worldCtx);
            _castleWorldPos = worldCtx.castleWorldPos;
            _castlePortalLight = worldCtx.castlePortalLight;
            _castleSpireLight = worldCtx.castleSpireLight;

            // Soap Bubbles (tiny delicate outer-sky iridescent accents)
            for (int i = 0; i < 4; i++) SpawnBubble();

            // Place Ansunet & Hobbi at spawn
            int spElev = _data.cells[_data.spawn.y, _data.spawn.x].elev;
            _px = _data.spawn.x;
            _pz = _data.spawn.y;
            _pElev = spElev;
            _path.Clear();
            _pendingAction = null;
            _ridingElevId = null;
            _ridingSlideId = null;
            _activeToyCycleIdx = -1;
            _lastStandingCell = new Vector2Int(_data.spawn.x, _data.spawn.y);

            _hx = Mathf.Max(0f, _px - 0.55f);
            _hz = Mathf.Min(_data.size - 1, _pz + 0.5f);
            _hElev = spElev;

            _camRig.SetFramingForDiorama(id);
            UpdateCharacters(0f);
            ApplyTimeOfDay(false);
        }

        private GameObject MakeBillboardSprite(string name, Texture2D tex, float width, float height)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.localScale = new Vector3(width, height, 1f);
            q.GetComponent<Renderer>().sharedMaterial = MakeCutoutSpriteMaterial(tex, false);
            return q;
        }

        private void SpawnBubble()
        {
            if (_particles == null) _particles = new DioramaParticles(SafeDestroy);
            _particles.SpawnBubble(_fxRoot, _bubbleMat, _data.size);
        }

        private void SpawnBurst(Vector3 pos, int count, Color[] colors)
        {
            if (_particles == null) _particles = new DioramaParticles(SafeDestroy);
            _particles.SpawnBurst(_fxRoot, pos, count, colors, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha));
        }

        // --- Lighting & Time of Day ---

        public void PositionSkyBackdrop()
        {
            if (_skyBackdrop == null || _mainCam == null) return;
            _skyBackdrop.transform.position = _mainCam.transform.position + _mainCam.transform.forward * 78f;
            _skyBackdrop.transform.rotation = _mainCam.transform.rotation;
            for (int i = 0; i < _starQuads.Count; i++)
            {
                if (_starQuads[i] != null)
                    _starQuads[i].rotation = _mainCam.transform.rotation;
            }
            if (_moonGo != null)
                _moonGo.transform.rotation = _mainCam.transform.rotation;
            if (_moonHaloGo != null && _moonGo != null)
            {
                _moonHaloGo.transform.rotation = _mainCam.transform.rotation;
                _moonHaloGo.transform.position = _moonGo.transform.position + _mainCam.transform.forward * 0.45f;
            }
        }

        private void ApplyTimeOfDay(bool burst)
        {
            Color sky, fog, sunCol, hemiSky, hemiEq, hemiGround;
            float sunInt, wandInt, lanternInt, starAlpha;

            if (_timeOfDay == TimeOfDay.Morning)
            {
                sky = Palette.Hex("#9AD4FA"); fog = Palette.Hex("#C5E6FF");
                sunCol = Palette.Hex("#FFF7E8"); sunInt = 1.12f;
                hemiSky = Palette.Hex("#A8D4FF"); hemiEq = Palette.Hex("#DFC4D4"); hemiGround = Palette.Hex("#A86484");
                wandInt = 0f; lanternInt = 0.0f; starAlpha = 0f;
                if (_sunLight != null) _sunLight.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            }
            else if (_timeOfDay == TimeOfDay.Sunset)
            {
                // Cool twilight-violet zenith vs warm golden grazing sun so pink masonry pops!
                sky = Palette.Hex("#A86488"); fog = Palette.Hex("#C78398");
                sunCol = Palette.Hex("#FFB868"); sunInt = 1.30f;
                hemiSky = Palette.Hex("#9F7CB8"); hemiEq = Palette.Hex("#A26D96"); hemiGround = Palette.Hex("#5E345A");
                wandInt = 0.55f; lanternInt = 0.36f; starAlpha = 0.40f;
                if (_sunLight != null) _sunLight.transform.rotation = Quaternion.Euler(22f, -55f, 0f);
            }
            else
            {
                // Deeper cool-indigo Starlight shadows so glowing amber windows & lanterns become the focal magic!
                sky = Palette.Hex("#1A1E4E"); fog = Palette.Hex("#24245C");
                sunCol = Palette.Hex("#8296E6"); sunInt = 0.20f;
                hemiSky = Palette.Hex("#242958"); hemiEq = Palette.Hex("#18163B"); hemiGround = Palette.Hex("#0F0C26");
                wandInt = 0.55f; lanternInt = 0.46f; starAlpha = 1.0f;
                if (_sunLight != null) _sunLight.transform.rotation = Quaternion.Euler(44f, -42f, 0f);
            }

            if (_mainCam != null)
            {
                _mainCam.backgroundColor = sky;
                _mainCam.clearFlags = CameraClearFlags.SolidColor;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = hemiSky;
            RenderSettings.ambientEquatorColor = hemiEq;
            RenderSettings.ambientGroundColor = hemiGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = _timeOfDay == TimeOfDay.Morning ? 0.006f : (_timeOfDay == TimeOfDay.Sunset ? 0.007f : 0.0028f);

            if (_sunLight != null)
            {
                _sunLight.color = sunCol;
                _sunLight.intensity = sunInt;
                _sunLight.shadows = LightShadows.Soft;
                _sunLight.shadowBias = 0.08f;
                _sunLight.shadowNormalBias = 1.35f;
            }
            if (_wandLight != null) _wandLight.intensity = wandInt;
            foreach (var l in _lanternLights) if (l != null) l.intensity = lanternInt;

            float clInt = _timeOfDay == TimeOfDay.Morning ? 0.08f : (_timeOfDay == TimeOfDay.Sunset ? 0.38f : 0.96f);
            foreach (var l in _castleLanternLights) if (l != null) l.intensity = clInt;

            if (_castlePortalLight != null)
                _castlePortalLight.intensity = _timeOfDay == TimeOfDay.Morning ? 0.12f : (_timeOfDay == TimeOfDay.Sunset ? 0.22f : 0.32f);
            if (_castleSpireLight != null)
                _castleSpireLight.intensity = _timeOfDay == TimeOfDay.Morning ? 0.08f : (_timeOfDay == TimeOfDay.Sunset ? 0.18f : 0.22f);
            if (_moonRimLight != null)
                _moonRimLight.enabled = _timeOfDay == TimeOfDay.Starlight;
            if (_moonRimLeftLight != null)
                _moonRimLeftLight.enabled = _timeOfDay == TimeOfDay.Starlight;

            // Windows: daytime blue diamond-leaded glass -> cozy glowing radial hearth amber at Sunset/Starlight!
            bool isGlassEmissive = _timeOfDay != TimeOfDay.Morning;
            float winEmMul = _timeOfDay == TimeOfDay.Morning ? 0f : (_timeOfDay == TimeOfDay.Sunset ? 0.58f : 2.48f);
            Texture2D dayGlassTex = LoadModelTex("castle_glass_tex");
            Texture2D nightGlassTex = LoadModelTex("castle_glass_night_tex");
            Color winEmCol = _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#FF962E") : Palette.Hex("#FFA230");
            foreach (var m in _castleWindowMats)
            {
                if (m == null) continue;
                bool isLanternBulb = m.name.Contains("CastleWindowGlow");
                if (isLanternBulb)
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Palette.Hex("#FFD87A"));
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Palette.Hex("#FFD87A"));
                    m.EnableKeyword("_EMISSION");
                    float lb = _timeOfDay == TimeOfDay.Morning ? 0.55f : (_timeOfDay == TimeOfDay.Sunset ? 1.85f : 3.40f);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Palette.Hex("#FFA828") * lb);
                }
                else
                {
                    Texture2D targetTex = isGlassEmissive && nightGlassTex != null ? nightGlassTex : dayGlassTex;
                    if (targetTex != null)
                    {
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", targetTex);
                        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", isGlassEmissive ? targetTex : null);
                        m.mainTexture = targetTex;
                    }
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Palette.PureWhite);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", Palette.PureWhite);
                    if (isGlassEmissive)
                    {
                        m.EnableKeyword("_EMISSION");
                        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", winEmCol * winEmMul);
                    }
                    else
                    {
                        m.DisableKeyword("_EMISSION");
                        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                    }
                }
            }
            // Rich dark royal burgundy wood grain stays crisp at night; warm spill comes from lanterns!
            float doorEmMul = _timeOfDay == TimeOfDay.Morning ? 0.0f : (_timeOfDay == TimeOfDay.Sunset ? 0.015f : 0.020f);
            foreach (var m in _castleDoorMats)
            {
                if (m == null) continue;
                if (doorEmMul > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Palette.Hex("#FFBF4D") * doorEmMul);
                }
                else m.DisableKeyword("_EMISSION");
            }
            // Gold-bordered silk flags catch a crisp subtle warm glint at dusk & night without neon blowout
            Texture2D flagTex = LoadModelTex("castle_flag_tex");
            float flagEmMul = _timeOfDay == TimeOfDay.Morning ? 0f : (_timeOfDay == TimeOfDay.Sunset ? 0.14f : 0.18f);
            foreach (var m in _castleFlagMats)
            {
                if (m == null) continue;
                if (flagEmMul > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", flagTex);
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Palette.Hex("#FFD6E8") * flagEmMul);
                }
                else
                {
                    if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", null);
                    m.DisableKeyword("_EMISSION");
                }
            }
            Texture2D clockTex = LoadModelTex("castle_clock_tex");
            float clockEmMul = _timeOfDay == TimeOfDay.Starlight ? 0.92f : (_timeOfDay == TimeOfDay.Sunset ? 0.28f : 0.02f);
            foreach (var m in _castleClockMats)
            {
                if (m == null) continue;
                m.EnableKeyword("_EMISSION");
                if (clockTex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", clockTex);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Palette.Hex("#FFE6A8") * clockEmMul);
            }
            if (_skyBackdropRend != null)
            {
                _skyBackdropRend.sharedMaterial = _timeOfDay == TimeOfDay.Morning ? _skyMorningMat
                    : (_timeOfDay == TimeOfDay.Sunset ? _skySunsetMat : _skyStarlightMat);
            }

            // Issue #11: rich Morning, warm rose-peach Sunset, and soft moonlit Starlight across ALL water & 3D mist layers!
            Color waterTint = _timeOfDay == TimeOfDay.Morning ? Palette.PureWhite
                            : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#B4A4AC")
                                                             : Palette.Hex("#4B6A94");
            Color shimmerTint = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#EDFCFF")
                              : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#F5C8AE")
                                                               : Palette.Hex("#6C92C2");
            Color skirtTint = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#2EAED2")
                            : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#466078")
                                                             : Palette.Hex("#223E68");
            Color wfDeep = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#1CA4C6")
                         : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#3B526E")
                                                          : Palette.Hex("#163058");
            Color wfShallow = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#54DAF0")
                            : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#7C7D94")
                                                             : Palette.Hex("#335A8C");
            Color foamTint = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#F4FEFF")
                           : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#F5CBB8")
                                                            : Palette.Hex("#769AC8");
            Color mistTint = _timeOfDay == TimeOfDay.Morning ? Palette.PureWhite
                           : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#F8D4C2")
                                                            : Palette.Hex("#8EA8DC");
            Color mistEm = _timeOfDay == TimeOfDay.Morning ? Palette.Hex("#E8F6FF") * 0.22f
                         : _timeOfDay == TimeOfDay.Sunset ? Palette.Hex("#F2B8A2") * 0.34f
                                                          : Palette.Hex("#7A9AD4") * 0.52f;
            float dropAlpha = _timeOfDay == TimeOfDay.Starlight ? 0.34f : (_timeOfDay == TimeOfDay.Sunset ? 0.36f : 0.40f);
            float shimAlpha = _timeOfDay == TimeOfDay.Starlight ? 0.28f : 0.48f;
            float wfAlpha = _timeOfDay == TimeOfDay.Starlight ? 0.88f : (_timeOfDay == TimeOfDay.Sunset ? 0.90f : 0.93f);
            float mistAlpha = 1.0f;
            if (_tileMats.TryGetValue(TileKind.Water, out var wMat) && wMat != null)
            {
                waterTint.a = 0.94f;
                if (wMat.HasProperty("_BaseColor")) wMat.SetColor("_BaseColor", waterTint);
            }
            if (_waterSkirtMat != null)
            {
                skirtTint.a = 0.88f;
                if (_waterSkirtMat.HasProperty("_BaseColor")) _waterSkirtMat.SetColor("_BaseColor", skirtTint);
            }
            if (_waterShimmerMat != null)
            {
                shimmerTint.a = shimAlpha;
                if (_waterShimmerMat.HasProperty("_BaseColor")) _waterShimmerMat.SetColor("_BaseColor", shimmerTint);
            }
            if (_waterfallSheetMat != null)
            {
                if (_waterfallSheetMat.HasProperty("_DeepColor")) _waterfallSheetMat.SetColor("_DeepColor", wfDeep);
                if (_waterfallSheetMat.HasProperty("_ShallowColor")) _waterfallSheetMat.SetColor("_ShallowColor", wfShallow);
                if (_waterfallSheetMat.HasProperty("_FoamColor")) _waterfallSheetMat.SetColor("_FoamColor", foamTint);
                if (_waterfallSheetMat.HasProperty("_AlphaScale")) _waterfallSheetMat.SetFloat("_AlphaScale", wfAlpha);
            }
            foreach (var rMat in _waterfallRunMats)
            {
                if (rMat == null) continue;
                if (rMat.HasProperty("_DeepColor")) rMat.SetColor("_DeepColor", wfDeep);
                if (rMat.HasProperty("_ShallowColor")) rMat.SetColor("_ShallowColor", wfShallow);
                if (rMat.HasProperty("_FoamColor")) rMat.SetColor("_FoamColor", foamTint);
                if (rMat.HasProperty("_AlphaScale")) rMat.SetFloat("_AlphaScale", wfAlpha);
            }
            if (_waterfallDropMat != null)
            {
                Color c = foamTint; c.a = dropAlpha;
                if (_waterfallDropMat.HasProperty("_BaseColor")) _waterfallDropMat.SetColor("_BaseColor", c);
            }
            foreach (var sp in _splashes)
            {
                if (sp == null) continue;
                sp.tint = mistTint;
                sp.baseAlpha = mistAlpha;
                if (sp.mat != null)
                {
                    if (sp.mat.HasProperty("_BaseColor")) sp.mat.SetColor("_BaseColor", mistTint);
                    sp.mat.EnableKeyword("_EMISSION");
                    if (sp.mat.HasProperty("_EmissionColor")) sp.mat.SetColor("_EmissionColor", mistEm);
                }
            }
            PositionSkyBackdrop();
            bool showMoon = _timeOfDay == TimeOfDay.Starlight;
            if (_moonGo != null) _moonGo.SetActive(showMoon);
            if (_moonHaloGo != null) _moonHaloGo.SetActive(showMoon);
            _lastStarAlpha = starAlpha;
            for (int i = 0; i < _starMats.Count; i++)
            {
                var mat = _starMats[i];
                if (mat == null) continue;
                Color c = i < _starBaseColors.Count ? _starBaseColors[i] : Palette.StarTint;
                c.a = starAlpha;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            }

            if (burst && _data != null)
            {
                var wp = GridToWorld(_px, _pz, _pElev);
                SpawnBurst(wp + Vector3.up * 1.2f, 12, Palette.ParticleHearts);
            }
        }

        // --- Dynamic Walkability & BFS Pathfinding (Zero Stranding + Prop Obstacles!) ---

        private (int elev, RampDir ramp, string elevId, string slideId)? SurfaceAt(int ix, int iz)
        {
            if (ix < 0 || iz < 0 || ix >= _data.size || iz >= _data.size) return null;

            foreach (var sb in _data.slideBlocks)
            {
                if (!_slides.TryGetValue(sb.id, out var rt)) continue;
                if (Mathf.Abs(rt.t - rt.targetT) < 0.12f)
                {
                    int bx = sb.extended ? sb.bx : sb.ax;
                    int bz = sb.extended ? sb.bz : sb.az;
                    if (ix == bx && iz == bz) return (sb.elev, RampDir.None, null, sb.id);
                }
            }

            foreach (var el in _data.elevators)
            {
                if (!_elevs.TryGetValue(el.id, out var rt)) continue;
                if (ix == el.x && iz == el.z && Mathf.Abs(rt.t - rt.targetT) < 0.08f)
                    return (el.currentUp ? el.highElev : el.lowElev, RampDir.None, el.id, null);
                if (ix == el.x && iz == el.z) return null;
            }

            foreach (var br in _data.bridges)
            {
                if (!br.open) continue;
                foreach (var t in br.tiles)
                    if (ix == t.x && iz == t.y) return (t.z, RampDir.None, null, null);
            }

            var cell = _data.cells[iz, ix];
            if (cell.tile == TileKind.Void || cell.tile == TileKind.Water || cell.elev <= 0) return null;

            if (_data.castle != null)
            {
                if (Mathf.Abs(ix - _data.castle.x) <= 0.7f && Mathf.Abs(iz - _data.castle.z) <= 0.65f)
                    return null;
            }

            foreach (var p in _data.props)
            {
                if (p.blocksWalk && Mathf.RoundToInt(p.x) == ix && Mathf.RoundToInt(p.z) == iz)
                    return null;
            }

            return (cell.elev, cell.ramp, null, null);
        }

        private SurfaceInfo? QuerySurface(int ix, int iz)
        {
            var s = SurfaceAt(ix, iz);
            if (!s.HasValue) return null;
            return new SurfaceInfo { elev = s.Value.elev, ramp = s.Value.ramp, elevId = s.Value.elevId, slideId = s.Value.slideId };
        }

        private bool CanStep(int ax, int az, int bx, int bz)
            => DioramaPathfinder.CanStep(QuerySurface, ax, az, bx, bz);

        private List<Vector2> FindPath(float sx, float sz, int tx, int tz)
            => DioramaPathfinder.FindPath(QuerySurface, sx, sz, tx, tz);

        private List<Vector2> FindNearestReachablePath(float sx, float sz, int tx, int tz)
            => DioramaPathfinder.FindNearestReachablePath(QuerySurface, sx, sz, tx, tz);

        private void HighlightMechanismNear(int tx, int tz, int elev)
        {
            Vector3 tPos = GridToWorld(tx, tz, elev);
            float bestD = float.MaxValue;
            SlideRt bestSlide = null;
            ElevRt bestElev = null;
            BridgeRt bestBridge = null;

            foreach (var br in _bridges.Values)
            {
                if (br.def.open || br.def.tiles.Count == 0) continue;
                var bt = br.def.tiles[0];
                float d = Vector3.Distance(GridToWorld(bt.x, bt.y, bt.z), tPos);
                if (d < bestD) { bestD = d; bestBridge = br; bestElev = null; bestSlide = null; }
            }
            foreach (var el in _elevs.Values)
            {
                float d = Vector3.Distance(GridToWorld(el.def.x, el.def.z, el.def.highElev), tPos);
                if (d < bestD) { bestD = d; bestElev = el; bestBridge = null; bestSlide = null; }
            }
            foreach (var sb in _slides.Values)
            {
                int sx = sb.def.extended ? sb.def.bx : sb.def.ax;
                int sz = sb.def.extended ? sb.def.bz : sb.def.az;
                float d = Vector3.Distance(GridToWorld(sx, sz, sb.def.elev), tPos);
                if (d < bestD) { bestD = d; bestSlide = sb; bestElev = null; bestBridge = null; }
            }

            if (bestBridge != null) bestBridge.hintTimer = 2.4f;
            else if (bestElev != null) bestElev.hintTimer = 2.4f;
            else if (bestSlide != null) bestSlide.hintTimer = 2.4f;
            EmitHud();
        }

        private Vector3? HighlightRelevantMechanism(ChestData target)
        {
            // Highlight closed bridge, unaligned elevator, or unextended slide block nearest target
            float bestDist = float.MaxValue;
            Vector3? bestPos = null;
            Vector3 tPos = GridToWorld(target.x, target.z, target.elev);

            bool anyHighlighted = false;
            foreach (var br in _bridges.Values)
            {
                if (br.def.open) continue;
                br.hintTimer = 2.6f;
                anyHighlighted = true;
                Vector3 wp = GridToWorld(br.def.wheelX, br.def.wheelZ, br.def.wheelElev) + Vector3.up * 1.1f;
                float d = Vector3.Distance(wp, tPos);
                if (d < bestDist) { bestDist = d; bestPos = wp; }
            }
            foreach (var el in _elevs.Values)
            {
                if (el.def.highElev == target.elev && !el.def.currentUp)
                {
                    el.hintTimer = 2.6f;
                    anyHighlighted = true;
                    Vector3 wp = GridToWorld(el.def.wheelX, el.def.wheelZ, el.def.wheelElev) + Vector3.up * 1.1f;
                    float d = Vector3.Distance(wp, tPos);
                    if (d < bestDist) { bestDist = d; bestPos = wp; }
                }
            }
            foreach (var sb in _slides.Values)
            {
                if (sb.def.elev != target.elev || sb.def.extended) continue;
                sb.hintTimer = 2.6f;
                anyHighlighted = true;
                Vector3 wp = GridToWorld(sb.def.ax, sb.def.az, sb.def.elev) + Vector3.up * 0.9f;
                float d = Vector3.Distance(wp, tPos);
                if (d < bestDist) { bestDist = d; bestPos = wp; }
            }
            if (anyHighlighted) EmitHud();
            return bestPos;
        }

        // --- Raycast Tap Handling ---

        private void HandleWorldTap(Vector2 screenPos)
        {
            if (_mainCam == null) return;
            Ray ray = _mainCam.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 120f);
            if (hits.Length == 0) return;
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var h in hits)
            {
                var hp = h.collider.GetComponent<HitProxy>();
                if (hp == null) continue;
                var info = hp.info;

                switch (info.kind)
                {
                    case HitKind.Bubble:
                        PopBubble(h.collider.transform);
                        return;
                    case HitKind.Cloud:
                        SpawnBurst(h.point, 14, Palette.ParticleHearts);
                        _audio.PlayChime("hop");
                        return;
                    case HitKind.Ansunet:
                        continue;
                    case HitKind.Hobbi:
                        _hobbiHappyTimer = 1.35f;
                        if (_selectedHero == HeroId.Mathilda)
                        {
                            SpawnBurst(GridToWorld(_hx, _hz, _hElev) + Vector3.up * 0.7f, 14, Palette.ParticleOwley);
                            _audio.PlayOwlHoot();
                            _audio.PlayRandomVoice(new[] { "owley", "owley_2" }, true);
                        }
                        else
                        {
                            SpawnBurst(GridToWorld(_hx, _hz, _hElev) + Vector3.up * 0.5f, 12, Palette.ParticleHearts);
                            _audio.PlayChime("hop");
                            _audio.PlayRandomVoice(new[] { "hobbi", "hobbi_2" }, true);
                        }
                        return;
                    case HitKind.SlideBlock:
                        if (_slides.TryGetValue(info.id, out var srt))
                        {
                            var sb = srt.def;
                            int cx = sb.extended ? sb.bx : sb.ax;
                            int cz = sb.extended ? sb.bz : sb.az;
                            if (Mathf.RoundToInt(_px) == cx && Mathf.RoundToInt(_pz) == cz && Mathf.Abs(_pElev - sb.elev) < 0.25f)
                            {
                                srt.hintTimer = 1.8f;
                                EmitHud();
                                _audio.PlayChime("hop");
                                return;
                            }
                            var sbPath = FindPath(_px, _pz, cx, cz);
                            if (sbPath.Count > 0)
                            {
                                _path.Clear();
                                _path.AddRange(sbPath);
                                _pendingAction = null;
                                ShowTapRing(cx, cz, sb.elev);
                                _audio.PlayChime("tap");
                            }
                            else
                            {
                                srt.hintTimer = 1.8f;
                                EmitHud();
                                _audio.PlayChime("hop");
                            }
                        }
                        return;
                    case HitKind.Elevator:
                        if (_elevs.TryGetValue(info.id, out var ert))
                        {
                            var el = ert.def;
                            if (Mathf.RoundToInt(_px) == el.x && Mathf.RoundToInt(_pz) == el.z)
                            {
                                ert.hintTimer = 1.8f;
                                EmitHud();
                                _audio.PlayChime("hop");
                                return;
                            }
                            var elPath = FindPath(_px, _pz, el.x, el.z);
                            if (elPath.Count > 0)
                            {
                                _path.Clear();
                                _path.AddRange(elPath);
                                _pendingAction = null;
                                ShowTapRing(el.x, el.z, el.currentUp ? el.highElev : el.lowElev);
                                _audio.PlayChime("tap");
                            }
                            else
                            {
                                ert.hintTimer = 1.8f;
                                EmitHud();
                                _audio.PlayChime("hop");
                            }
                        }
                        return;
                    case HitKind.ElevWheel:
                        ToggleElevator(info.id);
                        return;
                    case HitKind.BridgeWheel:
                        ToggleBridge(info.id);
                        return;
                    case HitKind.Pluck:
                        PluckPatch(info.id);
                        return;
                    case HitKind.Chest:
                    case HitKind.Rose:
                    case HitKind.CastleGate:
                        HandleGoalTap(info);
                        return;
                    case HitKind.Creature:
                        if (_creatures.TryGetValue(info.id, out var crt))
                        {
                            crt.reactTimer = 1.25f;
                            SpawnBurst(crt.visualTr.position + Vector3.up * 0.5f, 12, Palette.ParticleHearts);
                            _audio.PlayChime(crt.def.isUnicorn ? "bridge" : "hop");
                            _audio.PlayVoice(crt.def.voiceKey, true);
                            if (crt.def.isFairy) SummonFairyHint();
                        }
                        return;
                    case HitKind.Prop:
                        if (_props.TryGetValue(info.id, out var prt))
                        {
                            prt.shakeTimer = 0.8f;
                            Vector3 wp = GridToWorld(info.x, info.z, info.elev);
                            if (info.propKind == "prop_mushroom_cluster")
                            {
                                _audio.PlayMarimba(_marimbaIdx++);
                                SpawnBurst(wp + Vector3.up * 0.5f, 10, Palette.Rainbow);
                            }
                            else
                            {
                                _audio.PlayBirdChirp();
                                SpawnBurst(wp + Vector3.up * 1.2f, 12, Palette.ParticlePetals);
                            }
                        }
                        return;
                    case HitKind.Water:
                        SpawnBurst(GridToWorld(info.x, info.z, info.elev) + Vector3.up * 0.2f, 12, Palette.ParticleWater);
                        _audio.PlayRibbit();
                        _audio.PlayVoice("frog_ribbit", true);
                        return;
                    case HitKind.Tile:
                        if (Mathf.RoundToInt(_px) == info.x && Mathf.RoundToInt(_pz) == info.z)
                        {
                            ShowTapRing(info.x, info.z, info.elev);
                            _audio.PlayChime("tap");
                            return;
                        }
                        var tilePath = FindPath(_px, _pz, info.x, info.z);
                        if (tilePath.Count > 0)
                        {
                            _path.Clear();
                            _path.AddRange(tilePath);
                            _pendingAction = null;
                            ShowTapRing(info.x, info.z, info.elev);
                            _audio.PlayChime("tap");
                        }
                        else
                        {
                            // Strict Captain Toad UX: walk to nearest reachable tile + glow the blocking mechanism!
                            var nearPath = FindNearestReachablePath(_px, _pz, info.x, info.z);
                            if (nearPath.Count > 0)
                            {
                                _path.Clear();
                                _path.AddRange(nearPath);
                                _pendingAction = null;
                                var last = nearPath[nearPath.Count - 1];
                                int lx = Mathf.RoundToInt(last.x);
                                int lz = Mathf.RoundToInt(last.y);
                                ShowTapRing(lx, lz, SurfaceAt(lx, lz)?.elev ?? info.elev);
                            }
                            HighlightMechanismNear(info.x, info.z, info.elev);
                            _audio.PlayChime("hop");
                        }
                        return;
                }
            }
        }

        private void HandleGoalTap(HitInfo info)
        {
            var path = FindPath(_px, _pz, info.x, info.z);
            float dist = Vector2.Distance(new Vector2(_px, _pz), new Vector2(info.x, info.z));
            if (dist < 1.35f)
            {
                ExecutePendingAction(info);
                return;
            }
            if (path.Count > 0)
            {
                _path.Clear();
                _path.AddRange(path);
                _pendingAction = info;
                ShowTapRing(info.x, info.z, SurfaceAt(info.x, info.z)?.elev ?? 1);
                _audio.PlayChime("tap");
            }
            else if (info.kind == HitKind.Chest)
            {
                // Smart toddler UX: pulse the switch/block/elevator needed instead of silence!
                var c = _data.chests.Find(x => x.id == info.id);
                if (c != null) HighlightRelevantMechanism(c);
                _audio.PlayChime("hop");
                _audio.PlayVoice("fairy_hint", true);
            }
            else
            {
                _audio.PlayChime("hop");
            }
        }

        private void SetMoveGoal(int tx, int tz, HitInfo? action)
        {
            var path = FindPath(_px, _pz, tx, tz);
            _path.Clear();
            _path.AddRange(path);
            _pendingAction = action;
        }

        private void ToggleSlideBlock(string id)
        {
            if (!_slides.TryGetValue(id, out var rt)) return;
            var sb = rt.def;
            int oldX = sb.extended ? sb.bx : sb.ax;
            int oldZ = sb.extended ? sb.bz : sb.az;
            bool riding = (_ridingSlideId == id) || (Mathf.RoundToInt(_px) == oldX && Mathf.RoundToInt(_pz) == oldZ && Mathf.Abs(_pElev - sb.elev) < 0.25f);

            sb.extended = !sb.extended;
            rt.targetT = sb.extended ? 1f : 0f;
            rt.hintTimer = 0f;
            _path.Clear();
            if (riding) _ridingSlideId = id;

            int nx = sb.extended ? sb.bx : sb.ax;
            int nz = sb.extended ? sb.bz : sb.az;
            SpawnBurst(GridToWorld(nx, nz, sb.elev) + Vector3.up * 0.4f, 12, new[] { sb.color, Palette.GoldAccent, Palette.PureWhite });
            _audio.PlayMarimba(sb.extended ? 4 : 1);
            _audio.PlayChime("bridge");
            EmitHud();
        }

        private void ToggleElevator(string id)
        {
            if (!_elevs.TryGetValue(id, out var rt)) return;
            var el = rt.def;
            el.currentUp = !el.currentUp;
            rt.targetT = el.currentUp ? 1f : 0f;
            rt.spinTimer = 1.6f;
            rt.hintTimer = 0f;
            _path.Clear();

            if (_ridingElevId == id || (Mathf.RoundToInt(_px) == el.x && Mathf.RoundToInt(_pz) == el.z))
                _ridingElevId = id;

            Vector3 wp = GridToWorld(el.x, el.z, el.currentUp ? el.highElev : el.lowElev);
            SpawnBurst(wp + Vector3.up * 0.4f, 12, Palette.ParticlePetals);
            _audio.PlayChime("bridge");
            _audio.PlayVoice("stairs_up", true);
            EmitHud();
        }

        private void ToggleBridge(string id)
        {
            if (!_bridges.TryGetValue(id, out var rt)) return;
            var br = rt.def;
            // Zero-stranding safeguard: never fold bridge out from under Ansunet!
            if (br.open)
            {
                foreach (var t in br.tiles)
                {
                    if (Mathf.RoundToInt(_px) == t.x && Mathf.RoundToInt(_pz) == t.y)
                    {
                        SpawnBurst(GridToWorld(_px, _pz, _pElev) + Vector3.up * 0.5f, 8, Palette.Rainbow);
                        _audio.PlayBounce();
                        return;
                    }
                }
            }

            br.open = !br.open;
            rt.targetT = br.open ? 1f : 0f;
            rt.spinTimer = 1.8f;
            rt.hintTimer = 0f;
            _path.Clear();
            foreach (var t in br.tiles)
                SpawnBurst(GridToWorld(t.x, t.y, t.z) + Vector3.up * 0.3f, 12, Palette.Rainbow);
            _audio.PlayChime("bridge");
            if (br.open) _audio.PlayVoice("bridge_open", true);
            EmitHud();
        }

        private void PluckPatch(string id)
        {
            var pl = _data.pluckPatches.Find(x => x.id == id);
            if (pl == null || pl.plucked) return;
            pl.plucked = true;
            _pluckedPatches.Add(id);
            if (_plucks.TryGetValue(id, out var go))
            {
                SafeDestroy(go);
                _plucks.Remove(id);
            }
            Vector3 wp = GridToWorld(pl.x, pl.z, pl.elev);
            _audio.PlayBounce();
            if (pl.reward == PluckReward.Bubbles)
            {
                for (int i = 0; i < 6; i++) SpawnBubble();
                SpawnBurst(wp + Vector3.up * 0.5f, 14, Palette.ParticleWater);
            }
            else if (pl.reward == PluckReward.Rose)
            {
                _collectedRoses.Add("pluck_rose_" + pl.id);
                SpawnBurst(wp + Vector3.up * 0.6f, 16, Palette.ParticleRose);
                _audio.PlayChime("rose");
            }
            else if (pl.reward == PluckReward.Butterflies)
            {
                SpawnBurst(wp + Vector3.up * 0.6f, 18, Palette.ParticlePetals);
                _audio.PlayVoice("butterfly", true);
            }
            else
            {
                SpawnBurst(wp + Vector3.up * 0.6f, 18, Palette.Rainbow);
                _audio.PlayChime("dress");
            }
            SaveState();
            EmitHud();
        }

        private void CollectRose(string id)
        {
            var r = _data.roses.Find(x => x.id == id);
            if (r == null || r.collected) return;
            r.collected = true;
            _collectedRoses.Add(id);
            if (_roses.TryGetValue(id, out var go))
            {
                SafeDestroy(go);
                _roses.Remove(id);
            }
            SpawnBurst(GridToWorld(r.x, r.z, r.elev) + Vector3.up * 0.5f, 12, Palette.ParticleRose);
            _audio.PlayChime("rose");
            _audio.PlayRandomVoice(new[] { "rose_1", "rose_2", "rose_3", "rose_4" });
            SaveState();
            EmitHud();
        }

        private void OpenChest(string id)
        {
            var c = _data.chests.Find(x => x.id == id);
            if (c == null || c.opened) return;
            c.opened = true;
            _openedChests.Add(id);

            if (_chests.TryGetValue(id, out var rt))
            {
                rt.targetLidAngle = -105f;
                if (rt.halo != null) { SafeDestroy(rt.halo); rt.halo = null; }
                if (rt.crown != null) { SafeDestroy(rt.crown); rt.crown = null; }
            }

            Vector3 wp = GridToWorld(c.x, c.z, c.elev);
            SpawnBurst(wp + Vector3.up * 0.8f, c.isCrownFinale ? 28 : 20, Palette.Rainbow);
            SpawnBurst(wp + Vector3.up * 0.6f, 14, Palette.ParticleHearts);
            _camRig.Shake(0.28f);
            _twirlTimer = 1.0f;
            _hobbiHappyTimer = 1.6f;

            if (c.outfitId.HasValue)
            {
                bool isNew = _unlockedOutfits.Add(c.outfitId.Value);
                _equippedOutfit = c.outfitId.Value;
                ApplyAnsunetOutfit(_equippedOutfit);
                // Crown Finale chests celebrate via the Celebration modal + fanfare instead of stacking DressBanner / dress_found.
                if (!c.isCrownFinale)
                {
                    _audio.PlayChime("dress");
                    _audio.PlayVoice("dress_found", true);
                    if (isNew) OnOutfitUnlocked?.Invoke(c.outfitId.Value);
                }
            }
            else
            {
                if (c.surprise == SurpriseKind.BubbleBurst) for (int i = 0; i < 6; i++) SpawnBubble();
                if (c.surprise == SurpriseKind.RoseBurst) _collectedRoses.Add("chest_bonus_" + id);
                _audio.PlayChime("dress");
                _audio.PlayVoice("chest_surprise", true);
            }

            if (c.isCrownFinale)
            {
                _completedDioramas.Add(_currentId);
                _audio.PlayChime("fanfare");
                _audio.PlayVoice("celebrate", true);
                OnIslandCompleted?.Invoke(_currentId);
            }
            SaveState();
            EmitHud();
        }

        private void ExecutePendingAction(HitInfo info)
        {
            if (info.kind == HitKind.Chest) OpenChest(info.id);
            else if (info.kind == HitKind.Rose) CollectRose(info.id);
            else if (info.kind == HitKind.CastleGate) RequestEnterCastle();
        }

        private void PopBubble(Transform tr)
        {
            if (_particles == null) return;
            if (!_particles.TryPopBubble(tr, _fxRoot, (tex, col, alpha) => CloneTransparentUnlit(tex, col, alpha), out _))
                return;
            _bubbleStreak = (Time.time - _lastBubblePopTime < 1.8f) ? _bubbleStreak + 1 : 0;
            _lastBubblePopTime = Time.time;
            _audio.PlayBubblePop(_bubbleStreak);
            SpawnBubble();
        }

        private void ShowTapRing(int x, int z, int elev)
        {
            _tapRing.localPosition = GridToWorld(x, z, elev) + Vector3.up * 0.04f;
            _tapRingTimer = 0.55f;
        }

        // --- Per-Frame Simulation ---

        private void Update()
        {
            if (!_initialized || DollhouseOpen || _data == null || _islandRoot == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            float tNow = Time.time;
            if (_castleCooldown > 0f) _castleCooldown -= dt;

            // Gentle floating island hover
            _islandRoot.localPosition = new Vector3(0f, Mathf.Sin(tNow * 1.1f) * 0.06f, 0f);

            bool hudDirty = false;

            // Slide blocks & riding
            foreach (var rt in _slides.Values)
            {
                var sb = rt.def;
                if (Mathf.Abs(rt.t - rt.targetT) > 0.001f)
                {
                    float step = dt * 2.2f;
                    rt.t = rt.t < rt.targetT ? Mathf.Min(rt.targetT, rt.t + step) : Mathf.Max(rt.targetT, rt.t - step);
                    float e = EaseInOut(rt.t);
                    float gx = Mathf.Lerp(sb.ax, sb.bx, e);
                    float gz = Mathf.Lerp(sb.az, sb.bz, e);
                    rt.go.transform.localPosition = GridToWorld(gx, gz, sb.elev);
                    if (_ridingSlideId == sb.id)
                    {
                        _px = gx; _pz = gz; _pElev = sb.elev;
                        if (Mathf.Abs(rt.t - rt.targetT) < 0.01f)
                        {
                            _px = sb.extended ? sb.bx : sb.ax;
                            _pz = sb.extended ? sb.bz : sb.az;
                            _ridingSlideId = null;
                            hudDirty = true;
                        }
                    }
                }
                if (rt.hintTimer > 0f)
                {
                    rt.hintTimer -= dt;
                    if (rt.hintTimer <= 0f) { rt.hintTimer = 0f; hudDirty = true; }
                    float s = 0.46f + Mathf.Abs(Mathf.Sin(tNow * 9f)) * 0.16f;
                    rt.glow.transform.localScale = new Vector3(s, 0.06f, s);
                }
                else
                {
                    rt.glow.transform.localScale = new Vector3(0.46f, 0.04f, 0.46f);
                }
            }

            // Elevators & riding
            foreach (var rt in _elevs.Values)
            {
                var el = rt.def;
                if (Mathf.Abs(rt.t - rt.targetT) > 0.001f)
                {
                    float step = dt * 0.85f;
                    rt.t = rt.t < rt.targetT ? Mathf.Min(rt.targetT, rt.t + step) : Mathf.Max(rt.targetT, rt.t - step);
                    float elev = Mathf.Lerp(el.lowElev, el.highElev, EaseInOut(rt.t));
                    rt.platform.transform.localPosition = GridToWorld(el.x, el.z, elev);
                    if (_ridingElevId == el.id)
                    {
                        _pElev = elev;
                        _hElev = elev;
                        if (Mathf.Abs(rt.t - rt.targetT) < 0.01f)
                        {
                            _pElev = el.currentUp ? el.highElev : el.lowElev;
                            _hElev = _pElev;
                            _ridingElevId = null;
                            hudDirty = true;
                        }
                    }
                }
                float spin = (rt.spinTimer > 0f || rt.hintTimer > 0f) ? 280f : 38f;
                rt.wheelHub.Rotate(0f, spin * dt, 0f);
                if (rt.spinTimer > 0f) rt.spinTimer -= dt;
                if (rt.hintTimer > 0f)
                {
                    rt.hintTimer -= dt;
                    if (rt.hintTimer <= 0f) { rt.hintTimer = 0f; hudDirty = true; }
                }
            }

            // Bridges
            foreach (var rt in _bridges.Values)
            {
                if (Mathf.Abs(rt.t - rt.targetT) > 0.001f)
                {
                    float step = dt * 1.9f;
                    rt.t = rt.t < rt.targetT ? Mathf.Min(rt.targetT, rt.t + step) : Mathf.Max(rt.targetT, rt.t - step);
                    for (int i = 0; i < rt.slats.Count; i++)
                    {
                        float delay = (i / (float)Mathf.Max(1, rt.slats.Count)) * 0.45f;
                        float localT = Mathf.Clamp01((rt.t - delay) / 0.55f);
                        bool vis = localT > 0.02f;
                        rt.slats[i].SetActive(vis);
                        if (vis)
                        {
                            float e = EaseInOut(localT);
                            rt.slats[i].transform.localScale = new Vector3(0.96f * e, 0.12f * e, 0.16f * e);
                        }
                    }
                }
                float spin = (rt.spinTimer > 0f || rt.hintTimer > 0f) ? 280f : 38f;
                rt.wheelHub.Rotate(0f, spin * dt, 0f);
                if (rt.spinTimer > 0f) rt.spinTimer -= dt;
                if (rt.hintTimer > 0f)
                {
                    rt.hintTimer -= dt;
                    if (rt.hintTimer <= 0f) { rt.hintTimer = 0f; hudDirty = true; }
                }
            }

            // Pluck ribbons, roses, chests (anchored sine — zero drift!)
            foreach (var kv in _plucks)
            {
                var p = _data.pluckPatches.Find(x => x.id == kv.Key);
                if (p != null)
                {
                    kv.Value.transform.localPosition = GridToWorld(p.x, p.z, p.elev) + Vector3.up * (Mathf.Sin(tNow * 3.5f + p.x) * 0.05f);
                    kv.Value.transform.Rotate(0f, 52f * dt, 0f);
                }
            }
            foreach (var kv in _roses)
            {
                var r = _data.roses.Find(x => x.id == kv.Key);
                if (r != null)
                {
                    kv.Value.transform.localPosition = GridToWorld(r.x, r.z, r.elev) + Vector3.up * (0.14f + Mathf.Sin(tNow * 3f + r.x) * 0.07f);
                    kv.Value.transform.Rotate(0f, 65f * dt, 0f);
                }
            }
            foreach (var rt in _chests.Values)
            {
                if (rt.lidTr != null && Mathf.Abs(rt.lidAngle - rt.targetLidAngle) > 0.2f)
                {
                    rt.lidAngle = Mathf.Lerp(rt.lidAngle, rt.targetLidAngle, Mathf.Clamp01(dt * 8f));
                    rt.lidTr.localRotation = rt.lidBaseRot * Quaternion.Euler(rt.lidAngle, 0f, 0f);
                }
                if (rt.halo != null)
                {
                    float s = 0.86f + Mathf.Sin(tNow * 3.2f) * 0.11f;
                    rt.halo.transform.localScale = new Vector3(s, 0.015f, s);
                }
                if (rt.crown != null)
                {
                    rt.crown.transform.Rotate(0f, 115f * dt, 0f);
                    Vector3 cp = rt.crown.transform.localPosition;
                    rt.crown.transform.localPosition = new Vector3(cp.x, rt.crownBaseY + Mathf.Sin(tNow * 3.4f) * 0.10f, cp.z);
                }
            }
            foreach (var cr in _creatures.Values)
            {
                float hop = cr.reactTimer > 0f ? Mathf.Abs(Mathf.Sin(cr.reactTimer * 14f)) * 0.30f : 0f;
                if (cr.reactTimer > 0f) cr.reactTimer -= dt;
                float bob = cr.def.isFairy ? Mathf.Sin(tNow * 2.8f + cr.phase) * 0.11f : 0f;
                cr.visualTr.localPosition = new Vector3(0f, cr.baseY + bob + hop, 0f);
                if (cr.wingL != null) cr.wingL.localRotation = cr.wingLBase * Quaternion.Euler(0f, Mathf.Sin(tNow * 16f + cr.phase) * 28f, 0f);
                if (cr.wingR != null) cr.wingR.localRotation = cr.wingRBase * Quaternion.Euler(0f, -Mathf.Sin(tNow * 16f + cr.phase) * 28f, 0f);
                if (cr.tail != null) cr.tail.localRotation = cr.tailBase * Quaternion.Euler(0f, Mathf.Sin(tNow * 5f + cr.phase) * 18f, 0f);
            }
            foreach (var prt in _props.Values)
            {
                if (prt.swingSeat != null)
                    prt.swingSeat.localRotation = prt.seatBaseRot * Quaternion.Euler(Mathf.Sin(tNow * 2.1f) * 16f, 0f, 0f);
                if (prt.shakeTimer > 0f)
                {
                    prt.shakeTimer -= dt;
                    prt.tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(tNow * 36f) * 6f * prt.shakeTimer);
                }
                else prt.tr.localRotation = Quaternion.identity;
            }

            foreach (var fl in _castleFlags)
                fl.localRotation = Quaternion.Euler(0f, Mathf.Sin(tNow * 3.8f) * 18f, 0f);

            UpdateWaterAndWaterfalls(dt, tNow);

            PositionSkyBackdrop();
            if (_lastStarAlpha > 0.01f)
            {
                for (int i = 0; i < _starMats.Count; i++)
                {
                    var mat = _starMats[i];
                    if (mat == null) continue;
                    Color c = i < _starBaseColors.Count ? _starBaseColors[i] : Palette.StarTint;
                    float twinkle = 0.72f + 0.28f * Mathf.Sin(tNow * (1.8f + i * 0.55f) + i * 1.4f);
                    c.a = _lastStarAlpha * twinkle;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                }
            }
            foreach (var c in _clouds)
            {
                c.angle += dt * c.speed;
                c.tr.position = new Vector3(Mathf.Cos(c.angle) * c.radius, c.y + Mathf.Sin(tNow * 0.7f + c.phase) * 0.2f, Mathf.Sin(c.angle) * c.radius);
            }

            Quaternion camRot = _mainCam != null ? _mainCam.transform.rotation : Quaternion.identity;
            _particles?.Tick(dt, tNow, FaceCameraY, camRot);

            if (_tapRingTimer > 0f)
            {
                _tapRingTimer = Mathf.Max(0f, _tapRingTimer - dt);
                float p = 1f - _tapRingTimer / 0.55f;
                _tapRing.localScale = new Vector3(0.5f + p * 0.85f, 0.02f, 0.5f + p * 0.85f);
                Color c = Palette.GoldAccent; c.a = (1f - p) * 0.85f;
                _tapRingRend.sharedMaterial.SetColor("_BaseColor", c);
            }
            else
            {
                Color c = Palette.GoldAccent; c.a = 0f;
                _tapRingRend.sharedMaterial.SetColor("_BaseColor", c);
            }

            if (_fairyActive)
            {
                _fairyTimer -= dt;
                Vector3 tgt = _fairyTarget + Vector3.up * Mathf.Sin(tNow * 4.5f) * 0.16f;
                _fairyOrb.transform.localPosition = Vector3.Lerp(_fairyOrb.transform.localPosition, tgt, Mathf.Clamp01(dt * 3.2f));
                if (_fairyTimer <= 0f) { _fairyActive = false; _fairyOrb.SetActive(false); }
            }

            UpdateCharacters(dt);
            if (hudDirty) EmitHud();
        }

        private void UpdateCharacters(float dt)
        {
            if (_directMoveTimer > 0f) _directMoveTimer = Mathf.Max(0f, _directMoveTimer - dt);
            if (_path.Count > 0 && _ridingElevId == null && _ridingSlideId == null)
            {
                var next = _path[0];
                float dx = next.x - _px, dz = next.y - _pz;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                const float spd = 3.35f;
                if (d <= spd * dt)
                {
                    _px = next.x; _pz = next.y;
                    _path.RemoveAt(0);
                    var surf = SurfaceAt(Mathf.RoundToInt(next.x), Mathf.RoundToInt(next.y));
                    if (surf.HasValue) _pElev = surf.Value.elev;
                    _pMoving = _path.Count > 0;

                    CollectNearbyAtHero(0.72f, 0.72f, 0.72f);
                    EmitHud();
                }
                else
                {
                    float tx = dx / d, tz = dz / d;
                    _px += tx * spd * dt;
                    _pz += tz * spd * dt;
                    _pDirX = Mathf.Lerp(_pDirX, tx, Mathf.Clamp01(dt * 14f));
                    _pDirZ = Mathf.Lerp(_pDirZ, tz, Mathf.Clamp01(dt * 14f));
                    _pMoving = true;
                    _walkPhase += dt * 11f;
                    var surf = SurfaceAt(Mathf.RoundToInt(_px), Mathf.RoundToInt(_pz))
                               ?? SurfaceAt(Mathf.RoundToInt(next.x), Mathf.RoundToInt(next.y));
                    if (surf.HasValue) _pElev = Mathf.Lerp(_pElev, surf.Value.elev, Mathf.Clamp01(dt * 8f));
                }
            }
            else
            {
                _pMoving = _directMoveTimer > 0f;
                if (_pendingAction.HasValue)
                {
                    var pa = _pendingAction.Value;
                    if (Vector2.Distance(new Vector2(_px, _pz), new Vector2(pa.x, pa.z)) < 1.35f)
                        ExecutePendingAction(pa);
                    _pendingAction = null;
                }
            }

            if (_twirlTimer > 0f) _twirlTimer = Mathf.Max(0f, _twirlTimer - dt);
            float twirlProg = _twirlTimer > 0f ? 1f - _twirlTimer / 0.9f : 0f;
            float jump = twirlProg > 0f ? Mathf.Sin(twirlProg * Mathf.PI) * 0.42f : 0f;

            Vector3 pwp = GridToWorld(_px, _pz, _pElev);
            _playerGroup.transform.localPosition = pwp;
            _wandLight.transform.localPosition = pwp + Vector3.up * 1.35f;
            if (_camRig != null && !DollhouseOpen) _camRig.SetHeroWorldPosition(pwp);

            if (_playerVisual != null)
            {
                _playerVisual.localPosition = new Vector3(0f, jump, 0f);
                Vector3 pFwd = new Vector3(_pDirX, 0f, _pDirZ);
                if (pFwd.sqrMagnitude > 0.001f)
                {
                    Quaternion desired = Quaternion.LookRotation(pFwd.normalized, Vector3.up);
                    if (twirlProg > 0f)
                        _playerVisual.localRotation = desired * Quaternion.Euler(0f, twirlProg * 720f, 0f);
                    else
                        _playerVisual.localRotation = Quaternion.Slerp(_playerVisual.localRotation, desired, Mathf.Clamp01(dt * 12f));
                }
                float swing = _pMoving ? Mathf.Sin(_walkPhase) * 34f : 0f;
                float armSwing = twirlProg > 0f ? -75f : -swing * 0.8f;
                if (_pLegL != null) _pLegL.localRotation = _pLegLBase * Quaternion.Euler(swing, 0f, 0f);
                if (_pLegR != null) _pLegR.localRotation = _pLegRBase * Quaternion.Euler(-swing, 0f, 0f);
                if (_pArmL != null) _pArmL.localRotation = _pArmLBase * Quaternion.Euler(armSwing, 0f, twirlProg > 0f ? 28f : 0f);
                if (_pArmR != null) _pArmR.localRotation = _pArmRBase * Quaternion.Euler(twirlProg > 0f ? -75f : swing * 0.8f, 0f, twirlProg > 0f ? -28f : 0f);
                if (_pTorso != null) _pTorso.localPosition = _pTorsoBasePos + new Vector3(0f, (_pMoving ? Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.04f : Mathf.Sin(Time.time * 2.5f) * 0.012f), 0f);
            }

            // Hobbi cheerfully hops behind!
            float thx = _px - _pDirX * 0.72f;
            float thz = _pz - _pDirZ * 0.72f;
            float hdx = thx - _hx, hdz = thz - _hz;
            float hd = Mathf.Sqrt(hdx * hdx + hdz * hdz);
            if (hd > 0.2f && _ridingElevId == null && _ridingSlideId == null)
            {
                float hs = Mathf.Min(hd, 3.05f * dt);
                _hx += (hdx / hd) * hs;
                _hz += (hdz / hd) * hs;
                _hDirX = hdx / hd; _hDirZ = hdz / hd;
                _hopPhase += dt * 11f;
                _hElev = Mathf.Lerp(_hElev, _pElev, Mathf.Clamp01(dt * 8f));
            }
            else if (_hobbiHappyTimer > 0f) _hopPhase += dt * 12f;
            else _hopPhase = 0f;
            if (_hobbiHappyTimer > 0f) _hobbiHappyTimer -= dt;

            bool isOwley = _selectedHero == HeroId.Mathilda;
            float hopY;
            if (isOwley)
            {
                float hoverBase = 0.28f + Mathf.Sin(Time.time * 3.2f) * 0.08f;
                float excited = _hobbiHappyTimer > 0f ? Mathf.Abs(Mathf.Sin(_hobbiHappyTimer * 10f)) * 0.24f : 0f;
                hopY = hoverBase + excited;
            }
            else
            {
                hopY = _hobbiHappyTimer > 0f ? Mathf.Abs(Mathf.Sin(_hobbiHappyTimer * 12f)) * 0.34f : Mathf.Abs(Mathf.Sin(_hopPhase)) * 0.16f;
            }
            _hobbiGroup.transform.localPosition = GridToWorld(_hx, _hz, _hElev);
            if (_hobbiVisual != null)
            {
                _hobbiVisual.localPosition = new Vector3(0f, hopY, 0f);
                Vector3 hFwd = new Vector3(_hDirX, 0f, _hDirZ);
                if (hFwd.sqrMagnitude > 0.001f)
                {
                    Quaternion hDes = Quaternion.LookRotation(hFwd.normalized, Vector3.up);
                    _hobbiVisual.localRotation = Quaternion.Slerp(_hobbiVisual.localRotation, hDes, Mathf.Clamp01(dt * 10f));
                }
                if (isOwley)
                {
                    float flapFreq = (_hobbiHappyTimer > 0f || hd > 0.2f) ? 16f : 7.5f;
                    float flapAmp = (_hobbiHappyTimer > 0f || hd > 0.2f) ? 34f : 14f;
                    float flap = Mathf.Sin(Time.time * flapFreq) * flapAmp;
                    if (_hWingL != null) _hWingL.localRotation = _hWingLBase * Quaternion.Euler(0f, flap, 0f);
                    if (_hWingR != null) _hWingR.localRotation = _hWingRBase * Quaternion.Euler(0f, -flap, 0f);
                    if (_hTail != null) _hTail.localRotation = _hTailBase * Quaternion.Euler(Mathf.Sin(Time.time * 6f) * 10f, 0f, 0f);
                }
                else
                {
                    float earFlop = hopY * 45f;
                    if (_hEarL != null) _hEarL.localRotation = _hEarLBase * Quaternion.Euler(-7f + earFlop, 0f, -10f);
                    if (_hEarR != null) _hEarR.localRotation = _hEarRBase * Quaternion.Euler(-7f + earFlop, 0f, 10f);
                    if (_hTail != null) _hTail.localRotation = _hTailBase * Quaternion.Euler(0f, Mathf.Sin(Time.time * 8f) * 14f, 0f);
                }
            }
        }

        private string PickCamDir8(float dx, float dz)
        {
            if (_mainCam == null) return "s";
            Vector3 fwd = _mainCam.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = new Vector3(-1f, 0f, -1f);
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float sx = dx * right.x + dz * right.z;
            float sy = -(dx * fwd.x + dz * fwd.z);
            if (Mathf.Sqrt(sx * sx + sy * sy) < 0.01f) return "s";
            float deg = (Mathf.Atan2(sy, sx) * Mathf.Rad2Deg + 360f) % 360f;
            return DioramaLevels.Dir8[Mathf.RoundToInt(deg / 45f) % 8];
        }

        private void FaceCameraY(Transform tr)
        {
            if (_mainCam == null) return;
            Vector3 dir = _mainCam.transform.position - tr.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                tr.rotation = Quaternion.LookRotation(-dir.normalized, Vector3.up);
        }

        private static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;

        // --- Persistence (DioramaSaveState) ---

        private void SaveState()
        {
            var s = new DioramaSaveState.SavePayload
            {
                currentDiorama = (int)_currentId,
                equippedOutfit = (int)_equippedOutfit,
                selectedHero = (int)_selectedHero,
                openedChests = new List<string>(_openedChests),
                collectedRoses = new List<string>(_collectedRoses),
                pluckedPatches = new List<string>(_pluckedPatches),
                timeOfDay = (int)_timeOfDay,
                lang = _audio != null ? (int)_audio.Language : 0,
                muted = _audio != null && _audio.Muted,
                freeRoam = _freeRoam,
            };
            foreach (var o in _unlockedOutfits) s.unlockedOutfits.Add((int)o);
            foreach (var d in _completedDioramas) s.completedDioramas.Add((int)d);
            DioramaSaveState.Save(s);
        }

        private void LoadState()
        {
            var s = DioramaSaveState.Load();
            if (s == null) return;
            _currentId = (DioramaId)Mathf.Clamp(s.currentDiorama, 0, 2);
            _unlockedOutfits.Clear();
            if (s.unlockedOutfits != null && s.unlockedOutfits.Count > 0)
                foreach (var o in s.unlockedOutfits) _unlockedOutfits.Add((OutfitId)o);
            else
                _unlockedOutfits.Add(OutfitId.starter);
            _equippedOutfit = (OutfitId)s.equippedOutfit;
            _selectedHero = (HeroId)Mathf.Clamp(s.selectedHero, 0, 1);
            if (s.openedChests != null) foreach (var c in s.openedChests) _openedChests.Add(c);
            if (s.collectedRoses != null) foreach (var r in s.collectedRoses) _collectedRoses.Add(r);
            if (s.pluckedPatches != null) foreach (var p in s.pluckedPatches) _pluckedPatches.Add(p);
            if (s.completedDioramas != null) foreach (var d in s.completedDioramas) _completedDioramas.Add((DioramaId)d);
            _timeOfDay = (TimeOfDay)Mathf.Clamp(s.timeOfDay, 0, 2);
            _freeRoam = s.freeRoam;
            if (_audio != null)
            {
                _audio.SetLanguage((VoiceLang)Mathf.Clamp(s.lang, 0, 2));
                _audio.SetMuted(s.muted);
            }
        }

        private void UpdateWaterAndWaterfalls(float dt, float tNow)
        {
            if (_tileMats.TryGetValue(TileKind.Water, out var wMat) && wMat != null)
            {
                Vector2 off = new Vector2(Mathf.Repeat(tNow * 0.34f, 1f), Mathf.Repeat(tNow * 0.22f, 1f));
                if (wMat.HasProperty("_BaseMap")) wMat.SetTextureOffset("_BaseMap", off);
                wMat.mainTextureOffset = off;
            }
            if (_waterShimmerMat != null)
            {
                Vector2 sOff = new Vector2(Mathf.Repeat(-tNow * 0.28f, 1f), Mathf.Repeat(tNow * 0.38f, 1f));
                if (_waterShimmerMat.HasProperty("_BaseMap")) _waterShimmerMat.SetTextureOffset("_BaseMap", sOff);
                _waterShimmerMat.mainTextureOffset = sOff;
            }
            if (_waterfallSheetMat != null && _waterfallSheetMat.HasProperty("_SimTime"))
                _waterfallSheetMat.SetFloat("_SimTime", tNow);
            foreach (var rMat in _waterfallRunMats)
                if (rMat != null && rMat.HasProperty("_SimTime"))
                    rMat.SetFloat("_SimTime", tNow);

            foreach (var d in _drops)
            {
                if (d.tr == null) continue;
                d.t = Mathf.Repeat(d.t + dt * d.speed, 1f);
                float y = Mathf.Lerp(d.topY, d.botY, d.t);
                float curve = 1f - Mathf.Pow(1f - d.t, 2.2f);
                float ox = (d.face == RampDir.N || d.face == RampDir.S) ? d.off : d.outX * curve;
                float oz = (d.face == RampDir.E || d.face == RampDir.W) ? d.off : d.outZ * curve;
                d.tr.localPosition = new Vector3(d.bx + ox, y, d.bz + oz);
            }

            Quaternion camRot = _mainCam != null ? _mainCam.transform.rotation : Quaternion.identity;
            foreach (var sp in _splashes)
            {
                if (sp.tr == null || sp.mat == null) continue;
                sp.t = Mathf.Repeat(sp.t + dt * sp.speed, 1f);
                if (sp.isRing)
                {
                    float sc = Mathf.Lerp(0.45f, sp.maxScale, sp.t);
                    sp.tr.localScale = new Vector3(sc, sc, 1f);
                    Color c = sp.tint;
                    c.a = sp.baseAlpha * Mathf.Sin(sp.t * Mathf.PI);
                    if (sp.mat.HasProperty("_BaseColor")) sp.mat.SetColor("_BaseColor", c);
                }
                else
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(sp.t * Mathf.PI * 2f);
                    float sc = sp.maxScale * Mathf.Lerp(0.84f, 1.14f, pulse);
                    sp.tr.localScale = new Vector3(sc * 1.18f, sc * 0.82f, sc * 1.05f);
                    sp.tr.localPosition = sp.basePos + new Vector3(sp.driftX * pulse, sp.riseH * pulse + Mathf.Sin(tNow * 2.1f + sp.phase) * 0.03f, sp.driftZ * pulse);
                }
            }
        }

        private void OnDestroy()
        {
            SafeDestroy(_skyMorningTex);
            SafeDestroy(_skySunsetTex);
            SafeDestroy(_skyStarlightTex);
            SafeDestroy(_moonGlowTex);
            SafeDestroy(_moonFaceTex);
            SafeDestroy(_starSparkleTex);
            SafeDestroy(_waterBaseTex);
            SafeDestroy(_waterShimmerTex);
            SafeDestroy(_waterfallCascadeTex);
            SafeDestroy(_waterfallFoamTex);
            SafeDestroy(_splashRingTex);
            SafeDestroy(_mistPuffTex);
            SafeDestroy(_waterSideTex);
            ClearMaterialBucket(_worldMaterials);
            ClearMaterialBucket(_heroMaterials);
            ClearMaterialBucket(_sharedMaterials);
            _particles?.Dispose();
        }
    }
}

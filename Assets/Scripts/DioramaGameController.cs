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
        private Material _waterfallDropMat;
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

        // Runtime lookups
        private class SlideRt { public SlideBlockData def; public GameObject go; public float t, targetT; public Renderer glow; public float hintTimer; }
        private class ElevRt  { public ElevatorData def; public GameObject platform; public Transform wheelHub; public float t, targetT, spinTimer, hintTimer; }
        private class BridgeRt { public BridgeData def; public List<GameObject> slats = new List<GameObject>(); public Transform wheelHub; public float t, targetT, spinTimer, hintTimer; }
        private class ChestRt { public ChestData def; public GameObject go; public Transform lidTr; public Quaternion lidBaseRot = Quaternion.identity; public float lidAngle, targetLidAngle; public GameObject halo; public GameObject crown; public float crownBaseY; }
        private class CreatureRt { public CreatureData def; public Transform visualTr; public Transform wingL, wingR, tail; public Quaternion wingLBase, wingRBase, tailBase; public float baseY, phase, reactTimer; }
        private class PropRt { public PropData def; public Transform tr; public Transform swingSeat; public Quaternion seatBaseRot = Quaternion.identity; public float shakeTimer; }
        private class BubbleRt { public Transform tr; public float x, y, z, speedY, phase; }
        private class DropRt { public Transform tr; public float bx, bz, topY, botY, t, speed, off; public RampDir face; }
        private class ParticleRt { public Transform tr; public Renderer rend; public Vector3 vel; public float age, life, baseScale, gravity, spin; public Color color; }
        private class CloudRt { public Transform tr; public float angle, radius, y, speed, phase; }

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
        private GameObject _skyBackdrop;
        private Renderer _skyBackdropRend;
        private Material _skyMorningMat;
        private Material _skySunsetMat;
        private Material _skyStarlightMat;
        private Texture2D _skyMorningTex;
        private Texture2D _skySunsetTex;
        private Texture2D _skyStarlightTex;
        private Vector3 _castleWorldPos;
        private readonly List<BubbleRt> _bubbles = new List<BubbleRt>();
        private readonly List<DropRt> _drops = new List<DropRt>();
        private readonly List<ParticleRt> _particles = new List<ParticleRt>();
        private readonly List<CloudRt> _clouds = new List<CloudRt>();
        private readonly List<Renderer> _starRends = new List<Renderer>();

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
        private float _px, _pz, _pElev = 1f, _pDirX, _pDirZ = 1f, _walkPhase, _twirlTimer;
        private bool _pMoving;
        private readonly List<Vector2Int> _path = new List<Vector2Int>();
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
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;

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

            foreach (TileKind kind in Enum.GetValues(typeof(TileKind)))
            {
                if (kind == TileKind.Void) continue;
                var tex = Palette.MakeSquareTileTexture(kind);
                Material mat;
                if (kind == TileKind.Water)
                {
                    mat = CloneTransparentUnlit(tex, Palette.PureWhite, 0.9f, _sharedMaterials);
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

            _waterfallSheetMat = CloneTransparentUnlit(null, Palette.WaterLight, 0.72f, _sharedMaterials);
            _waterfallDropMat  = CloneTransparentUnlit(null, Palette.WaterFoam, 0.9f, _sharedMaterials);
            _bubbleMat         = CloneTransparentUnlit(Palette.MakeBubbleTexture(), Palette.PureWhite, 0.44f, _sharedMaterials);
            _shadowTex         = Palette.MakeShadowTexture();
            _shadowMat         = CloneTransparentUnlit(_shadowTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyMat            = RenderSettings.skybox;

            // Rich 3-stop gradient sky backdrops for vivid figure-ground separation in Morning, Sunset & Starlight!
            _skyMorningTex   = MakeSkyGradientTex(Palette.Hex("#5BB4F0"), Palette.Hex("#9AD4FA"), Palette.Hex("#E3F4FF"));
            _skySunsetTex    = MakeSkyGradientTex(Palette.Hex("#2B2F70"), Palette.Hex("#A86488"), Palette.Hex("#FFBA6A"));
            _skyStarlightTex = MakeSkyGradientTex(Palette.Hex("#1D2158"), Palette.Hex("#383F8C"), Palette.Hex("#6462A8"));
            _skyMorningMat   = CloneTransparentUnlit(_skyMorningTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skySunsetMat    = CloneTransparentUnlit(_skySunsetTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyStarlightMat = CloneTransparentUnlit(_skyStarlightTex, Palette.PureWhite, 1f, _sharedMaterials);
            _skyBackdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _skyBackdrop.name = "SkyGradientBackdrop";
            SafeDestroy(_skyBackdrop.GetComponent<Collider>());
            _skyBackdrop.transform.SetParent(_islandRoot, false);
            _skyBackdrop.transform.localScale = new Vector3(140f, 90f, 1f);
            _skyBackdropRend = _skyBackdrop.GetComponent<Renderer>();
            _skyBackdropRend.sharedMaterial = _skyMorningMat;
            PositionSkyBackdrop();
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
            for (int i = 0; i < 8; i++)
            {
                var g = new GameObject("Cloud_" + i);
                g.transform.SetParent(_cloudRoot, false);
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
                    s.GetComponent<Renderer>().sharedMaterial = _cloudMat;
                    var hp = s.AddComponent<HitProxy>();
                    hp.info = new HitInfo { kind = HitKind.Cloud, id = "cloud_" + i };
                }

                float angle = (i / 8f) * Mathf.PI * 2f;
                float radius = 12.5f + (i % 3) * 3.0f;
                float y = -1.2f + (i % 4) * 1.4f;
                g.transform.localScale = Vector3.one * (0.85f + (i % 3) * 0.2f);
                g.transform.position = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                _clouds.Add(new CloudRt { tr = g.transform, angle = angle, radius = radius, y = y, speed = 0.018f + (i % 3) * 0.006f, phase = i * 1.3f });
            }
        }

        private void BuildStarfield()
        {
            var starMat = CloneTransparentUnlit(null, Palette.Hex("#FFF3C4"), 0f, _sharedMaterials);
            for (int i = 0; i < 120; i++)
            {
                var st = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                st.name = "Star_" + i;
                SafeDestroy(st.GetComponent<Collider>());
                st.transform.SetParent(_starRoot, false);
                float r = 28f + UnityEngine.Random.Range(0f, 16f);
                float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float yDir = UnityEngine.Random.Range(-0.55f, 0.65f);
                float horiz = Mathf.Sqrt(Mathf.Max(0.05f, 1f - yDir * yDir));
                st.transform.position = new Vector3(
                    Mathf.Cos(theta) * horiz * r,
                    yDir * r + 2.0f,
                    Mathf.Sin(theta) * horiz * r
                );
                st.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.11f, 0.44f);
                var rend = st.GetComponent<Renderer>();
                rend.sharedMaterial = starMat;
                _starRends.Add(rend);
            }

            // Cool pale-blue back-edge moonlight rim lights separating dark roofs WITHOUT washing out the front!
            var rimGo = new GameObject("MoonRimLight");
            rimGo.transform.SetParent(_starRoot, false);
            rimGo.transform.rotation = Quaternion.Euler(14f, 158f, 0f);
            _moonRimLight = rimGo.AddComponent<Light>();
            _moonRimLight.type = LightType.Directional;
            _moonRimLight.color = Palette.Hex("#B8D0FF");
            _moonRimLight.intensity = 0.95f;
            _moonRimLight.shadows = LightShadows.None;
            _moonRimLight.enabled = false;

            var rimLeftGo = new GameObject("MoonRimLeftLight");
            rimLeftGo.transform.SetParent(_starRoot, false);
            rimLeftGo.transform.rotation = Quaternion.Euler(14f, -148f, 0f);
            _moonRimLeftLight = rimLeftGo.AddComponent<Light>();
            _moonRimLeftLight.type = LightType.Directional;
            _moonRimLeftLight.color = Palette.Hex("#84A2EC");
            _moonRimLeftLight.intensity = 0.52f;
            _moonRimLeftLight.shadows = LightShadows.None;
            _moonRimLeftLight.enabled = false;

            // Cozy storybook glowing Moon with smooth radial-gradient halo quad (NO hard bullseye ring!)
            _moonGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _moonGo.name = "StarlightMoon";
            SafeDestroy(_moonGo.GetComponent<Collider>());
            _moonGo.transform.SetParent(_starRoot, false);
            _moonGo.transform.position = new Vector3(-16.5f, 4.8f, -19.5f);
            _moonGo.transform.localScale = Vector3.one * 2.9f;
            _moonGo.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, Palette.Hex("#FFF3C2"), 0.98f, _sharedMaterials);

            _moonGlowTex = MakeMoonGlowTex(128);
            _moonHaloGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _moonHaloGo.name = "StarlightMoonHalo";
            SafeDestroy(_moonHaloGo.GetComponent<Collider>());
            _moonHaloGo.transform.SetParent(_starRoot, false);
            _moonHaloGo.transform.position = new Vector3(-16.5f, 4.8f, -19.5f);
            _moonHaloGo.transform.localScale = Vector3.one * 10.5f;
            _moonHaloGo.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(_moonGlowTex, Palette.PureWhite, 1f, _sharedMaterials);
            _moonGo.SetActive(false);
            _moonHaloGo.SetActive(false);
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

        public void ResetProgress()
        {
            _unlockedOutfits.Clear();
            _unlockedOutfits.Add(OutfitId.starter);
            _equippedOutfit = OutfitId.starter;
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

            foreach (var b in _bubbles) if (b.tr != null) SafeDestroy(b.tr.gameObject);
            _bubbles.Clear();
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
        }

        private void BuildDiorama(DioramaId id)
        {
            ClearWorld();
            _data = DioramaLevels.Create(id);
            foreach (var c in _data.chests) c.opened = _openedChests.Contains(c.id);
            foreach (var r in _data.roses) r.collected = _collectedRoses.Contains(r.id);
            foreach (var p in _data.pluckPatches) p.plucked = _pluckedPatches.Contains(p.id);

            // Tapered floating pastel stone plinth underneath (Cylinder height=2 -> top at y=0.00)
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            SafeDestroy(plinth.GetComponent<Collider>());
            plinth.transform.SetParent(_worldRoot, false);
            plinth.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            float pr = _data.size * 0.72f;
            plinth.transform.localScale = new Vector3(pr, 0.45f, pr);
            plinth.GetComponent<Renderer>().sharedMaterial = _plinthMat;

            // Terrain columns & 3-step marble stairs
            for (int z = 0; z < _data.size; z++)
            {
                for (int x = 0; x < _data.size; x++)
                {
                    var cell = _data.cells[z, x];
                    if (cell.tile == TileKind.Void || cell.elev <= 0) continue;

                    float colH = cell.elev * StepH;
                    Vector3 wp = GridToWorld(x, z, cell.elev);

                    var col = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    SafeDestroy(col.GetComponent<Collider>());
                    col.transform.SetParent(_worldRoot, false);
                    col.transform.localPosition = new Vector3(wp.x, colH * 0.5f - 0.06f, wp.z);
                    col.transform.localScale = new Vector3(0.985f, colH, 0.985f);
                    col.GetComponent<Renderer>().sharedMaterial = (x + z) % 2 == 0 ? _cliffMat : _cliffAccentMat;

                    var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cap.transform.SetParent(_worldRoot, false);
                    cap.transform.localPosition = new Vector3(wp.x, wp.y - 0.07f, wp.z);
                    cap.transform.localScale = new Vector3(1.035f, 0.14f, 1.035f);
                    cap.GetComponent<Renderer>().sharedMaterial = _tileMats[cell.tile];
                    var hp = cap.AddComponent<HitProxy>();
                    hp.info = new HitInfo { kind = cell.tile == TileKind.Water ? HitKind.Water : HitKind.Tile, x = x, z = z, elev = cell.elev };

                    if (cell.ramp != RampDir.None)
                        BuildStaircase(wp, x, z, cell.elev, cell.ramp);
                }
            }

            // Waterfalls
            foreach (var wf in _data.waterfalls) BuildWaterfall(wf);

            // Captain Toad Toys
            foreach (var sb in _data.slideBlocks) BuildSlideBlock(sb);
            foreach (var el in _data.elevators) BuildElevator(el);
            foreach (var br in _data.bridges) BuildBridge(br);
            foreach (var pl in _data.pluckPatches) if (!pl.plucked) BuildPluckRibbon(pl);

            // Roses, Chests, Creatures, Props, 3D Pink Castle
            foreach (var r in _data.roses) if (!r.collected) BuildRose(r);
            foreach (var c in _data.chests) BuildChest(c);
            foreach (var cr in _data.creatures) BuildCreature(cr);
            foreach (var prp in _data.props) BuildProp(prp);
            if (_data.castle != null) Build3DPinkCastle(_data.castle);

            // Soap Bubbles
            for (int i = 0; i < 10; i++) SpawnBubble();

            // Place Ansunet & Hobbi at spawn
            int spElev = _data.cells[_data.spawn.y, _data.spawn.x].elev;
            _px = _data.spawn.x;
            _pz = _data.spawn.y;
            _pElev = spElev;
            _path.Clear();
            _pendingAction = null;
            _ridingElevId = null;
            _ridingSlideId = null;

            _hx = Mathf.Max(0f, _px - 0.55f);
            _hz = Mathf.Min(_data.size - 1, _pz + 0.5f);
            _hElev = spElev;

            _camRig.SetFramingForDiorama(id);
            UpdateCharacters(0f);
            ApplyTimeOfDay(false);
        }

        private void BuildStaircase(Vector3 wp, int x, int z, int elev, RampDir dir)
        {
            var g = new GameObject("Stairs");
            g.transform.SetParent(_worldRoot, false);
            g.transform.localPosition = wp;
            for (int s = 0; s < 3; s++)
            {
                float sh = ((s + 1) / 3f) * StepH;
                var tread = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tread.transform.SetParent(g.transform, false);
                tread.transform.localPosition = new Vector3(0f, sh * 0.5f - 0.01f, 0.33f - s * 0.33f);
                tread.transform.localScale = new Vector3(0.86f, sh, 0.34f);
                tread.GetComponent<Renderer>().sharedMaterial = _stepMat;
                var hp = tread.AddComponent<HitProxy>();
                hp.info = new HitInfo { kind = HitKind.Tile, x = x, z = z, elev = elev };
            }
            if (dir == RampDir.S) g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            else if (dir == RampDir.E) g.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            else if (dir == RampDir.W) g.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        private void BuildWaterfall(WaterfallData wf)
        {
            Vector3 wp = GridToWorld(wf.x, wf.z, wf.topElev);
            float dropH = wf.topElev * StepH + 1.1f;
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SafeDestroy(sheet.GetComponent<Collider>());
            sheet.transform.SetParent(_worldRoot, false);
            float fx = wp.x, fz = wp.z;
            if (wf.face == RampDir.E) { fx += 0.52f; sheet.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); }
            else if (wf.face == RampDir.W) { fx -= 0.52f; sheet.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); }
            else if (wf.face == RampDir.S) { fz += 0.52f; sheet.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            else { fz -= 0.52f; }
            sheet.transform.localPosition = new Vector3(fx, wp.y - dropH * 0.5f - 0.02f, fz);
            sheet.transform.localScale = new Vector3(0.88f, dropH, 1f);
            sheet.GetComponent<Renderer>().sharedMaterial = _waterfallSheetMat;

            for (int i = 0; i < 5; i++)
            {
                var dm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SafeDestroy(dm.GetComponent<Collider>());
                dm.transform.SetParent(_worldRoot, false);
                dm.transform.localScale = Vector3.one * 0.14f;
                dm.GetComponent<Renderer>().sharedMaterial = _waterfallDropMat;
                _drops.Add(new DropRt
                {
                    tr = dm.transform, bx = fx, bz = fz, topY = wp.y, botY = wp.y - dropH,
                    t = i / 5f, speed = 0.55f + UnityEngine.Random.Range(0f, 0.25f),
                    off = UnityEngine.Random.Range(-0.32f, 0.32f), face = wf.face,
                });
            }
        }

        private void BuildSlideBlock(SlideBlockData sb)
        {
            var g = new GameObject("SlideBlock_" + sb.id);
            g.transform.SetParent(_worldRoot, false);
            var hit = new HitInfo { kind = HitKind.SlideBlock, id = sb.id };

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(g.transform, false);
            body.transform.localPosition = new Vector3(0f, -StepH * 0.46f, 0f);
            body.transform.localScale = new Vector3(0.98f, StepH * 0.92f, 0.98f);
            body.GetComponent<Renderer>().sharedMaterial = CloneLit(_cliffMat, sb.color, 0.45f);
            body.AddComponent<HitProxy>().info = hit;

            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.transform.SetParent(g.transform, false);
            trim.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            trim.transform.localScale = new Vector3(1.04f, 0.14f, 1.04f);
            trim.GetComponent<Renderer>().sharedMaterial = _cloudMat;
            trim.AddComponent<HitProxy>().info = hit;

            var badge = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            badge.transform.SetParent(g.transform, false);
            badge.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            badge.transform.localScale = new Vector3(0.46f, 0.04f, 0.46f);
            badge.GetComponent<Renderer>().sharedMaterial = _goldMat;
            badge.AddComponent<HitProxy>().info = hit;

            int cx = sb.extended ? sb.bx : sb.ax;
            int cz = sb.extended ? sb.bz : sb.az;
            g.transform.localPosition = GridToWorld(cx, cz, sb.elev);
            _slides[sb.id] = new SlideRt { def = sb, go = g, t = sb.extended ? 1f : 0f, targetT = sb.extended ? 1f : 0f, glow = badge.GetComponent<Renderer>() };
        }

        private void BuildElevator(ElevatorData el)
        {
            var plat = new GameObject("Elevator_" + el.id);
            plat.transform.SetParent(_worldRoot, false);
            var hit = new HitInfo { kind = HitKind.Elevator, id = el.id };

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(plat.transform, false);
            disc.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            disc.transform.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            disc.GetComponent<Renderer>().sharedMaterial = CloneLit(_cliffMat, Palette.FlowerPink, 0.4f);
            disc.AddComponent<HitProxy>().info = hit;

            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SafeDestroy(p.GetComponent<Collider>());
                p.transform.SetParent(plat.transform, false);
                p.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.46f, -0.04f, Mathf.Sin(a) * 0.46f);
                p.transform.localScale = new Vector3(0.32f, 0.14f, 0.32f);
                p.GetComponent<Renderer>().sharedMaterial = _stepMat;
            }

            plat.transform.localPosition = GridToWorld(el.x, el.z, el.currentUp ? el.highElev : el.lowElev);

            // Guide crystal pillar
            float trackH = (el.highElev - el.lowElev + 1.2f) * StepH;
            var track = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            SafeDestroy(track.GetComponent<Collider>());
            track.transform.SetParent(_worldRoot, false);
            var tb = GridToWorld(el.x, el.z, el.lowElev);
            track.transform.localPosition = new Vector3(tb.x, tb.y + trackH * 0.5f - StepH * 0.8f, tb.z);
            track.transform.localScale = new Vector3(0.18f, trackH * 0.5f, 0.18f);
            track.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, Palette.StepMarble, 0.55f, _worldMaterials);

            var hub = BuildFlowerWheel(el.wheelX, el.wheelZ, el.wheelElev, new HitInfo { kind = HitKind.ElevWheel, id = el.id });
            _elevs[el.id] = new ElevRt { def = el, platform = plat, wheelHub = hub, t = el.currentUp ? 1f : 0f, targetT = el.currentUp ? 1f : 0f };
        }

        private void BuildBridge(BridgeData br)
        {
            var rt = new BridgeRt { def = br, t = br.open ? 1f : 0f, targetT = br.open ? 1f : 0f };
            foreach (var tile in br.tiles)
            {
                Vector3 wp = GridToWorld(tile.x, tile.y, tile.z);
                for (int i = 0; i < 6; i++)
                {
                    var slat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slat.transform.SetParent(_worldRoot, false);
                    slat.transform.localPosition = new Vector3(wp.x, wp.y - 0.06f, wp.z - 0.4f + i * 0.16f);
                    slat.transform.localScale = br.open ? new Vector3(0.96f, 0.12f, 0.16f) : Vector3.one * 0.01f;
                    slat.SetActive(br.open);
                    slat.GetComponent<Renderer>().sharedMaterial = CloneLit(_cliffMat, Palette.Rainbow[i % Palette.Rainbow.Length], 0.5f, Palette.Rainbow[i % Palette.Rainbow.Length], 0.25f);
                    slat.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Tile, x = tile.x, z = tile.y, elev = tile.z };
                    rt.slats.Add(slat);
                }
            }
            rt.wheelHub = BuildFlowerWheel(br.wheelX, br.wheelZ, br.wheelElev, new HitInfo { kind = HitKind.BridgeWheel, id = br.id });
            _bridges[br.id] = rt;
        }

        private Transform BuildFlowerWheel(int x, int z, int elev, HitInfo hit)
        {
            var g = new GameObject("Wheel_" + hit.id);
            g.transform.SetParent(_worldRoot, false);
            g.transform.localPosition = GridToWorld(x, z, elev);

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.transform.SetParent(g.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            post.transform.localScale = new Vector3(0.18f, 0.36f, 0.18f);
            post.GetComponent<Renderer>().sharedMaterial = _goldMat;
            post.AddComponent<HitProxy>().info = hit;

            var hub = new GameObject("Hub").transform;
            hub.SetParent(g.transform, false);
            hub.localPosition = new Vector3(0f, 0.74f, 0f);
            var center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            center.transform.SetParent(hub, false);
            center.transform.localScale = Vector3.one * 0.26f;
            center.GetComponent<Renderer>().sharedMaterial = _goldMat;
            center.AddComponent<HitProxy>().info = hit;

            var petalMat = CloneLit(_cliffMat, Palette.FlowerPink, 0.45f, Palette.RibbonGlow, 0.25f);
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

        private void BuildPluckRibbon(PluckData pl)
        {
            var g = new GameObject("Pluck_" + pl.id);
            g.transform.SetParent(_worldRoot, false);
            g.transform.localPosition = GridToWorld(pl.x, pl.z, pl.elev);
            var hit = new HitInfo { kind = HitKind.Pluck, id = pl.id };

            var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SafeDestroy(mound.GetComponent<Collider>());
            mound.transform.SetParent(g.transform, false);
            mound.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            mound.transform.localScale = new Vector3(0.46f, 0.22f, 0.46f);
            mound.GetComponent<Renderer>().sharedMaterial = CloneLit(_cliffMat, Palette.SoilMound, 0.1f);

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.transform.SetParent(g.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            stem.transform.localScale = new Vector3(0.10f, 0.14f, 0.10f);
            stem.GetComponent<Renderer>().sharedMaterial = CloneLit(_cliffMat, Palette.StemGreen, 0.2f);
            stem.AddComponent<HitProxy>().info = hit;

            var bowMat = CloneLit(_cliffMat, Palette.RibbonPink, 0.4f, Palette.RibbonGlow, 0.28f);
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
            gem.GetComponent<Renderer>().sharedMaterial = _goldMat;
            gem.AddComponent<HitProxy>().info = hit;

            _plucks[pl.id] = g;
        }

        private void BuildRose(RoseData r)
        {
            var g = new GameObject("Rose_" + r.id);
            g.transform.SetParent(_worldRoot, false);
            g.transform.localPosition = GridToWorld(r.x, r.z, r.elev) + Vector3.up * 0.14f;
            var col = g.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.30f, 0f);
            col.radius = 0.38f;
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Rose, id = r.id, x = r.x, z = r.z };

            var prefab = LoadModelPrefab("rose_3d");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, g.transform, false);
                inst.transform.localScale = Vector3.one * 0.92f;
                NormalizeModelMaterials(inst);
            }
            _roses[r.id] = g;
        }

        private void BuildChest(ChestData c)
        {
            float s = c.isCrownFinale ? 1.22f : 1.0f;
            var g = new GameObject("Chest_" + c.id);
            g.transform.SetParent(_worldRoot, false);
            Vector3 wp = GridToWorld(c.x, c.z, c.elev);
            g.transform.localPosition = wp;
            var col = g.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f * s, 0f);
            col.size = new Vector3(0.84f * s, 0.72f * s, 0.62f * s);
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Chest, id = c.id, x = c.x, z = c.z };

            Transform lidTr = null;
            Quaternion lidBaseRot = Quaternion.identity;
            var prefab = LoadModelPrefab("chest_3d");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, g.transform, false);
                inst.transform.localScale = inst.transform.localScale * s;
                NormalizeModelMaterials(inst);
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
                SafeDestroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(_worldRoot, false);
                halo.transform.localPosition = wp + Vector3.up * 0.03f;
                halo.transform.localScale = new Vector3(0.92f, 0.015f, 0.92f);
                halo.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, c.isCrownFinale ? Palette.GoldAccent : Palette.FlowerPink, 0.55f, _worldMaterials);

                if (c.isCrownFinale)
                {
                    crown = CreateShapeGO("CrownGem", MeshHelper.Octahedron());
                    crown.transform.SetParent(_worldRoot, false);
                    crown.transform.localPosition = wp + Vector3.up * 0.96f;
                    crown.transform.localScale = Vector3.one * 0.24f;
                    crown.GetComponent<Renderer>().sharedMaterial = _goldMat;
                }
            }
            float startAng = c.opened ? -105f : 0f;
            _chests[c.id] = new ChestRt { def = c, go = g, lidTr = lidTr, lidBaseRot = lidBaseRot, lidAngle = startAng, targetLidAngle = startAng, halo = halo, crown = crown, crownBaseY = wp.y + 1.48f };
        }

        private void BuildCreature(CreatureData cr)
        {
            var g = new GameObject("Creature_" + cr.id);
            g.transform.SetParent(_worldRoot, false);
            g.transform.localPosition = GridToWorld(cr.x, cr.z, cr.elev);
            AddContactShadow(g.transform, 0.65f * cr.scale);

            var col = g.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.45f * cr.scale, 0f);
            col.radius = 0.48f * cr.scale;
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Creature, id = cr.id, x = Mathf.RoundToInt(cr.x), z = Mathf.RoundToInt(cr.z), voiceKey = cr.voiceKey };

            Transform visualTr = g.transform;
            Transform wingL = null, wingR = null, tail = null;
            Quaternion wingLBase = Quaternion.identity, wingRBase = Quaternion.identity, tailBase = Quaternion.identity;
            float baseY = cr.isFairy ? 0.55f : 0f;

            var prefab = LoadModelPrefab("creature_" + cr.sprite);
            if (prefab != null)
            {
                var pivot = new GameObject("CreaturePivot");
                pivot.transform.SetParent(g.transform, false);
                pivot.transform.localPosition = new Vector3(0f, baseY, 0f);
                pivot.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                var inst = Instantiate(prefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * cr.scale;
                NormalizeModelMaterials(inst);
                visualTr = pivot.transform;
                wingL = FindChildDeep(inst.transform, "WingL");
                wingR = FindChildDeep(inst.transform, "WingR");
                tail  = FindChildDeep(inst.transform, "Tail");
                if (wingL != null) wingLBase = wingL.localRotation;
                if (wingR != null) wingRBase = wingR.localRotation;
                if (tail != null) tailBase = tail.localRotation;
            }
            _creatures[cr.id] = new CreatureRt { def = cr, visualTr = visualTr, wingL = wingL, wingR = wingR, tail = tail, wingLBase = wingLBase, wingRBase = wingRBase, tailBase = tailBase, baseY = baseY, phase = UnityEngine.Random.Range(0f, 6.28f) };
        }

        private void BuildProp(PropData p)
        {
            var g = new GameObject("Prop_" + p.id);
            g.transform.SetParent(_worldRoot, false);
            Vector3 wp = GridToWorld(p.x, p.z, p.elev);
            g.transform.localPosition = wp;

            var col = g.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.65f * p.scale, 0f);
            col.radius = 0.45f * p.scale;
            col.height = 1.3f * p.scale;
            g.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Prop, id = p.id, propKind = p.kind, x = Mathf.RoundToInt(p.x), z = Mathf.RoundToInt(p.z), elev = p.elev };

            Transform swingSeat = null;
            Quaternion seatBaseRot = Quaternion.identity;
            var prefab = LoadModelPrefab("prop_" + p.kind);
            if (prefab != null)
            {
                var pivot = new GameObject("PropPivot");
                pivot.transform.SetParent(g.transform, false);
                var inst = Instantiate(prefab, pivot.transform, false);
                inst.transform.localScale = inst.transform.localScale * p.scale;
                NormalizeModelMaterials(inst);
                if (p.kind == "magic_swing")
                {
                    swingSeat = FindChildDeep(inst.transform, "Seat");
                    if (swingSeat != null) seatBaseRot = swingSeat.localRotation;
                }
            }
            _props[p.id] = new PropRt { def = p, tr = g.transform, swingSeat = swingSeat, seatBaseRot = seatBaseRot };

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
                _lanternLights.Add(light);
            }
        }

        private void Build3DPinkCastle(CastleData cfg)
        {
            var castle = new GameObject("FairytalePinkCastle3D");
            castle.transform.SetParent(_worldRoot, false);
            castle.transform.localPosition = GridToWorld(cfg.x, cfg.z, cfg.elev);
            _castleWorldPos = castle.transform.position;

            var castlePrefab = LoadModelPrefab("castle_3d");
            if (castlePrefab != null)
            {
                // Wrap FBX root in a Pivot child to avoid -90 deg X tip-over issues
                var pivot = new GameObject("CastlePivot");
                pivot.transform.SetParent(castle.transform, false);
                var inst = Instantiate(castlePrefab, pivot.transform, false);
                inst.name = "Castle3DVisual";
                NormalizeModelMaterials(inst);

                // Track sapphire-to-amber window panes & rosewood golden royal door for dynamic ToD glow
                foreach (var rend in inst.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in rend.sharedMaterials)
                    {
                        if (m == null) continue;
                        if ((m.name.Contains("castle_glass_tex") || m.name.Contains("CastleWindowGlass") || m.name.Contains("CastleWindowGlow")) && !_castleWindowMats.Contains(m))
                            _castleWindowMats.Add(m);
                        else if (m.name.Contains("castle_door_tex") && !_castleDoorMats.Contains(m))
                            _castleDoorMats.Add(m);
                        else if ((m.name.Contains("CastleFlagPink") || m.name.Contains("castle_flag_tex")) && !_castleFlagMats.Contains(m))
                            _castleFlagMats.Add(m);
                        else if (m.name.Contains("castle_clock_tex") && !_castleClockMats.Contains(m))
                            _castleClockMats.Add(m);
                    }
                }

                // Reparent each Flag_* mesh under a vertical-Y-aligned FlagPivot so pennants wave cleanly around the flagpole axis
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
                    _castleFlags.Add(fp.transform);
                }

                // Dedicated invisible trigger collider tightly covering ONLY the sculpted arched golden doorway
                var gateHit = new GameObject("CastleGateTrigger");
                gateHit.transform.SetParent(castle.transform, false);
                gateHit.transform.localPosition = new Vector3(0f, 0.60f, 0.88f);
                var box = gateHit.AddComponent<BoxCollider>();
                box.size = new Vector3(0.86f, 1.18f, 0.48f);
                gateHit.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.CastleGate, x = Mathf.RoundToInt(cfg.gateX), z = Mathf.RoundToInt(cfg.gateZ) };

                // Twin warm amber entrance lantern point lights casting cozy glow pools onto door & arch!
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
                    _castleLanternLights.Add(ll);
                }

                // Gentle low-step bounce light (never blows out the burgundy door!)
                var fbxGateLight = new GameObject("GateLight");
                fbxGateLight.transform.SetParent(castle.transform, false);
                fbxGateLight.transform.localPosition = new Vector3(0f, 0.45f, 1.55f);
                var fbxLight = fbxGateLight.AddComponent<Light>();
                fbxLight.type = LightType.Point;
                fbxLight.color = Palette.Hex("#FFB85C");
                fbxLight.range = 3.2f;
                fbxLight.intensity = 0.20f;
                _castlePortalLight = fbxLight;

                var sLight = new GameObject("SpireGlowLight");
                sLight.transform.SetParent(castle.transform, false);
                sLight.transform.localPosition = new Vector3(0f, 2.85f, 1.38f);
                var sl = sLight.AddComponent<Light>();
                sl.type = LightType.Point;
                sl.color = Palette.Hex("#FFC870");
                sl.range = 4.0f;
                sl.intensity = 0.15f;
                _castleSpireLight = sl;
                return;
            }

            // Fallback primitive castle if FBX is somehow missing
            var wallMat = CloneLit(_cliffMat, Palette.CastleCream, 0.3f);
            var trimMat = CloneLit(_cliffMat, Palette.CastleTrim, 0.35f);
            var roofMat = CloneLit(_cliffMat, Palette.CastleRoof, 0.4f);
            var gateMat = CloneTransparentUnlit(null, Palette.GateGoldGlow, 1f, _worldMaterials);
            var winMat  = CloneTransparentUnlit(null, Palette.WindowWarm, 1f, _worldMaterials);

            // Main Keep
            var keep = GameObject.CreatePrimitive(PrimitiveType.Cube);
            keep.transform.SetParent(castle.transform, false);
            keep.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            keep.transform.localScale = new Vector3(1.9f, 1.85f, 1.35f);
            keep.GetComponent<Renderer>().sharedMaterial = wallMat;

            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(band.GetComponent<Collider>());
            band.transform.SetParent(castle.transform, false);
            band.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            band.transform.localScale = new Vector3(2.0f, 0.16f, 1.45f);
            band.GetComponent<Renderer>().sharedMaterial = trimMat;

            // 4 Corner Turrets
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
                SafeDestroy(ball.GetComponent<Collider>());
                ball.transform.SetParent(castle.transform, false);
                ball.transform.localPosition = new Vector3(c.x, 3.42f, c.y);
                ball.transform.localScale = Vector3.one * 0.18f;
                ball.GetComponent<Renderer>().sharedMaterial = _goldMat;
            }

            // Tall Central Bell Tower + Flag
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
            SafeDestroy(pole.GetComponent<Collider>());
            pole.transform.SetParent(castle.transform, false);
            pole.transform.localPosition = new Vector3(0f, 5.1f, 0f);
            pole.transform.localScale = new Vector3(0.06f, 0.34f, 0.06f);
            pole.GetComponent<Renderer>().sharedMaterial = _goldMat;

            var flag = GameObject.CreatePrimitive(PrimitiveType.Quad);
            SafeDestroy(flag.GetComponent<Collider>());
            flag.transform.SetParent(castle.transform, false);
            flag.transform.localPosition = new Vector3(0.24f, 5.26f, 0f);
            flag.transform.localScale = new Vector3(0.48f, 0.25f, 1f);
            flag.GetComponent<Renderer>().sharedMaterial = CloneTransparentUnlit(null, Palette.CastleFlag, 1f, _worldMaterials);
            _castleFlags.Add(flag.transform);

            // ONLY the glowing Golden Gate opens the Dollhouse (Critical Review fix: no teleport from keep wall!)
            var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.transform.SetParent(castle.transform, false);
            gate.transform.localPosition = new Vector3(0f, 0.45f, 0.72f);
            gate.transform.localScale = new Vector3(0.68f, 0.9f, 0.12f);
            gate.GetComponent<Renderer>().sharedMaterial = gateMat;
            gate.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.CastleGate, x = Mathf.RoundToInt(cfg.gateX), z = Mathf.RoundToInt(cfg.gateZ) };

            // Glowing arched windows
            Vector3[] wins =
            {
                new Vector3(-0.5f, 1.35f, 0.69f), new Vector3(0.5f, 1.35f, 0.69f),
                new Vector3(-0.5f, 1.35f, -0.69f), new Vector3(0.5f, 1.35f, -0.69f),
                new Vector3(0f, 3.05f, 0.48f), new Vector3(0f, 3.05f, -0.48f),
            };
            foreach (var w in wins)
            {
                var wg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SafeDestroy(wg.GetComponent<Collider>());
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
            _lanternLights.Add(l);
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
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Bubble";
            float r = UnityEngine.Random.Range(0.45f, 0.72f);
            q.transform.SetParent(_fxRoot, false);
            q.transform.localScale = Vector3.one * r;
            q.GetComponent<Renderer>().sharedMaterial = _bubbleMat;
            q.AddComponent<HitProxy>().info = new HitInfo { kind = HitKind.Bubble };
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float d = UnityEngine.Random.Range(2.0f, _data.size * 0.52f);
            float y = UnityEngine.Random.Range(0.9f, 4.2f);
            float x = Mathf.Cos(a) * d;
            float z = Mathf.Sin(a) * d;
            q.transform.localPosition = new Vector3(x, y, z);
            _bubbles.Add(new BubbleRt { tr = q.transform, x = x, y = y, z = z, speedY = UnityEngine.Random.Range(0.28f, 0.55f), phase = UnityEngine.Random.Range(0f, 6.28f) });
        }

        private void SpawnBurst(Vector3 pos, int count, Color[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                var p = CreateShapeGO("Particle", MeshHelper.Octahedron());
                p.transform.SetParent(_fxRoot, false);
                p.transform.localPosition = pos;
                Color col = colors[i % colors.Length];
                var mat = CloneTransparentUnlit(null, col, 1f);
                var rend = p.GetComponent<Renderer>();
                rend.sharedMaterial = mat;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.0f, 2.5f);
                _particles.Add(new ParticleRt
                {
                    tr = p.transform, rend = rend,
                    vel = new Vector3(Mathf.Cos(a) * spd, UnityEngine.Random.Range(1.8f, 3.8f), Mathf.Sin(a) * spd),
                    age = 0f, life = UnityEngine.Random.Range(0.65f, 1.15f),
                    baseScale = UnityEngine.Random.Range(0.14f, 0.22f),
                    gravity = 5.2f, spin = UnityEngine.Random.Range(-180f, 180f), color = col,
                });
            }
        }

        // --- Lighting & Time of Day ---

        private Texture2D MakeSkyGradientTex(Color topCol, Color midCol, Color botCol)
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

        private Texture2D MakeMoonGlowTex(int size)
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

        public void PositionSkyBackdrop()
        {
            if (_skyBackdrop == null || _mainCam == null) return;
            _skyBackdrop.transform.position = _mainCam.transform.position + _mainCam.transform.forward * 62f;
            _skyBackdrop.transform.rotation = _mainCam.transform.rotation;
            if (_moonHaloGo != null)
            {
                _moonHaloGo.transform.rotation = _mainCam.transform.rotation;
                // Keep soft halo cleanly right behind the moon sphere from camera view
                Vector3 toCam = (_mainCam.transform.position - _moonGo.transform.position).normalized;
                _moonHaloGo.transform.position = _moonGo.transform.position - toCam * 0.5f;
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
                wandInt = 0f; lanternInt = 0.15f; starAlpha = 0f;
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
                sky = Palette.Hex("#201D52"); fog = Palette.Hex("#292462");
                sunCol = Palette.Hex("#8A9CE8"); sunInt = 0.26f;
                hemiSky = Palette.Hex("#2E346E"); hemiEq = Palette.Hex("#201E4A"); hemiGround = Palette.Hex("#141030");
                wandInt = 0.55f; lanternInt = 0.44f; starAlpha = 1.0f;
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
            }
            if (_wandLight != null) _wandLight.intensity = wandInt;
            foreach (var l in _lanternLights) if (l != null) l.intensity = lanternInt;

            float clInt = _timeOfDay == TimeOfDay.Morning ? 0.08f : (_timeOfDay == TimeOfDay.Sunset ? 0.38f : 0.78f);
            foreach (var l in _castleLanternLights) if (l != null) l.intensity = clInt;

            if (_castlePortalLight != null)
                _castlePortalLight.intensity = _timeOfDay == TimeOfDay.Morning ? 0.12f : (_timeOfDay == TimeOfDay.Sunset ? 0.22f : 0.25f);
            if (_castleSpireLight != null)
                _castleSpireLight.intensity = _timeOfDay == TimeOfDay.Morning ? 0.08f : (_timeOfDay == TimeOfDay.Sunset ? 0.18f : 0.22f);
            if (_moonRimLight != null)
                _moonRimLight.enabled = _timeOfDay == TimeOfDay.Starlight;
            if (_moonRimLeftLight != null)
                _moonRimLeftLight.enabled = _timeOfDay == TimeOfDay.Starlight;

            // Windows: daytime blue diamond-leaded glass -> cozy glowing radial hearth amber at Sunset/Starlight!
            bool isGlassEmissive = _timeOfDay != TimeOfDay.Morning;
            float winEmMul = _timeOfDay == TimeOfDay.Morning ? 0f : (_timeOfDay == TimeOfDay.Sunset ? 0.58f : 2.25f);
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
            float clockEmMul = _timeOfDay == TimeOfDay.Starlight ? 1.15f : (_timeOfDay == TimeOfDay.Sunset ? 0.30f : 0.02f);
            foreach (var m in _castleClockMats)
            {
                if (m == null) continue;
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Palette.Hex("#FFE6A8") * clockEmMul);
            }
            if (_skyBackdropRend != null)
            {
                _skyBackdropRend.sharedMaterial = _timeOfDay == TimeOfDay.Morning ? _skyMorningMat
                    : (_timeOfDay == TimeOfDay.Sunset ? _skySunsetMat : _skyStarlightMat);
            }
            PositionSkyBackdrop();
            bool showMoon = _timeOfDay == TimeOfDay.Starlight;
            if (_moonGo != null) _moonGo.SetActive(showMoon);
            if (_moonHaloGo != null) _moonHaloGo.SetActive(showMoon);
            if (_starRends.Count > 0 && _starRends[0] != null)
            {
                var mat = _starRends[0].sharedMaterial;
                if (mat != null)
                {
                    Color c = Palette.StarTint;
                    c.a = starAlpha;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                }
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

        private bool CanStep(int ax, int az, int bx, int bz)
        {
            var a = SurfaceAt(ax, az);
            var b = SurfaceAt(bx, bz);
            if (!a.HasValue || !b.HasValue) return false;
            if (a.Value.elev == b.Value.elev) return true;

            int dx = bx - ax, dz = bz - az;
            RampDir dir = dz == -1 ? RampDir.N : dz == 1 ? RampDir.S : dx == 1 ? RampDir.E : RampDir.W;
            RampDir opp = dir == RampDir.N ? RampDir.S : dir == RampDir.S ? RampDir.N : dir == RampDir.E ? RampDir.W : RampDir.E;

            if (b.Value.elev == a.Value.elev + 1 && a.Value.ramp == dir) return true;
            if (a.Value.elev == b.Value.elev + 1 && b.Value.ramp == opp) return true;
            return false;
        }

        private List<Vector2Int> FindPath(float sx, float sz, int tx, int tz)
        {
            var start = new Vector2Int(Mathf.RoundToInt(sx), Mathf.RoundToInt(sz));
            var goal = new Vector2Int(tx, tz);
            var empty = new List<Vector2Int>();
            if (start == goal || !SurfaceAt(goal.x, goal.y).HasValue) return empty;

            var q = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int?>();
            q.Enqueue(start);
            parent[start] = null;
            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == goal)
                {
                    var res = new List<Vector2Int>();
                    Vector2Int? cur = goal;
                    while (cur.HasValue && cur.Value != start)
                    {
                        res.Add(cur.Value);
                        cur = parent[cur.Value];
                    }
                    res.Reverse();
                    return res;
                }
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (parent.ContainsKey(n)) continue;
                    if (CanStep(c.x, c.y, n.x, n.y))
                    {
                        parent[n] = c;
                        q.Enqueue(n);
                    }
                }
            }
            return empty;
        }

        private List<Vector2Int> FindNearestReachablePath(float sx, float sz, int tx, int tz)
        {
            var start = new Vector2Int(Mathf.RoundToInt(sx), Mathf.RoundToInt(sz));
            var q = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int?>();
            q.Enqueue(start);
            parent[start] = null;
            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            Vector2Int best = start;
            float bestD = Vector2.Distance(start, new Vector2(tx, tz));

            while (q.Count > 0)
            {
                var c = q.Dequeue();
                float d = Vector2.Distance(c, new Vector2(tx, tz));
                if (d < bestD - 0.001f) { bestD = d; best = c; }
                foreach (var dir in dirs)
                {
                    var n = c + dir;
                    if (parent.ContainsKey(n)) continue;
                    if (CanStep(c.x, c.y, n.x, n.y))
                    {
                        parent[n] = c;
                        q.Enqueue(n);
                    }
                }
            }
            var res = new List<Vector2Int>();
            if (best == start) return res;
            Vector2Int? cur = best;
            while (cur.HasValue && cur.Value != start)
            {
                res.Add(cur.Value);
                cur = parent[cur.Value];
            }
            res.Reverse();
            return res;
        }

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
                                ShowTapRing(last.x, last.y, SurfaceAt(last.x, last.y)?.elev ?? info.elev);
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
                _audio.PlayChime("dress");
                _audio.PlayVoice("dress_found", true);
                if (isNew) OnOutfitUnlocked?.Invoke(c.outfitId.Value);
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
                _audio.PlayVoice("celebrate", false);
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
            int idx = _bubbles.FindIndex(b => b.tr == tr);
            if (idx < 0) return;
            var b = _bubbles[idx];
            Vector3 pos = b.tr.position;
            SafeDestroy(b.tr.gameObject);
            _bubbles.RemoveAt(idx);
            _bubbleStreak = (Time.time - _lastBubblePopTime < 1.8f) ? _bubbleStreak + 1 : 0;
            _lastBubblePopTime = Time.time;
            SpawnBurst(pos, 10, Palette.ParticleWater);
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

            foreach (var d in _drops)
            {
                d.t = Mathf.Repeat(d.t + dt * d.speed, 1f);
                float y = Mathf.Lerp(d.topY, d.botY, d.t);
                float ox = (d.face == RampDir.N || d.face == RampDir.S) ? d.off : 0f;
                float oz = (d.face == RampDir.E || d.face == RampDir.W) ? d.off : 0f;
                d.tr.localPosition = new Vector3(d.bx + ox, y, d.bz + oz);
            }

            PositionSkyBackdrop();
            foreach (var c in _clouds)
            {
                c.angle += dt * c.speed;
                c.tr.position = new Vector3(Mathf.Cos(c.angle) * c.radius, c.y + Mathf.Sin(tNow * 0.7f + c.phase) * 0.2f, Mathf.Sin(c.angle) * c.radius);
            }

            foreach (var b in _bubbles)
            {
                b.y += b.speedY * dt;
                if (b.y > 6.8f) b.y = 0.6f;
                b.tr.localPosition = new Vector3(b.x + Mathf.Sin(tNow * 1.4f + b.phase) * 0.22f, b.y, b.z + Mathf.Cos(tNow * 1.1f + b.phase) * 0.22f);
                FaceCameraY(b.tr);
            }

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

            // Particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    SafeDestroy(p.rend.sharedMaterial);
                    SafeDestroy(p.tr.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                p.tr.localPosition += p.vel * dt;
                p.tr.Rotate(p.spin * dt, p.spin * dt, 0f);
                float f = 1f - p.age / p.life;
                p.tr.localScale = Vector3.one * (p.baseScale * f);
                Color c = p.color; c.a = f;
                p.rend.sharedMaterial.SetColor("_BaseColor", c);
            }

            UpdateCharacters(dt);
            if (hudDirty) EmitHud();
        }

        private void UpdateCharacters(float dt)
        {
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
                    var surf = SurfaceAt(next.x, next.y);
                    if (surf.HasValue) _pElev = surf.Value.elev;
                    _pMoving = _path.Count > 0;

                    foreach (var r in _data.roses)
                        if (!r.collected && Mathf.Abs(_px - r.x) < 0.72f && Mathf.Abs(_pz - r.z) < 0.72f)
                            CollectRose(r.id);
                    foreach (var c in _data.chests)
                        if (!c.opened && Mathf.Abs(_px - c.x) < 0.72f && Mathf.Abs(_pz - c.z) < 0.72f)
                            OpenChest(c.id);
                    EmitHud();
                }
                else
                {
                    _px += (dx / d) * spd * dt;
                    _pz += (dz / d) * spd * dt;
                    _pDirX = dx / d; _pDirZ = dz / d;
                    _pMoving = true;
                    _walkPhase += dt * 11f;
                    var surf = SurfaceAt(next.x, next.y);
                    if (surf.HasValue) _pElev = Mathf.Lerp(_pElev, surf.Value.elev, Mathf.Clamp01(dt * 8f));
                }
            }
            else
            {
                _pMoving = false;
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

        // --- Persistence (PlayerPrefs) ---

        [Serializable]
        private class SavePayload
        {
            public int currentDiorama;
            public List<int> unlockedOutfits = new List<int>();
            public int equippedOutfit;
            public int selectedHero;
            public List<string> openedChests = new List<string>();
            public List<string> collectedRoses = new List<string>();
            public List<string> pluckedPatches = new List<string>();
            public List<int> completedDioramas = new List<int>();
            public int timeOfDay;
            public int lang;
            public bool muted;
            public bool freeRoam;
        }

        private void SaveState()
        {
            var s = new SavePayload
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
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        private void LoadState()
        {
            string raw = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(raw)) return;
            try
            {
                var s = JsonUtility.FromJson<SavePayload>(raw);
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
            catch { }
        }
        private void OnDestroy()
        {
            SafeDestroy(_skyMorningTex);
            SafeDestroy(_skySunsetTex);
            SafeDestroy(_skyStarlightTex);
            SafeDestroy(_moonGlowTex);
            ClearMaterialBucket(_worldMaterials);
            ClearMaterialBucket(_heroMaterials);
            ClearMaterialBucket(_sharedMaterials);
            for (int i = _particles.Count - 1; i >= 0; i--)
                SafeDestroy(_particles[i].rend != null ? _particles[i].rend.sharedMaterial : null);
            _particles.Clear();
        }

        private static GameObject CreateShapeGO(string name, Mesh mesh, bool withCollider = false)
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

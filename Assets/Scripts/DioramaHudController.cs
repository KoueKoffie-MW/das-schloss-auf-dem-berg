using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Schloss
{
    /// <summary>
    /// Zero-reading pastel storybook uGUI HUD (ScreenSpaceCamera so it appears in every capture path!).
    /// Includes: Splash screen, Treasure & Dress progress pills, 3 Diorama Island buttons,
    /// Rotate Left/Right 90° buttons, Time of Day, Mute, 2s Hold Parent Settings (DE/AF/EN, Free-Roam, Reset),
    /// 6-outfit Wardrobe modal, Dress Unlock Banner, and 3-Room Interactive Castle Dollhouse!
    /// </summary>
    public class DioramaHudController : MonoBehaviour
    {
        [SerializeField] private DioramaGameController _game;
        [SerializeField] private Camera _uiCam;

        private Canvas _canvas;
        private Font _font;
        private Sprite _pillSprite;
        private Sprite _circleSprite;
        private Sprite _circlePinkSprite;
        private Sprite _circleGoldSprite;
        private Sprite _cardSprite;
        private Sprite _btnPinkSprite;
        private Sprite _toyFillSprite;
        private Sprite _toyGlowRingSprite;
        private Sprite _iconUpSprite;
        private Sprite _iconDownSprite;
        private Sprite _iconSlideSprite;
        private Sprite _iconBridgeSprite;
        private Sprite _iconFlower;
        private Sprite _iconRainbow;
        private Sprite _iconCastle;
        private Sprite _iconDress;
        private Sprite _iconWand;
        private Sprite _iconSpin;
        private Sprite _iconDoor;
        private Sprite _iconSun;
        private Sprite _iconSunset;
        private Sprite _iconMoon;
        private Sprite _iconSpeakerOn;
        private Sprite _iconSpeakerOff;
        private Sprite _iconGear;
        private Sprite _iconStar;
        private Sprite _iconCrown;
        private Sprite _iconTeacup;
        private Sprite _iconBed;
        private Sprite _iconNext;
        private Sprite _iconCheck;
        private Sprite _iconClose;

        private class ToyBtnEntry
        {
            public string id;
            public ToyKind kind;
            public Button btn;
            public Image bgImg;
            public Image iconImg;
            public Image glowImg;
            public RectTransform rt;
            public bool pulsing;
        }

        private RectTransform _toyDockRt;
        private Transform _toyDockRow;
        private readonly List<ToyBtnEntry> _toyEntries = new List<ToyBtnEntry>();
        private string _toyLayoutSig = "";

        private GameObject _splashPanel;
        private GameObject _hudPanel;
        private RectTransform _hudSafeArea;
        private Rect _lastSafeArea;
        private int _lastScreenW;
        private int _lastScreenH;
        private GameObject _wardrobeModal;
        private Transform _wardrobeGrid;
        private GameObject _parentModal;
        private GameObject _dollhouseModal;
        private readonly Dictionary<DollhouseRoom, Image> _dollTabImgs = new Dictionary<DollhouseRoom, Image>();
        private GameObject _celebrationModal;
        private Image _celebrationHeroImg;
        private Image _celebrationNextIcon;
        private DioramaId _celebratedIsland;
        private GameObject _dressBanner;
        private Image _dressBannerImg;
        private float _dressBannerTimer;

        private Text _roseCountText;
        private readonly List<Image> _chestPips = new List<Image>();
        private Image _crownPip;
        private readonly List<Image> _dressPips = new List<Image>();
        private readonly Dictionary<DioramaId, Button> _zoneBtns = new Dictionary<DioramaId, Button>();
        private readonly Dictionary<DioramaId, GameObject> _zoneStars = new Dictionary<DioramaId, GameObject>();
        private Button _enterCastleBtn;
        private Image _timeBtnIcon;
        private Image _muteBtnIcon;
        private Image _parentRing;
        private Text _freeRoamLabel;
        private readonly Dictionary<VoiceLang, Button> _langBtns = new Dictionary<VoiceLang, Button>();
        private readonly Dictionary<HeroId, Image> _splashHeroImgs = new Dictionary<HeroId, Image>();
        private readonly Dictionary<HeroId, Image> _wardHeroImgs = new Dictionary<HeroId, Image>();
        private Text _resetBtnText;
        private bool _resetArmed;
        private float _resetTimer;

        private bool _parentHolding;
        private float _parentHoldProgress;
        private DollhouseRoom _dollRoom = DollhouseRoom.Salon;
        private bool _built;

        public void InjectReferences(DioramaGameController game, Camera uiCam)
        {
            _game = game;
            _uiCam = uiCam;
        }

        private void Start()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            if (_game == null) _game = GetComponent<DioramaGameController>();
            if (_uiCam == null) _uiCam = Camera.main;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _pillSprite       = Palette.MakeRoundedSprite(64, 30f, Palette.UiCream, Palette.PureWhite, 3.5f);
            _circleSprite     = Palette.MakeRoundedSprite(64, 30f, Palette.UiCream, Palette.PureWhite, 3.5f);
            _circlePinkSprite = Palette.MakeRoundedSprite(64, 30f, Palette.UiPinkSoft, Palette.UiPinkMid, 4f);
            _circleGoldSprite = Palette.MakeRoundedSprite(64, 30f, Palette.UiCrownEmpty, Palette.GoldAccent, 4f);
            _cardSprite       = Palette.MakeRoundedSprite(64, 22f, Palette.UiCream, Palette.PureWhite, 4f);
            _btnPinkSprite    = Palette.MakeRoundedSprite(64, 28f, Palette.UiPinkMid, Palette.PureWhite, 4f);
            _toyFillSprite    = Palette.MakeRoundedSprite(64, 30f, Palette.PureWhite, Palette.PureWhite, 3.5f);
            _toyGlowRingSprite = Palette.MakeRingSprite(72, 6f);
            _iconUpSprite     = Palette.MakeArrowIconSprite(true);
            _iconDownSprite   = Palette.MakeArrowIconSprite(false);
            _iconSlideSprite  = Palette.MakeSlideIconSprite();
            _iconBridgeSprite = Palette.MakeBridgeIconSprite();
            _iconFlower       = Palette.MakeFlowerIconSprite();
            _iconRainbow      = Palette.MakeRainbowIconSprite();
            _iconCastle       = Palette.MakeCastleIconSprite();
            _iconDress        = Palette.MakeDressIconSprite();
            _iconWand         = Palette.MakeWandIconSprite();
            _iconSpin         = Palette.MakeSpinIconSprite();
            _iconDoor         = Palette.MakeDoorIconSprite();
            _iconSun          = Palette.MakeSunIconSprite();
            _iconSunset       = Palette.MakeSunsetIconSprite();
            _iconMoon         = Palette.MakeMoonIconSprite();
            _iconSpeakerOn    = Palette.MakeSpeakerIconSprite(false);
            _iconSpeakerOff   = Palette.MakeSpeakerIconSprite(true);
            _iconGear         = Palette.MakeGearIconSprite();
            _iconStar         = Palette.MakeStarIconSprite();
            _iconCrown        = Palette.MakeCrownIconSprite();
            _iconTeacup       = Palette.MakeTeacupIconSprite();
            _iconBed          = Palette.MakeBedIconSprite();
            _iconNext         = Palette.MakeNextArrowIconSprite();
            _iconCheck        = Palette.MakeCheckIconSprite();
            _iconClose        = Palette.MakeCloseIconSprite();

            var canvasGo = new GameObject("SchlossHudCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildHud(canvasGo.transform);
            BuildSplash(canvasGo.transform);
            BuildWardrobeModal(canvasGo.transform);
            BuildParentModal(canvasGo.transform);
            BuildDollhouseModal(canvasGo.transform);
            BuildDressBanner(canvasGo.transform);
            BuildCelebrationModal(canvasGo.transform);

            if (_game != null)
            {
                _game.OnHudUpdated += ApplySnapshot;
                _game.OnOutfitUnlocked += ShowDressBanner;
                _game.OnOpenDollhouse += OpenDollhouse;
                _game.OnIslandCompleted += ShowCelebration;
                ApplySnapshot(_game.GetSnapshot());
            }
        }

        private void Update()
        {
            ApplySafeArea();
            if (_parentHolding)
            {
                _parentHoldProgress += Time.unscaledDeltaTime / 2.0f;
                if (_parentRing != null) _parentRing.fillAmount = Mathf.Clamp01(_parentHoldProgress);
                if (_parentHoldProgress >= 1f)
                {
                    _parentHolding = false;
                    _parentHoldProgress = 0f;
                    if (_parentRing != null) _parentRing.fillAmount = 0f;
                    OpenParentModal();
                }
            }
            if (_dressBannerTimer > 0f)
            {
                _dressBannerTimer -= Time.unscaledDeltaTime;
                if (_dressBannerTimer <= 0f && _dressBanner != null)
                    _dressBanner.SetActive(false);
            }
            if (_resetArmed)
            {
                _resetTimer -= Time.unscaledDeltaTime;
                if (_resetTimer <= 0f)
                {
                    _resetArmed = false;
                    if (_resetBtnText != null) _resetBtnText.text = "Reset Progress";
                }
            }
            for (int i = 0; i < _toyEntries.Count; i++)
            {
                var entry = _toyEntries[i];
                if (entry.pulsing)
                {
                    if (entry.glowImg != null)
                        entry.glowImg.transform.localScale = Vector3.one * (1.0f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.08f);
                    if (entry.rt != null)
                        entry.rt.localScale = Vector3.one * (1.0f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5.0f)) * 0.06f);
                }
            }
        }

        private void BuildSplash(Transform root)
        {
            _splashPanel = MakePanel("SplashScreen", root, Palette.UiPinkSoft);
            Stretch(_splashPanel.GetComponent<RectTransform>());

            var card = MakeImage("SplashCard", _splashPanel.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 490f));

            var title = MakeText("Title", card.transform, "Das Schloss auf dem Berg", 30, Palette.UiPinkDeep, FontStyle.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(540f, 52f));

            HeroId[] heroes = { HeroId.Ansunet, HeroId.Mathilda };
            string[] labels = { "Ansunet & Hobbi", "Mathilda & Owley" };
            string[] sprites = { "hero_card_ansunet", "hero_card_mathilda" };
            float[] xs = { -138f, 138f };
            _splashHeroImgs.Clear();
            for (int i = 0; i < 2; i++)
            {
                var captured = heroes[i];
                var hBtn = MakeButton("HeroCard_" + captured, card.transform, _cardSprite, "", 16, Palette.UiInk, () =>
                {
                    _game?.SelectHero(captured, false);
                    if (captured == HeroId.Mathilda)
                    {
                        _game?.Audio?.PlayOwlHoot();
                        _game?.Audio?.PlayVoice("owley", true);
                    }
                    else
                    {
                        _game?.Audio?.PlayChime("hop");
                        _game?.Audio?.PlayVoice("hobbi", true);
                    }
                    RefreshHeroSelectors();
                });
                SetRect(hBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), new Vector2(xs[i], 0f), new Vector2(246f, 258f));
                _splashHeroImgs[captured] = hBtn.GetComponent<Image>();

                var portSp = LoadSprite(sprites[i]) ?? LoadSprite("icon-512");
                var port = MakeImage("Portrait", hBtn.transform, portSp, Palette.PureWhite, false);
                port.preserveAspect = true;
                port.raycastTarget = false;
                SetRect(port.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(188f, 188f));

                var lbl = MakeText("Label", hBtn.transform, labels[i], 20, Palette.UiPinkDeep, FontStyle.Bold);
                lbl.raycastTarget = false;
                SetRect(lbl.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(226f, 36f));
            }
            RefreshHeroSelectors();

            var playBtn = MakeButton("PlayBtn", card.transform, _btnPinkSprite, "Play", 28, Palette.PureWhite, () =>
            {
                _splashPanel.SetActive(false);
                _hudPanel.SetActive(true);
                _game?.StartGame();
            });
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(210f, 68f));
        }

        private void RefreshHeroSelectors()
        {
            HeroId cur = _game != null ? _game.SelectedHero : HeroId.Ansunet;
            foreach (var kv in _splashHeroImgs)
            {
                if (kv.Value == null) continue;
                kv.Value.sprite = kv.Key == cur ? _circlePinkSprite : _cardSprite;
                kv.Value.color = kv.Key == cur ? Palette.PureWhite : new Color(0.95f, 0.92f, 0.96f, 1f);
            }
            foreach (var kv in _wardHeroImgs)
                if (kv.Value != null) kv.Value.sprite = kv.Key == cur ? _circlePinkSprite : _pillSprite;
        }

        private void BuildHud(Transform root)
        {
            _hudPanel = new GameObject("HudRoot");
            _hudPanel.transform.SetParent(root, false);
            Stretch(_hudPanel.AddComponent<RectTransform>());
            _hudPanel.SetActive(false);

            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(_hudPanel.transform, false);
            _hudSafeArea = safeGo.AddComponent<RectTransform>();
            Stretch(_hudSafeArea);
            ApplySafeArea(true);

            // Top-Left: Treasure Pill (3 Chests + Crown + Rose Count) & Dress Pill (6 pips)
            var tPill = MakeImage("TreasurePill", _hudSafeArea, _pillSprite, Palette.PureWhite, true);
            SetRect(tPill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -44f), new Vector2(240f, 56f));
            var rIcon = MakeImage("RoseIcon", tPill.transform, LoadSprite("rose_collectible"), Palette.PureWhite, false);
            rIcon.preserveAspect = true;
            SetRect(rIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(36f, 36f));

            _chestPips.Clear();
            for (int i = 0; i < 3; i++)
            {
                var p = MakeImage("ChestPip_" + i, tPill.transform, _circleSprite, Palette.UiPipEmpty, false);
                SetRect(p.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f + i * 24f, 0f), new Vector2(18f, 18f));
                _chestPips.Add(p);
            }
            _crownPip = MakeImage("CrownPip", tPill.transform, _circleGoldSprite, Palette.UiCrownEmpty, false);
            _crownPip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            SetRect(_crownPip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(152f, 0f), new Vector2(20f, 20f));

            _roseCountText = MakeText("RoseCount", tPill.transform, "0", 24, Palette.UiPinkDeep, FontStyle.Bold);
            SetRect(_roseCountText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(54f, 40f));

            var dPill = MakeImage("DressPill", _hudSafeArea, _pillSprite, Palette.PureWhite, true);
            SetRect(dPill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(382f, -44f), new Vector2(216f, 56f));
            var dIcon = MakeImage("DressIcon", dPill.transform, _iconDress, Palette.UiPinkDeep, false);
            dIcon.preserveAspect = true;
            SetRect(dIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(28f, 28f));

            _dressPips.Clear();
            for (int i = 0; i < DioramaLevels.AllOutfits.Length; i++)
            {
                var p = MakeImage("DressPip_" + i, dPill.transform, _circleSprite, Palette.UiPipEmpty, false);
                SetRect(p.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f + i * 24f, 0f), new Vector2(17f, 17f));
                _dressPips.Add(p);
            }

            // Top-Right: 3 Zero-Reading Island Icon Buttons + Sun/Moon + Speaker + 2s Parent Gear
            DioramaId[] idList = { DioramaId.RoseFountain, DioramaId.RainbowElevator, DioramaId.CastleTower };
            Sprite[] zoneIcons = { _iconFlower, _iconRainbow, _iconCastle };
            for (int i = 0; i < 3; i++)
            {
                var captured = idList[i];
                var btn = MakeIconButton("Zone_" + captured, _hudSafeArea, _circleSprite, zoneIcons[i], 34f, Palette.UiPinkDeep, () => _game?.SwitchDiorama(captured));
                float xOff = -(400f - i * 68f);
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(xOff, -44f), new Vector2(58f, 58f));
                var star = MakeImage("Star_" + captured, btn.transform, _iconStar, Palette.GoldAccent, false);
                star.raycastTarget = false;
                SetRect(star.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(22f, 22f));
                star.gameObject.SetActive(false);
                _zoneBtns[captured] = btn;
                _zoneStars[captured] = star.gameObject;
            }

            var timeBtn = MakeIconButton("TimeBtn", _hudSafeArea, _circleSprite, _iconSun, 32f, Palette.UiInk, () => _game?.CycleTimeOfDay());
            SetRect(timeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-180f, -44f), new Vector2(58f, 58f));
            _timeBtnIcon = timeBtn.transform.Find("Icon").GetComponent<Image>();

            var muteBtn = MakeIconButton("MuteBtn", _hudSafeArea, _circleSprite, _iconSpeakerOn, 32f, Palette.UiInk, () => _game?.ToggleMute());
            SetRect(muteBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-112f, -44f), new Vector2(58f, 58f));
            _muteBtnIcon = muteBtn.transform.Find("Icon").GetComponent<Image>();

            var parentBtn = MakeIconButton("ParentBtn", _hudSafeArea, _circleSprite, _iconGear, 32f, Palette.UiInk, () => { });
            SetRect(parentBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -44f), new Vector2(58f, 58f));
            _parentRing = MakeImage("HoldRing", parentBtn.transform, _circlePinkSprite, Palette.UiPinkDeep, false);
            _parentRing.type = Image.Type.Filled;
            _parentRing.fillMethod = Image.FillMethod.Radial360;
            _parentRing.fillAmount = 0f;
            _parentRing.raycastTarget = false;
            Stretch(_parentRing.rectTransform);
            var holdTrigger = parentBtn.gameObject.AddComponent<ParentHoldTrigger>();
            holdTrigger.OnDown = () => { _parentHolding = true; _parentHoldProgress = 0f; };
            holdTrigger.OnUp   = () => { _parentHolding = false; _parentHoldProgress = 0f; if (_parentRing != null) _parentRing.fillAmount = 0f; };

            // Bottom-Left: Chunky 90° Rotate Buttons
            var rotL = MakeButton("RotateLeftBtn", _hudSafeArea, _circlePinkSprite, "<", 30, Palette.UiPinkDeep, () => _game?.RotateCamera(-1));
            SetRect(rotL.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(52f, 52f), new Vector2(72f, 72f));

            var rotR = MakeButton("RotateRightBtn", _hudSafeArea, _circlePinkSprite, ">", 30, Palette.UiPinkDeep, () => _game?.RotateCamera(1));
            SetRect(rotR.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 52f), new Vector2(72f, 72f));

            // Bottom-Right: Zero-Reading Icon Actions (Door, Dress, Wand Hint, Spin)
            _enterCastleBtn = MakeIconButton("EnterCastleBtn", _hudSafeArea, _circleGoldSprite, _iconDoor, 36f, Palette.UiInk, () => _game?.RequestEnterCastle());
            SetRect(_enterCastleBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-286f, 52f), new Vector2(68f, 68f));
            _enterCastleBtn.gameObject.SetActive(false);

            var wardBtn = MakeIconButton("WardrobeBtn", _hudSafeArea, _circleSprite, _iconDress, 36f, Palette.UiPinkDeep, OpenWardrobe);
            SetRect(wardBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-206f, 52f), new Vector2(68f, 68f));

            var hintBtn = MakeIconButton("HintBtn", _hudSafeArea, _circleSprite, _iconWand, 36f, Palette.UiInk, () => _game?.SummonFairyHint());
            SetRect(hintBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-128f, 52f), new Vector2(68f, 68f));

            var twirlBtn = MakeIconButton("TwirlBtn", _hudSafeArea, _btnPinkSprite, _iconSpin, 38f, Palette.PureWhite, () => _game?.TriggerTwirl());
            SetRect(twirlBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 52f), new Vector2(68f, 68f));

            // Bottom-Center: Dedicated Color-Coded Mechanism Control Dock (Slide Blocks, Elevators, Rainbow Bridges)
            var toyDock = MakeImage("ToyDock", _hudSafeArea, _pillSprite, new Color(1f, 1f, 1f, 0.92f), true);
            _toyDockRt = toyDock.rectTransform;
            _toyDockRow = toyDock.transform;
            SetRect(_toyDockRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-30f, 52f), new Vector2(240f, 80f));
            var dockLayout = toyDock.gameObject.AddComponent<HorizontalLayoutGroup>();
            dockLayout.childAlignment = TextAnchor.MiddleCenter;
            dockLayout.spacing = 14f;
            dockLayout.padding = new RectOffset(16, 16, 8, 8);
            dockLayout.childControlWidth = false;
            dockLayout.childControlHeight = false;
            dockLayout.childForceExpandWidth = false;
            dockLayout.childForceExpandHeight = false;
            toyDock.gameObject.SetActive(false);
        }

        private void ApplySafeArea(bool force = false)
        {
            if (_hudSafeArea == null) return;
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) return;
            Rect sa = Screen.safeArea;
            if (!force && sa == _lastSafeArea && w == _lastScreenW && h == _lastScreenH) return;
            _lastSafeArea = sa;
            _lastScreenW = w;
            _lastScreenH = h;
            _hudSafeArea.anchorMin = new Vector2(sa.xMin / w, sa.yMin / h);
            _hudSafeArea.anchorMax = new Vector2(sa.xMax / w, sa.yMax / h);
            _hudSafeArea.offsetMin = Vector2.zero;
            _hudSafeArea.offsetMax = Vector2.zero;
        }

        private void BuildWardrobeModal(Transform root)
        {
            _wardrobeModal = MakePanel("WardrobeModal", root, Palette.UiOverlayShade);
            Stretch(_wardrobeModal.GetComponent<RectTransform>());
            _wardrobeModal.SetActive(false);

            var card = MakeImage("Card", _wardrobeModal.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 460f));

            var title = MakeText("Title", card.transform, "Wardrobe", 28, Palette.UiPinkDeep, FontStyle.Bold);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -40f), new Vector2(180f, 48f));

            HeroId[] wHeroes = { HeroId.Ansunet, HeroId.Mathilda };
            string[] wNames = { "Ansunet", "Mathilda" };
            _wardHeroImgs.Clear();
            for (int i = 0; i < 2; i++)
            {
                var captured = wHeroes[i];
                var wb = MakeButton("WardHero_" + captured, card.transform, _pillSprite, wNames[i], 18, Palette.UiPinkDeep, () =>
                {
                    _game?.SelectHero(captured);
                    OpenWardrobe();
                });
                SetRect(wb.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-46f + i * 142f, -40f), new Vector2(130f, 42f));
                _wardHeroImgs[captured] = wb.GetComponent<Image>();
            }

            var close = MakeIconButton("CloseBtn", card.transform, _circlePinkSprite, _iconClose, 26f, Palette.UiPinkDeep, CloseModals);
            SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -42f), new Vector2(54f, 54f));

            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(card.transform, false);
            var grt = gridGo.AddComponent<RectTransform>();
            SetRect(grt, new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(690f, 340f));
            var gl = gridGo.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(210f, 155f);
            gl.spacing = new Vector2(22f, 20f);
            gl.childAlignment = TextAnchor.MiddleCenter;
            _wardrobeGrid = gridGo.transform;
        }

        private void BuildParentModal(Transform root)
        {
            _parentModal = MakePanel("ParentModal", root, Palette.UiOverlayShade);
            Stretch(_parentModal.GetComponent<RectTransform>());
            _parentModal.SetActive(false);

            var card = MakeImage("Card", _parentModal.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 400f));

            var title = MakeText("Title", card.transform, "Parent Settings", 26, Palette.UiPinkDeep, FontStyle.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(360f, 48f));

            var close = MakeButton("CloseBtn", card.transform, _circlePinkSprite, "X", 22, Palette.UiPinkDeep, CloseModals);
            SetRect(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(52f, 52f));

            var freeBtn = MakeButton("FreeRoamBtn", card.transform, _pillSprite, "Free-Roam Mode: Off", 20, Palette.UiInk, () =>
            {
                if (_game == null) return;
                bool next = !_game.GetSnapshot().freeRoam;
                _game.SetFreeRoam(next);
            });
            SetRect(freeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(400f, 60f));
            _freeRoamLabel = freeBtn.GetComponentInChildren<Text>();

            var langTitle = MakeText("LangLabel", card.transform, "Spoken Language", 20, Palette.UiInk, FontStyle.Bold);
            SetRect(langTitle.rectTransform, new Vector2(0.5f, 0.48f), new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(300f, 34f));

            VoiceLang[] langs = { VoiceLang.de, VoiceLang.af, VoiceLang.en };
            string[] names = { "Deutsch", "Afrikaans", "English" };
            for (int i = 0; i < 3; i++)
            {
                var captured = langs[i];
                var lb = MakeButton("Lang_" + captured, card.transform, _pillSprite, names[i], 19, Palette.UiInk, () => _game?.SetLanguage(captured));
                SetRect(lb.GetComponent<RectTransform>(), new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), new Vector2(-140f + i * 140f, 0f), new Vector2(126f, 52f));
                _langBtns[captured] = lb;
            }

            var resetBtn = MakeButton("ResetBtn", card.transform, _circlePinkSprite, "Reset Progress", 19, Palette.UiPinkDeep, () =>
            {
                if (!_resetArmed)
                {
                    _resetArmed = true;
                    _resetTimer = 4f;
                    _resetBtnText.text = "Tap again to confirm";
                    return;
                }
                _resetArmed = false;
                _resetBtnText.text = "Reset Progress";
                _game?.ResetProgress();
                CloseModals();
            });
            SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(280f, 54f));
            _resetBtnText = resetBtn.GetComponentInChildren<Text>();
        }

        private void BuildDollhouseModal(Transform root)
        {
            // Transparent HUD overlay sitting over the live 3D Cutaway Castle Dollhouse!
            _dollhouseModal = new GameObject("DollhouseOverlay");
            _dollhouseModal.transform.SetParent(root, false);
            Stretch(_dollhouseModal.AddComponent<RectTransform>());
            _dollhouseModal.SetActive(false);

            // Top-Center: 3 icon room tabs (Crown=Salon, Teacup=Tea Party, Bed=Bedroom)
            DollhouseRoom[] rooms = { DollhouseRoom.Salon, DollhouseRoom.Tea, DollhouseRoom.Bedroom };
            Sprite[] rIcons = { _iconCrown, _iconTeacup, _iconBed };
            _dollTabImgs.Clear();
            for (int i = 0; i < 3; i++)
            {
                var captured = rooms[i];
                var b = MakeIconButton("Room_" + captured, _dollhouseModal.transform, _circleSprite, rIcons[i], 38f, Palette.UiPinkDeep, () => SetDollhouseRoom(captured));
                SetRect(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-92f + i * 92f, -48f), new Vector2(68f, 68f));
                _dollTabImgs[captured] = b.GetComponent<Image>();
            }

            // Top-Right: Dress button (change outfit inside the castle!) + Close button
            var dressBtn = MakeIconButton("DollDressBtn", _dollhouseModal.transform, _circleSprite, _iconDress, 34f, Palette.UiPinkDeep, OpenWardrobe);
            SetRect(dressBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -48f), new Vector2(62f, 62f));

            var exitBtn = MakeIconButton("ExitDollhouse", _dollhouseModal.transform, _circlePinkSprite, _iconClose, 30f, Palette.UiPinkDeep, CloseModals);
            SetRect(exitBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -48f), new Vector2(62f, 62f));
        }

        private void BuildCelebrationModal(Transform root)
        {
            _celebrationModal = MakePanel("CelebrationModal", root, Palette.UiOverlayShade);
            Stretch(_celebrationModal.GetComponent<RectTransform>());
            _celebrationModal.SetActive(false);

            var card = MakeImage("Card", _celebrationModal.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 380f));

            var starL = MakeImage("StarL", card.transform, _iconStar, Palette.GoldAccent, false);
            SetRect(starL.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-68f, -48f), new Vector2(36f, 36f));
            var crownTop = MakeImage("CrownTop", card.transform, _iconCrown, Palette.GoldAccent, false);
            SetRect(crownTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(54f, 54f));
            var starR = MakeImage("StarR", card.transform, _iconStar, Palette.GoldAccent, false);
            SetRect(starR.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(68f, -48f), new Vector2(36f, 36f));

            _celebrationHeroImg = MakeImage("HeroPortrait", card.transform, null, Palette.PureWhite, false);
            _celebrationHeroImg.preserveAspect = true;
            SetRect(_celebrationHeroImg.rectTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(188f, 188f));

            // Big icon-driven Next Island / Enter Castle button
            var nextBtn = MakeButton("NextIslandBtn", card.transform, _btnPinkSprite, "", 16, Palette.PureWhite, () =>
            {
                _celebrationModal.SetActive(false);
                if (_game != null) _game.ModalOpen = false;
                if (_celebratedIsland == DioramaId.RoseFountain) _game?.SwitchDiorama(DioramaId.RainbowElevator);
                else if (_celebratedIsland == DioramaId.RainbowElevator) _game?.SwitchDiorama(DioramaId.CastleTower);
                else _game?.RequestEnterCastle();
            });
            SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(-46f, 0f), new Vector2(170f, 68f));
            _celebrationNextIcon = MakeImage("DestIcon", nextBtn.transform, _iconRainbow, Palette.PureWhite, false);
            _celebrationNextIcon.preserveAspect = true;
            _celebrationNextIcon.raycastTarget = false;
            SetRect(_celebrationNextIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, 0f), new Vector2(40f, 40f));
            var arrowIcon = MakeImage("ArrowIcon", nextBtn.transform, _iconNext, Palette.PureWhite, false);
            arrowIcon.preserveAspect = true;
            arrowIcon.raycastTarget = false;
            SetRect(arrowIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, 0f), new Vector2(36f, 36f));

            // Keep exploring checkmark button
            var stayBtn = MakeIconButton("StayBtn", card.transform, _circleSprite, _iconCheck, 34f, Palette.UiPinkDeep, () =>
            {
                _celebrationModal.SetActive(false);
                if (_game != null) _game.ModalOpen = false;
            });
            SetRect(stayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(96f, 0f), new Vector2(68f, 68f));
        }

        private void ShowCelebration(DioramaId id)
        {
            _celebratedIsland = id;
            if (_celebrationModal == null) return;
            string prefix = (_game != null && _game.SelectedHero == HeroId.Mathilda) ? "mathilda_" : "ansunet_";
            var outfit = _game != null ? _game.GetSnapshot().equippedOutfit : OutfitId.crown_gown;
            _celebrationHeroImg.sprite = LoadSprite(prefix + outfit) ?? LoadSprite(prefix + "starter");
            if (_celebrationNextIcon != null)
                _celebrationNextIcon.sprite = id == DioramaId.RoseFountain ? _iconRainbow : id == DioramaId.RainbowElevator ? _iconCastle : _iconDoor;
            _celebrationModal.SetActive(true);
            if (_game != null) _game.ModalOpen = true;
        }

        private void BuildDressBanner(Transform root)
        {
            _dressBanner = MakePanel("DressBanner", root, Palette.UiOverlayShade);
            Stretch(_dressBanner.GetComponent<RectTransform>());
            _dressBanner.SetActive(false);

            var card = MakeImage("Card", _dressBanner.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 340f));

            _dressBannerImg = MakeImage("Portrait", card.transform, null, Palette.PureWhite, false);
            _dressBannerImg.preserveAspect = true;
            SetRect(_dressBannerImg.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(220f, 240f));
        }

        private void OpenWardrobe()
        {
            if (_game == null) return;
            for (int i = _wardrobeGrid.childCount - 1; i >= 0; i--)
                Destroy(_wardrobeGrid.GetChild(i).gameObject);

            var snap = _game.GetSnapshot();
            string heroPrefix = snap.selectedHero == HeroId.Mathilda ? "mathilda_" : "ansunet_";
            RefreshHeroSelectors();
            var unlocked = new HashSet<OutfitId>(snap.unlockedOutfits);
            foreach (var outfit in DioramaLevels.AllOutfits)
            {
                bool ok = unlocked.Contains(outfit) || snap.freeRoam;
                var card = MakeButton("Outfit_" + outfit, _wardrobeGrid, ok ? _cardSprite : _circleSprite, "", 16, Palette.UiInk, () =>
                {
                    if (!ok) return;
                    _game.EquipOutfit(outfit);
                    CloseModals();
                });
                card.interactable = ok;
                var sp = LoadSprite(heroPrefix + outfit) ?? LoadSprite("ansunet_" + outfit);
                var img = MakeImage("Portrait", card.transform, sp, ok ? Palette.PureWhite : Palette.UiOverlayShade, false);
                img.preserveAspect = true;
                Stretch(img.rectTransform, 14f);
            }
            _wardrobeModal.SetActive(true);
            _game.ModalOpen = true;
        }

        private void OpenParentModal()
        {
            if (_game == null) return;
            ApplySnapshot(_game.GetSnapshot());
            _parentModal.SetActive(true);
            _game.ModalOpen = true;
        }

        private void OpenDollhouse()
        {
            if (_hudPanel != null) _hudPanel.SetActive(false);
            if (_celebrationModal != null) _celebrationModal.SetActive(false);
            _dollhouseModal.SetActive(true);
            _game?.SetDollhouseOpen(true, DollhouseRoom.Salon);
            UpdateDollTabVisuals(DollhouseRoom.Salon);
            _game?.Audio?.PlayVoice("castle_inside", true);
        }

        private void SetDollhouseRoom(DollhouseRoom room)
        {
            _dollRoom = room;
            _game?.SwitchDollhouseRoom(room);
            UpdateDollTabVisuals(room);
        }

        private void UpdateDollTabVisuals(DollhouseRoom activeRoom)
        {
            foreach (var kv in _dollTabImgs)
                if (kv.Value != null) kv.Value.sprite = kv.Key == activeRoom ? _circlePinkSprite : _circleSprite;
        }

        private void CloseModals()
        {
            bool wasInDollhouse = _dollhouseModal != null && _dollhouseModal.activeSelf;
            if (_wardrobeModal != null) _wardrobeModal.SetActive(false);
            if (_parentModal != null) _parentModal.SetActive(false);
            if (_celebrationModal != null) _celebrationModal.SetActive(false);
            if (_game != null) _game.ModalOpen = false;
            // Closing Wardrobe while inside Dollhouse keeps the player inside the Dollhouse!
            if (wasInDollhouse && _game != null && _game.DollhouseOpen)
            {
                return;
            }
            if (_dollhouseModal != null) _dollhouseModal.SetActive(false);
            if (_hudPanel != null && (_splashPanel == null || !_splashPanel.activeSelf)) _hudPanel.SetActive(true);
            if (_game != null) _game.SetDollhouseOpen(false);
        }

        private void ShowDressBanner(OutfitId id)
        {
            string prefix = (_game != null && _game.SelectedHero == HeroId.Mathilda) ? "mathilda_" : "ansunet_";
            _dressBannerImg.sprite = LoadSprite(prefix + id) ?? LoadSprite("ansunet_" + id);
            _dressBanner.SetActive(true);
            _dressBannerTimer = 2.3f;
        }

        public void ApplySnapshot(HudSnapshot snap)
        {
            if (snap == null || _roseCountText == null) return;
            _roseCountText.text = snap.totalRoses.ToString();
            for (int i = 0; i < _chestPips.Count; i++)
                _chestPips[i].color = i < snap.chestsFound ? Palette.UiPipFilled : Palette.UiPipEmpty;
            if (_crownPip != null)
                _crownPip.color = snap.crownFound ? Palette.UiCrownFilled : Palette.UiCrownEmpty;

            for (int i = 0; i < _dressPips.Count; i++)
                _dressPips[i].color = i < snap.unlockedOutfits.Count ? Palette.UiPipFilled : Palette.UiPipEmpty;

            foreach (var kv in _zoneBtns)
            {
                bool active = kv.Key == snap.currentDiorama;
                kv.Value.GetComponent<Image>().sprite = active ? _circlePinkSprite : _circleSprite;
                _zoneStars[kv.Key].SetActive(snap.completedDioramas.Contains(kv.Key));
            }

            if (_enterCastleBtn != null)
                _enterCastleBtn.gameObject.SetActive(snap.currentDiorama == DioramaId.CastleTower);
            if (_timeBtnIcon != null)
                _timeBtnIcon.sprite = snap.timeOfDay == TimeOfDay.Morning ? _iconSun : snap.timeOfDay == TimeOfDay.Sunset ? _iconSunset : _iconMoon;
            if (_muteBtnIcon != null)
                _muteBtnIcon.sprite = snap.muted ? _iconSpeakerOff : _iconSpeakerOn;

            if (_freeRoamLabel != null)
                _freeRoamLabel.text = snap.freeRoam ? "Free-Roam Mode: On" : "Free-Roam Mode: Off";
            foreach (var kv in _langBtns)
                kv.Value.GetComponent<Image>().sprite = kv.Key == snap.lang ? _circlePinkSprite : _pillSprite;

            RefreshHeroSelectors();
            RefreshToyDock(snap.toys);
        }

        private void RefreshToyDock(List<ToyControlInfo> toys)
        {
            if (_toyDockRt == null || _toyDockRow == null) return;
            if (toys == null || toys.Count == 0)
            {
                _toyDockRt.gameObject.SetActive(false);
                return;
            }
            _toyDockRt.gameObject.SetActive(true);

            var sigBuilder = new System.Text.StringBuilder();
            for (int i = 0; i < toys.Count; i++)
            {
                if (i > 0) sigBuilder.Append('|');
                sigBuilder.Append(toys[i].id);
            }
            string sig = sigBuilder.ToString();

            if (sig != _toyLayoutSig)
            {
                _toyLayoutSig = sig;
                for (int i = _toyDockRow.childCount - 1; i >= 0; i--)
                {
                    var old = _toyDockRow.GetChild(i).gameObject;
                    old.transform.SetParent(null, false);
                    if (Application.isPlaying) Destroy(old);
                    else DestroyImmediate(old);
                }
                _toyEntries.Clear();

                float dockW = 32f + toys.Count * 62f + Mathf.Max(0, toys.Count - 1) * 14f;
                _toyDockRt.sizeDelta = new Vector2(dockW, 80f);

                for (int i = 0; i < toys.Count; i++)
                {
                    var toy = toys[i];
                    var capturedId = toy.id;
                    var capturedKind = toy.kind;

                    var holder = new GameObject("ToyBtn_" + toy.id);
                    holder.transform.SetParent(_toyDockRow, false);
                    var hrt = holder.AddComponent<RectTransform>();
                    hrt.sizeDelta = new Vector2(62f, 62f);
                    var le = holder.AddComponent<LayoutElement>();
                    le.preferredWidth = 62f;
                    le.preferredHeight = 62f;

                    var glowImg = MakeImage("GlowRing", holder.transform, _toyGlowRingSprite, Palette.GoldAccent, false);
                    glowImg.raycastTarget = false;
                    SetRect(glowImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f));
                    glowImg.gameObject.SetActive(false);

                    var btn = MakeButton("Btn", holder.transform, _toyFillSprite, "", 14, Palette.UiInk, () => _game?.ActivateToy(capturedKind, capturedId));
                    var brt = btn.GetComponent<RectTransform>();
                    Stretch(brt);
                    var bgImg = btn.GetComponent<Image>();
                    bgImg.color = toy.color;

                    var iconImg = MakeImage("Icon", btn.transform, _iconSlideSprite, Palette.PureWhite, false);
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    SetRect(iconImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));

                    _toyEntries.Add(new ToyBtnEntry
                    {
                        id = toy.id,
                        kind = toy.kind,
                        btn = btn,
                        bgImg = bgImg,
                        iconImg = iconImg,
                        glowImg = glowImg,
                        rt = hrt,
                        pulsing = false,
                    });
                }
            }

            for (int i = 0; i < toys.Count && i < _toyEntries.Count; i++)
            {
                var toy = toys[i];
                var entry = _toyEntries[i];
                entry.bgImg.color = toy.color;
                switch (toy.kind)
                {
                    case ToyKind.Elevator:
                        entry.iconImg.sprite = toy.isActive ? _iconDownSprite : _iconUpSprite;
                        break;
                    case ToyKind.SlideBlock:
                        entry.iconImg.sprite = _iconSlideSprite;
                        break;
                    case ToyKind.Bridge:
                        entry.iconImg.sprite = _iconBridgeSprite;
                        break;
                }
                entry.pulsing = toy.playerStandingOn || toy.highlighted;
                entry.glowImg.gameObject.SetActive(entry.pulsing);
                if (!entry.pulsing)
                {
                    entry.glowImg.transform.localScale = Vector3.one;
                    entry.rt.localScale = Vector3.one;
                }
            }
        }

        /// <summary>Switches HUD canvas to ScreenSpaceCamera briefly so offline RenderTexture verification captures HUD + 3D world.</summary>
        public void PreviewShowHudForCapture(Camera cam)
        {
            EnsureBuilt();
            if (_splashPanel != null) _splashPanel.SetActive(false);
            if (_hudPanel != null) _hudPanel.SetActive(true);
            if (_canvas != null && cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 1f;
            }
            if (_game != null) ApplySnapshot(_game.GetSnapshot());
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>Shows the Splash character-picker screen briefly for offline RenderTexture verification.</summary>
        public void PreviewShowSplashForCapture(Camera cam)
        {
            EnsureBuilt();
            if (_hudPanel != null) _hudPanel.SetActive(false);
            if (_dollhouseModal != null) _dollhouseModal.SetActive(false);
            if (_celebrationModal != null) _celebrationModal.SetActive(false);
            if (_splashPanel != null) _splashPanel.SetActive(true);
            if (_canvas != null && cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 1f;
            }
            RefreshHeroSelectors();
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>Shows the transparent 3D Dollhouse overlay briefly for offline RenderTexture verification.</summary>
        public void PreviewShowDollhouseHudForCapture(Camera cam, DollhouseRoom room)
        {
            EnsureBuilt();
            if (_splashPanel != null) _splashPanel.SetActive(false);
            if (_hudPanel != null) _hudPanel.SetActive(false);
            if (_celebrationModal != null) _celebrationModal.SetActive(false);
            if (_dollhouseModal != null) _dollhouseModal.SetActive(true);
            UpdateDollTabVisuals(room);
            if (_canvas != null && cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>Shows the Crown Completion Celebration card briefly for offline RenderTexture verification.</summary>
        public void PreviewShowCelebrationForCapture(Camera cam, DioramaId id)
        {
            EnsureBuilt();
            if (_splashPanel != null) _splashPanel.SetActive(false);
            if (_dollhouseModal != null) _dollhouseModal.SetActive(false);
            if (_hudPanel != null) _hudPanel.SetActive(true);
            ShowCelebration(id);
            if (_canvas != null && cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();
        }

        private Button MakeIconButton(string name, Transform parent, Sprite bg, Sprite icon, float iconSize, Color iconTint, Action onClick)
        {
            var btn = MakeButton(name, parent, bg, "", 14, iconTint, onClick);
            var img = MakeImage("Icon", btn.transform, icon, iconTint, false);
            img.preserveAspect = true;
            img.raycastTarget = false;
            SetRect(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
            return btn;
        }

        // --- UI Helpers ---

        private static Sprite LoadSprite(string name)
        {
            var tex = Resources.Load<Texture2D>("Sprites/" + name);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private GameObject MakePanel(string name, Transform parent, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            return go;
        }

        private Image MakeImage(string name, Transform parent, Sprite sprite, Color tint, bool sliced)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        private Text MakeText(string name, Transform parent, string content, int size, Color color, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        private Button MakeButton(string name, Transform parent, Sprite bg, string label, int fontSize, Color textCol, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = bg;
            img.type = Image.Type.Sliced;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            if (!string.IsNullOrEmpty(label))
            {
                var txt = MakeText("Label", go.transform, label, fontSize, textCol, FontStyle.Bold);
                Stretch(txt.rectTransform);
            }
            return btn;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}

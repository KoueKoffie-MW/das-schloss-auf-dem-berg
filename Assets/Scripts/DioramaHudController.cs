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
        private Sprite _iconSlideVertSprite;
        private Sprite _iconPlay;
        private Sprite _iconOrbitL;
        private Sprite _iconOrbitR;
        private Sprite _cardUnselectedSprite;
        private Sprite _portraitMaskSprite;
        private Sprite _portraitFramePinkSprite;
        private Sprite _portraitFrameGoldSprite;
        private Sprite _portraitFrameSoftSprite;
        private readonly Dictionary<HeroId, GameObject> _splashCheckBadges = new Dictionary<HeroId, GameObject>();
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
        private bool _tvOverscan;
        private bool _badgesVisible;
        private bool _remoteOnlyBadges;

        private readonly List<(GameObject go, Text lbl, string gpText, string tvText)> _adaptiveBadges = new List<(GameObject, Text, string, string)>();
        private Image _focusRingImg;
        private Button _focusedBtn;
        private bool _hudFocusActive;
        private bool _dollFocusActive;
        private readonly List<Button> _focusOrder = new List<Button>();
        private Button _splashPlayBtn;
        private Button _wardCloseBtn;
        private readonly List<Button> _wardOutfitBtns = new List<Button>();
        private readonly List<Button> _parentBtns = new List<Button>();
        private readonly List<Button> _dollBtns = new List<Button>();
        private Button _celebNextBtn;
        private Button _celebStayBtn;
        private Button _wardBtn;
        private Button _hintBtn;
        private Button _twirlBtn;
        private Button _timeBtn;
        private Button _muteBtn;
        private Button _parentBtn;
        private Button _rotLBtn;
        private Button _rotRBtn;
        private GameObject _toyDockBadgeGo;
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
        private Button _dressDismissBtn;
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
            _cardUnselectedSprite = Palette.MakeRoundedSprite(64, 22f, Palette.UiCream, new Color(0.90f, 0.66f, 0.78f, 1f), 3.5f);
            _portraitMaskSprite = Palette.MakeRoundedSprite(64, 20f, Palette.UiCream, Palette.UiCream, 0f);
            _portraitFramePinkSprite = Palette.MakeRoundedSprite(64, 20f, new Color(Palette.UiPinkMid.r, Palette.UiPinkMid.g, Palette.UiPinkMid.b, 0f), Palette.UiPinkMid, 3.8f);
            _portraitFrameGoldSprite = Palette.MakeRoundedSprite(64, 20f, new Color(Palette.GoldAccent.r, Palette.GoldAccent.g, Palette.GoldAccent.b, 0f), Palette.GoldAccent, 4.2f);
            _portraitFrameSoftSprite = Palette.MakeRoundedSprite(64, 20f, new Color(Palette.CastleTrim.r, Palette.CastleTrim.g, Palette.CastleTrim.b, 0f), Palette.CastleTrim, 3.2f);
            _btnPinkSprite    = Palette.MakeRoundedSprite(64, 28f, Palette.UiPinkMid, Palette.PureWhite, 4f);
            _toyFillSprite    = Palette.MakeRoundedSprite(64, 30f, Palette.PureWhite, Palette.PureWhite, 3.5f);
            _toyGlowRingSprite = Palette.MakeRingSprite(72, 6f);
            _iconUpSprite     = Palette.MakeArrowIconSprite(true);
            _iconDownSprite   = Palette.MakeArrowIconSprite(false);
            _iconSlideSprite  = Palette.MakeSlideIconSprite(false);
            _iconSlideVertSprite = Palette.MakeSlideIconSprite(true);
            _iconPlay         = Palette.MakePlayIconSprite();
            _iconOrbitL       = Palette.MakeOrbitIconSprite(false);
            _iconOrbitR       = Palette.MakeOrbitIconSprite(true);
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
            BuildFocusRing(canvasGo.transform);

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
                if (_dressBannerTimer <= 0f)
                    DismissDressBanner();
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
            UpdateFocusRingVisual();
        }

        private void BuildSplash(Transform root)
        {
            _splashPanel = MakePanel("SplashScreen", root, new Color(1f, 0.92f, 0.96f, 0.48f));
            Stretch(_splashPanel.GetComponent<RectTransform>());

            var card = MakeImage("SplashCard", _splashPanel.transform, _cardUnselectedSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 490f));

            var crown = MakeImage("SplashCrown", card.transform, _iconCrown, Palette.GoldAccent, false);
            crown.preserveAspect = true;
            crown.raycastTarget = false;
            SetRect(crown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(40f, 40f));

            var title = MakeText("Title", card.transform, "Das Schloss auf dem Berg", 30, Palette.UiPinkDeep, FontStyle.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(540f, 48f));

            HeroId[] heroes = { HeroId.Ansunet, HeroId.Mathilda };
            string[] labels = { "Ansunet & Hobbi", "Mathilda & Owley" };
            string[] sprites = { "hero_card_ansunet", "hero_card_mathilda" };
            float[] xs = { -138f, 138f };
            _splashHeroImgs.Clear();
            _splashCheckBadges.Clear();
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
                SetRect(hBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), new Vector2(xs[i], 0f), new Vector2(246f, 254f));
                _splashHeroImgs[captured] = hBtn.GetComponent<Image>();

                var portSp = LoadSprite(sprites[i]) ?? LoadSprite("icon-512");
                var port = MakeFramedPortrait("PortraitFrame", hBtn.transform, new Vector2(0.5f, 0.58f), new Vector2(182f, 182f), _portraitFramePinkSprite, Palette.PureWhite);
                port.sprite = portSp;

                var lbl = MakeText("Label", hBtn.transform, labels[i], 20, Palette.UiPinkDeep, FontStyle.Bold);
                lbl.raycastTarget = false;
                SetRect(lbl.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(226f, 36f));

                var starBadge = MakeImage("SelectedStar", hBtn.transform, _circleGoldSprite, Palette.GoldAccent, true);
                starBadge.raycastTarget = false;
                SetRect(starBadge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(34f, 34f));
                var starGlyph = MakeImage("Star", starBadge.transform, _iconStar, Palette.PureWhite, false);
                starGlyph.raycastTarget = false;
                Stretch(starGlyph.rectTransform, 6f);
                _splashCheckBadges[captured] = starBadge.gameObject;
            }
            RefreshHeroSelectors();

            _splashPlayBtn = MakeIconButton("PlayBtn", card.transform, _btnPinkSprite, _iconPlay, 52f, Palette.PureWhite, () =>
            {
                _splashPanel.SetActive(false);
                _hudPanel.SetActive(true);
                _game?.StartGame();
                RefreshFocusTarget();
            });
            SetRect(_splashPlayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.11f), new Vector2(0.5f, 0.11f), Vector2.zero, new Vector2(210f, 74f));
            AddAdaptiveBadge(_splashPlayBtn.transform, "A", "OK", Palette.Hex("#16A34A"), new Vector2(6f, 2f));
        }

        private void RefreshHeroSelectors()
        {
            HeroId cur = _game != null ? _game.SelectedHero : HeroId.Ansunet;
            foreach (var kv in _splashHeroImgs)
            {
                if (kv.Value == null) continue;
                bool sel = kv.Key == cur;
                kv.Value.sprite = sel ? _circlePinkSprite : _cardUnselectedSprite;
                kv.Value.color = sel ? Palette.PureWhite : new Color(0.98f, 0.96f, 0.98f, 1f);
                kv.Value.rectTransform.localScale = Vector3.one;
                if (_splashCheckBadges.TryGetValue(kv.Key, out var badge) && badge != null)
                    badge.SetActive(sel);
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

            // Top-Right: 3 Zero-Reading Island Icon Buttons (spaced cleanly apart from system utilities)
            DioramaId[] idList = { DioramaId.RoseFountain, DioramaId.RainbowElevator, DioramaId.CastleTower };
            Sprite[] zoneIcons = { _iconFlower, _iconRainbow, _iconCastle };
            for (int i = 0; i < 3; i++)
            {
                var captured = idList[i];
                var btn = MakeIconButton("Zone_" + captured, _hudSafeArea, _circleSprite, zoneIcons[i], 34f, Palette.UiPinkDeep, () => _game?.SwitchDiorama(captured));
                float xOff = -(426f - i * 68f);
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(xOff, -44f), new Vector2(58f, 58f));
                var star = MakeImage("Star_" + captured, btn.transform, _iconStar, Palette.GoldAccent, false);
                star.raycastTarget = false;
                SetRect(star.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(22f, 22f));
                star.gameObject.SetActive(false);
                _zoneBtns[captured] = btn;
                _zoneStars[captured] = star.gameObject;
                if (i == 1) AddAdaptiveBadge(btn.transform, "RT", "", Palette.Hex("#EC4899"), new Vector2(-2f, -2f));
            }

            _timeBtn = MakeIconButton("TimeBtn", _hudSafeArea, _circleSprite, _iconSun, 32f, Palette.UiInk, () => _game?.CycleTimeOfDay());
            SetRect(_timeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-180f, -44f), new Vector2(58f, 58f));
            _timeBtnIcon = _timeBtn.transform.Find("Icon").GetComponent<Image>();
            AddAdaptiveBadge(_timeBtn.transform, "LT", "", Palette.Hex("#F59E0B"), new Vector2(-2f, -2f));

            _muteBtn = MakeIconButton("MuteBtn", _hudSafeArea, _circleSprite, _iconSpeakerOn, 32f, Palette.UiInk, () => _game?.ToggleMute());
            SetRect(_muteBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-112f, -44f), new Vector2(58f, 58f));
            _muteBtnIcon = _muteBtn.transform.Find("Icon").GetComponent<Image>();

            _parentBtn = MakeIconButton("ParentBtn", _hudSafeArea, _circleSprite, _iconGear, 32f, Palette.UiInk, () => { });
            SetRect(_parentBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -44f), new Vector2(58f, 58f));
            _parentRing = MakeImage("HoldRing", _parentBtn.transform, _circlePinkSprite, Palette.UiPinkDeep, false);
            _parentRing.type = Image.Type.Filled;
            _parentRing.fillMethod = Image.FillMethod.Radial360;
            _parentRing.fillAmount = 0f;
            _parentRing.raycastTarget = false;
            Stretch(_parentRing.rectTransform);
            var holdTrigger = _parentBtn.gameObject.AddComponent<ParentHoldTrigger>();
            holdTrigger.OnDown = () => { _parentHolding = true; _parentHoldProgress = 0f; };
            holdTrigger.OnUp   = () => { _parentHolding = false; _parentHoldProgress = 0f; if (_parentRing != null) _parentRing.fillAmount = 0f; };
            AddAdaptiveBadge(_parentBtn.transform, "≡", "≡", Palette.Hex("#475569"), new Vector2(-2f, -2f));

            // Bottom-Left: Chunky 90° Rotate Buttons (distinct < / > silhouette vs Twirl!)
            _rotLBtn = MakeButton("RotateLeftBtn", _hudSafeArea, _circlePinkSprite, "<", 32, Palette.UiPinkDeep, () => _game?.RotateCamera(-1));
            SetRect(_rotLBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(52f, 52f), new Vector2(72f, 72f));
            AddAdaptiveBadge(_rotLBtn.transform, "LB", "", Palette.Hex("#7C3AED"), new Vector2(-2f, -2f));

            _rotRBtn = MakeButton("RotateRightBtn", _hudSafeArea, _circlePinkSprite, ">", 32, Palette.UiPinkDeep, () => _game?.RotateCamera(1));
            SetRect(_rotRBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 52f), new Vector2(72f, 72f));
            AddAdaptiveBadge(_rotRBtn.transform, "RB", "▶", Palette.Hex("#7C3AED"), new Vector2(-2f, -2f));

            // Bottom-Right: Zero-Reading Icon Actions (Door, Dress, Wand Hint, Spin)
            _enterCastleBtn = MakeIconButton("EnterCastleBtn", _hudSafeArea, _circleGoldSprite, _iconDoor, 36f, Palette.UiInk, () => _game?.RequestEnterCastle());
            SetRect(_enterCastleBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-296f, 52f), new Vector2(68f, 68f));
            _enterCastleBtn.gameObject.SetActive(false);

            _wardBtn = MakeIconButton("WardrobeBtn", _hudSafeArea, _circleSprite, _iconDress, 36f, Palette.UiPinkDeep, OpenWardrobe);
            SetRect(_wardBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-210f, 52f), new Vector2(68f, 68f));
            AddAdaptiveBadge(_wardBtn.transform, "B", "", Palette.Hex("#DC2626"), new Vector2(-2f, -2f));

            _hintBtn = MakeIconButton("HintBtn", _hudSafeArea, _circleSprite, _iconWand, 36f, Palette.UiInk, () => _game?.SummonFairyHint());
            SetRect(_hintBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-130f, 52f), new Vector2(68f, 68f));
            AddAdaptiveBadge(_hintBtn.transform, "Y", "", Palette.Hex("#D97706"), new Vector2(-2f, -2f));

            _twirlBtn = MakeIconButton("TwirlBtn", _hudSafeArea, _btnPinkSprite, _iconSpin, 38f, Palette.PureWhite, () => _game?.TriggerTwirl());
            SetRect(_twirlBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 52f), new Vector2(68f, 68f));
            AddAdaptiveBadge(_twirlBtn.transform, "A", "OK", Palette.Hex("#16A34A"), new Vector2(-2f, -2f));

            // Bottom-Center: Dedicated Color-Coded Mechanism Control Dock (Slide Blocks, Elevators, Rainbow Bridges)
            var toyDock = MakeImage("ToyDock", _hudSafeArea, _pillSprite, new Color(1f, 1f, 1f, 0.94f), true);
            _toyDockRt = toyDock.rectTransform;
            _toyDockRow = toyDock.transform;
            SetRect(_toyDockRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-34f, 52f), new Vector2(240f, 80f));
            var dockLayout = toyDock.gameObject.AddComponent<HorizontalLayoutGroup>();
            dockLayout.childAlignment = TextAnchor.MiddleCenter;
            dockLayout.spacing = 14f;
            dockLayout.padding = new RectOffset(16, 16, 8, 8);
            dockLayout.childControlWidth = false;
            dockLayout.childControlHeight = false;
            dockLayout.childForceExpandWidth = false;
            dockLayout.childForceExpandHeight = false;
            _toyDockBadgeGo = AddAdaptiveBadge(toyDock.transform, "X", "≡", Palette.Hex("#2563EB"), Vector2.zero, true, true);
            toyDock.gameObject.SetActive(false);
        }

        private void ApplySafeArea(bool force = false)
        {
            if (_hudSafeArea == null) return;
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0) return;
            Rect sa = Screen.safeArea;
            if (_tvOverscan)
            {
                float mx = w * 0.055f;
                float my = h * 0.055f;
                float xMin = Mathf.Max(sa.xMin, mx);
                float yMin = Mathf.Max(sa.yMin, my);
                float xMax = Mathf.Min(sa.xMax, w - mx);
                float yMax = Mathf.Min(sa.yMax, h - my);
                sa = Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin + 10f, xMax), Mathf.Max(yMin + 10f, yMax));
            }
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

            _wardCloseBtn = MakeIconButton("CloseBtn", card.transform, _circlePinkSprite, _iconClose, 26f, Palette.UiPinkDeep, CloseModals);
            SetRect(_wardCloseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -42f), new Vector2(54f, 54f));
            AddAdaptiveBadge(_wardCloseBtn.transform, "B", "BACK", Palette.Hex("#EF4444"), new Vector2(0f, 6f));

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

            _parentBtns.Clear();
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
            _parentBtns.Add(freeBtn);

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
                _parentBtns.Add(lb);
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
            _parentBtns.Add(resetBtn);
            _parentBtns.Add(close);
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
            _dollBtns.Clear();
            for (int i = 0; i < 3; i++)
            {
                var captured = rooms[i];
                var b = MakeIconButton("Room_" + captured, _dollhouseModal.transform, _circleSprite, rIcons[i], 38f, Palette.UiPinkDeep, () => SetDollhouseRoom(captured));
                SetRect(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-92f + i * 92f, -48f), new Vector2(68f, 68f));
                _dollTabImgs[captured] = b.GetComponent<Image>();
                _dollBtns.Add(b);
            }

            // Top-Right: Dress button (change outfit inside the castle!) + Close button
            var dressBtn = MakeIconButton("DollDressBtn", _dollhouseModal.transform, _circleSprite, _iconDress, 34f, Palette.UiPinkDeep, OpenWardrobe);
            SetRect(dressBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -48f), new Vector2(62f, 62f));
            _dollBtns.Add(dressBtn);

            var exitBtn = MakeIconButton("ExitDollhouse", _dollhouseModal.transform, _circlePinkSprite, _iconClose, 30f, Palette.UiPinkDeep, CloseModals);
            SetRect(exitBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -48f), new Vector2(62f, 62f));
            AddAdaptiveBadge(exitBtn.transform, "B", "BACK", Palette.Hex("#EF4444"), new Vector2(0f, 6f));
            _dollBtns.Add(exitBtn);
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

            _celebrationHeroImg = MakeFramedPortrait("HeroPortraitFrame", card.transform, new Vector2(0.5f, 0.54f), new Vector2(190f, 190f), _portraitFrameGoldSprite, Palette.PureWhite);

            // Big icon-driven Next Island / Enter Castle button
            _celebNextBtn = MakeButton("NextIslandBtn", card.transform, _btnPinkSprite, "", 16, Palette.PureWhite, () =>
            {
                _celebrationModal.SetActive(false);
                if (_game != null) _game.ModalOpen = false;
                if (_celebratedIsland == DioramaId.RoseFountain) _game?.SwitchDiorama(DioramaId.RainbowElevator);
                else if (_celebratedIsland == DioramaId.RainbowElevator) _game?.SwitchDiorama(DioramaId.CastleTower);
                else _game?.RequestEnterCastle();
                RefreshFocusTarget();
            });
            SetRect(_celebNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(-46f, 0f), new Vector2(170f, 68f));
            AddAdaptiveBadge(_celebNextBtn.transform, "A", "OK", Palette.Hex("#22C55E"), new Vector2(8f, 6f));
            _celebrationNextIcon = MakeImage("DestIcon", _celebNextBtn.transform, _iconRainbow, Palette.PureWhite, false);
            _celebrationNextIcon.preserveAspect = true;
            _celebrationNextIcon.raycastTarget = false;
            SetRect(_celebrationNextIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, 0f), new Vector2(40f, 40f));
            var arrowIcon = MakeImage("ArrowIcon", _celebNextBtn.transform, _iconNext, Palette.PureWhite, false);
            arrowIcon.preserveAspect = true;
            arrowIcon.raycastTarget = false;
            SetRect(arrowIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, 0f), new Vector2(36f, 36f));

            // Keep exploring checkmark button
            _celebStayBtn = MakeIconButton("StayBtn", card.transform, _circleSprite, _iconCheck, 34f, Palette.UiPinkDeep, () =>
            {
                _celebrationModal.SetActive(false);
                if (_game != null) _game.ModalOpen = false;
                RefreshFocusTarget();
            });
            SetRect(_celebStayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(96f, 0f), new Vector2(68f, 68f));
        }

        private void ShowCelebration(DioramaId id)
        {
            _celebratedIsland = id;
            if (_celebrationModal == null) return;
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            string prefix = (_game != null && _game.SelectedHero == HeroId.Mathilda) ? "mathilda_" : "ansunet_";
            var outfit = _game != null ? _game.GetSnapshot().equippedOutfit : OutfitId.crown_gown;
            _celebrationHeroImg.sprite = LoadSprite(prefix + outfit) ?? LoadSprite(prefix + "starter");
            if (_celebrationNextIcon != null)
                _celebrationNextIcon.sprite = id == DioramaId.RoseFountain ? _iconRainbow : id == DioramaId.RainbowElevator ? _iconCastle : _iconDoor;
            _celebrationModal.SetActive(true);
            SyncModalOpen();
            RefreshFocusTarget();
        }

        private void BuildDressBanner(Transform root)
        {
            _dressBanner = MakePanel("DressBanner", root, Palette.UiOverlayShade);
            Stretch(_dressBanner.GetComponent<RectTransform>());
            _dressBanner.SetActive(false);

            // Tap anywhere on backdrop to dismiss the dress unlock banner immediately.
            var backdropBtn = _dressBanner.AddComponent<Button>();
            backdropBtn.targetGraphic = _dressBanner.GetComponent<Image>();
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(DismissDressBanner);

            var card = MakeImage("Card", _dressBanner.transform, _cardSprite, Palette.PureWhite, true);
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(316f, 368f));

            _dressBannerImg = MakeFramedPortrait("PortraitFrame", card.transform, new Vector2(0.5f, 0.59f), new Vector2(214f, 214f), _portraitFramePinkSprite, Palette.PureWhite);

            _dressDismissBtn = MakeIconButton("DismissBtn", card.transform, _btnPinkSprite, _iconCheck, 30f, Palette.PureWhite, DismissDressBanner);
            SetRect(_dressDismissBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(124f, 54f));
            AddAdaptiveBadge(_dressDismissBtn.transform, "A", "OK", Palette.Hex("#22C55E"), new Vector2(8f, 6f));
        }

        private void OpenWardrobe()
        {
            if (_game == null) return;
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            for (int i = _wardrobeGrid.childCount - 1; i >= 0; i--)
                Destroy(_wardrobeGrid.GetChild(i).gameObject);

            _wardOutfitBtns.Clear();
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
                _wardOutfitBtns.Add(card);
                var sp = LoadSprite(heroPrefix + outfit) ?? LoadSprite("ansunet_" + outfit);
                var img = MakeFramedPortrait("PortraitFrame", card.transform, new Vector2(0.5f, 0.5f), new Vector2(128f, 128f), _portraitFrameSoftSprite, ok ? Palette.PureWhite : Palette.UiOverlayShade);
                img.sprite = sp;
            }
            _wardrobeModal.SetActive(true);
            SyncModalOpen();
            RefreshFocusTarget();
        }

        private void OpenParentModal()
        {
            if (_game == null) return;
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            ApplySnapshot(_game.GetSnapshot());
            _parentModal.SetActive(true);
            SyncModalOpen();
            RefreshFocusTarget();
        }

        private void OpenDollhouse()
        {
            if (_hudPanel != null) _hudPanel.SetActive(false);
            if (_celebrationModal != null) _celebrationModal.SetActive(false);
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            _hudFocusActive = false;
            _dollFocusActive = false;
            _dollhouseModal.SetActive(true);
            _game?.SetDollhouseOpen(true, DollhouseRoom.Salon);
            UpdateDollTabVisuals(DollhouseRoom.Salon);
            _game?.Audio?.PlayVoice("castle_inside", true);
            SyncModalOpen();
            RefreshFocusTarget();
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
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            SyncModalOpen();
            // Closing Wardrobe while inside Dollhouse keeps the player inside the Dollhouse!
            if (wasInDollhouse && _game != null && _game.DollhouseOpen)
            {
                RefreshFocusTarget();
                return;
            }
            _dollFocusActive = false;
            if (_dollhouseModal != null) _dollhouseModal.SetActive(false);
            if (_hudPanel != null && (_splashPanel == null || !_splashPanel.activeSelf)) _hudPanel.SetActive(true);
            if (_game != null) _game.SetDollhouseOpen(false);
            RefreshFocusTarget();
        }

        private void ShowDressBanner(OutfitId id)
        {
            if (IsCelebrationOpen || _dressBanner == null) return;
            string prefix = (_game != null && _game.SelectedHero == HeroId.Mathilda) ? "mathilda_" : "ansunet_";
            _dressBannerImg.sprite = LoadSprite(prefix + id) ?? LoadSprite("ansunet_" + id);
            _dressBanner.SetActive(true);
            _dressBannerTimer = 2.3f;
            SyncModalOpen();
            RefreshFocusTarget();
        }

        private void DismissDressBanner()
        {
            if (_dressBanner != null && _dressBanner.activeSelf)
                _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
            SyncModalOpen();
            RefreshFocusTarget();
        }

        private void SyncModalOpen()
        {
            if (_game != null)
                _game.ModalOpen = IsWardrobeOpen || IsParentOpen || IsCelebrationOpen || IsDressBannerOpen;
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
                    if (old == _toyDockBadgeGo) continue;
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
                if (_toyDockBadgeGo != null) _toyDockBadgeGo.transform.SetAsLastSibling();
            }

            for (int i = 0; i < toys.Count && i < _toyEntries.Count; i++)
            {
                var toy = toys[i];
                var entry = _toyEntries[i];
                Color.RGBToHSV(toy.color, out float hh, out float hs, out float hv);
                entry.bgImg.color = Color.HSVToRGB(hh, Mathf.Max(hs, 0.62f), Mathf.Min(hv, 0.84f));
                switch (toy.kind)
                {
                    case ToyKind.Elevator:
                        entry.iconImg.sprite = toy.isActive ? _iconDownSprite : _iconUpSprite;
                        break;
                    case ToyKind.SlideBlock:
                        entry.iconImg.sprite = toy.isVertical ? _iconSlideVertSprite : _iconSlideSprite;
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
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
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
            if (_dressBanner != null) _dressBanner.SetActive(false);
            _dressBannerTimer = 0f;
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

        private Image MakeFramedPortrait(string name, Transform parent, Vector2 anchor, Vector2 size, Sprite borderSprite, Color imgTint)
        {
            var frameGo = new GameObject(name);
            frameGo.transform.SetParent(parent, false);
            var frt = frameGo.AddComponent<RectTransform>();
            SetRect(frt, anchor, anchor, Vector2.zero, size);

            var maskImg = frameGo.AddComponent<Image>();
            maskImg.sprite = _portraitMaskSprite;
            maskImg.type = Image.Type.Sliced;
            maskImg.color = Palette.PureWhite;
            maskImg.raycastTarget = false;
            var mask = frameGo.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var port = MakeImage("Portrait", frameGo.transform, null, imgTint, false);
            port.preserveAspect = true;
            port.raycastTarget = false;
            Stretch(port.rectTransform, -1f);

            var border = MakeImage(name + "_Border", parent, borderSprite, Palette.PureWhite, true);
            border.raycastTarget = false;
            SetRect(border.rectTransform, anchor, anchor, Vector2.zero, size);

            return port;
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

        /// <summary>Enables or disables TV overscan safe-area inset and adaptive controller/remote button badges.</summary>
        public void SetTvAndControllerState(bool tvOverscan, bool showBadges, bool remoteOnlyBadges)
        {
            EnsureBuilt();
            if (_tvOverscan != tvOverscan)
            {
                _tvOverscan = tvOverscan;
                ApplySafeArea(true);
            }
            if (_badgesVisible != showBadges || _remoteOnlyBadges != remoteOnlyBadges)
            {
                _badgesVisible = showBadges;
                _remoteOnlyBadges = remoteOnlyBadges;
                foreach (var b in _adaptiveBadges)
                {
                    if (b.go == null) continue;
                    string txt = remoteOnlyBadges ? b.tvText : b.gpText;
                    bool vis = showBadges && !string.IsNullOrEmpty(txt);
                    b.go.SetActive(vis);
                    if (vis && b.lbl != null) b.lbl.text = txt;
                }
            }
            RefreshFocusTarget();
        }

        public void PreviewSetBadgesForCapture(bool tvOverscan, bool showBadges, bool remoteOnly, bool showFocusRing = false)
        {
            _hudFocusActive = showFocusRing;
            SetTvAndControllerState(tvOverscan, showBadges, remoteOnly);
            Canvas.ForceUpdateCanvases();
            UpdateFocusRingVisual();
            Canvas.ForceUpdateCanvases();
        }

        public bool IsSplashOpen => _splashPanel != null && _splashPanel.activeSelf;
        public bool IsWardrobeOpen => _wardrobeModal != null && _wardrobeModal.activeSelf;
        public bool IsParentOpen => _parentModal != null && _parentModal.activeSelf;
        public bool IsCelebrationOpen => _celebrationModal != null && _celebrationModal.activeSelf;
        public bool IsDressBannerOpen => _dressBanner != null && _dressBanner.activeSelf;
        public bool IsDollhouseOpen => _dollhouseModal != null && _dollhouseModal.activeSelf;
        public bool IsAnyOverlayOpen => IsSplashOpen || IsWardrobeOpen || IsParentOpen || IsCelebrationOpen || IsDressBannerOpen;
        public bool IsFocusBarActive => (_hudFocusActive && !IsDollhouseOpen && !IsAnyOverlayOpen) || (_dollFocusActive && IsDollhouseOpen && !IsWardrobeOpen);

        public void ToggleMenuFocusBar()
        {
            EnsureBuilt();
            if (IsAnyOverlayOpen) return;
            if (IsDollhouseOpen)
            {
                _dollFocusActive = !_dollFocusActive;
            }
            else
            {
                _hudFocusActive = !_hudFocusActive;
            }
            RefreshFocusTarget();
            _game?.Audio?.PlayChime("tap");
        }

        public void CycleDollhouseRoom(int delta)
        {
            EnsureBuilt();
            if (!IsDollhouseOpen) return;
            int next = ((int)_dollRoom + delta + 3) % 3;
            SetDollhouseRoom((DollhouseRoom)next);
            RefreshFocusTarget();
        }

        public void OpenWardrobeFromInput()
        {
            EnsureBuilt();
            if (IsSplashOpen || IsParentOpen || IsCelebrationOpen) return;
            _hudFocusActive = false;
            _dollFocusActive = false;
            OpenWardrobe();
        }

        public bool HandleBackAction()
        {
            EnsureBuilt();
            if (IsDressBannerOpen)
            {
                DismissDressBanner();
                _game?.Audio?.PlayChime("tap");
                return true;
            }
            if (IsWardrobeOpen || IsParentOpen || IsCelebrationOpen)
            {
                CloseModals();
                _game?.Audio?.PlayChime("tap");
                return true;
            }
            if (_hudFocusActive || _dollFocusActive)
            {
                _hudFocusActive = false;
                _dollFocusActive = false;
                RefreshFocusTarget();
                _game?.Audio?.PlayChime("tap");
                return true;
            }
            if (IsDollhouseOpen)
            {
                CloseModals();
                _game?.Audio?.PlayChime("tap");
                return true;
            }
            return false;
        }

        public void NavigateFocus(Vector2 dir)
        {
            RebuildFocusOrder();
            if (_focusOrder.Count == 0) return;

            if (_focusedBtn == null || !_focusOrder.Contains(_focusedBtn))
            {
                _focusedBtn = _focusOrder[0];
                UpdateFocusRingVisual();
                return;
            }

            if (dir.sqrMagnitude < 0.1f) return;
            Vector2 dNorm = dir.normalized;
            Vector3 curCenter = GetButtonWorldCenter(_focusedBtn);

            Button best = null;
            float bestScore = float.MaxValue;
            foreach (var cand in _focusOrder)
            {
                if (cand == _focusedBtn) continue;
                Vector3 cCenter = GetButtonWorldCenter(cand);
                Vector2 delta = new Vector2(cCenter.x - curCenter.x, cCenter.y - curCenter.y);
                float dist = delta.magnitude;
                if (dist < 1f) continue;
                float align = Vector2.Dot(delta / dist, dNorm);
                if (align <= 0.30f) continue;
                float score = dist * (1.6f - align);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = cand;
                }
            }

            if (best == null)
            {
                int idx = _focusOrder.IndexOf(_focusedBtn);
                int step = (dNorm.x + -dNorm.y) >= 0f ? 1 : -1;
                best = _focusOrder[(idx + step + _focusOrder.Count) % _focusOrder.Count];
            }

            if (best != null && best != _focusedBtn)
            {
                _focusedBtn = best;
                _game?.Audio?.PlayChime("tap");
                UpdateFocusRingVisual();
            }
        }

        public void ConfirmFocused()
        {
            RebuildFocusOrder();
            if (_focusOrder.Count == 0) return;
            if (_focusedBtn == null || !_focusOrder.Contains(_focusedBtn))
                _focusedBtn = _focusOrder[0];
            if (_focusedBtn == null) return;

            if (_focusedBtn == _parentBtn)
            {
                _hudFocusActive = false;
                OpenParentModal();
                return;
            }
            _focusedBtn.onClick?.Invoke();
            RefreshFocusTarget();
        }

        private void RefreshFocusTarget()
        {
            RebuildFocusOrder();
            if (_focusOrder.Count == 0)
            {
                _focusedBtn = null;
                UpdateFocusRingVisual();
                return;
            }
            if (_focusedBtn == null || !_focusOrder.Contains(_focusedBtn))
            {
                if (IsSplashOpen && _splashPlayBtn != null && _focusOrder.Contains(_splashPlayBtn))
                    _focusedBtn = _splashPlayBtn;
                else if (IsDressBannerOpen && _dressDismissBtn != null && _focusOrder.Contains(_dressDismissBtn))
                    _focusedBtn = _dressDismissBtn;
                else if (IsCelebrationOpen && _celebNextBtn != null && _focusOrder.Contains(_celebNextBtn))
                    _focusedBtn = _celebNextBtn;
                else
                    _focusedBtn = _focusOrder[0];
            }
            UpdateFocusRingVisual();
        }

        private void RebuildFocusOrder()
        {
            _focusOrder.Clear();
            void TryAdd(Button b)
            {
                if (b != null && b.gameObject.activeInHierarchy && b.interactable)
                    _focusOrder.Add(b);
            }

            if (IsSplashOpen)
            {
                foreach (var img in _splashHeroImgs.Values)
                    if (img != null) TryAdd(img.GetComponent<Button>());
                TryAdd(_splashPlayBtn);
            }
            else if (IsWardrobeOpen)
            {
                foreach (var img in _wardHeroImgs.Values)
                    if (img != null) TryAdd(img.GetComponent<Button>());
                foreach (var b in _wardOutfitBtns) TryAdd(b);
                TryAdd(_wardCloseBtn);
            }
            else if (IsParentOpen)
            {
                foreach (var b in _parentBtns) TryAdd(b);
            }
            else if (IsCelebrationOpen)
            {
                TryAdd(_celebNextBtn);
                TryAdd(_celebStayBtn);
            }
            else if (IsDressBannerOpen)
            {
                TryAdd(_dressDismissBtn);
            }
            else if (IsDollhouseOpen && _dollFocusActive)
            {
                foreach (var b in _dollBtns) TryAdd(b);
            }
            else if (!IsDollhouseOpen && _hudFocusActive)
            {
                foreach (var entry in _toyEntries) TryAdd(entry.btn);
                TryAdd(_enterCastleBtn);
                TryAdd(_wardBtn);
                TryAdd(_hintBtn);
                TryAdd(_twirlBtn);
                foreach (var zb in _zoneBtns.Values) TryAdd(zb);
                TryAdd(_timeBtn);
                TryAdd(_muteBtn);
                TryAdd(_parentBtn);
                TryAdd(_rotLBtn);
                TryAdd(_rotRBtn);
            }
        }

        private static Vector3 GetButtonWorldCenter(Button btn)
        {
            var rt = btn.GetComponent<RectTransform>();
            return rt != null ? rt.TransformPoint(rt.rect.center) : btn.transform.position;
        }

        private void BuildFocusRing(Transform root)
        {
            var ringSprite = Palette.MakeRoundedSprite(64, 24f, new Color(Palette.GoldAccent.r, Palette.GoldAccent.g, Palette.GoldAccent.b, 0f), Palette.GoldAccent, 6.5f);
            _focusRingImg = MakeImage("ControllerFocusRing", root, ringSprite, Palette.PureWhite, true);
            _focusRingImg.raycastTarget = false;
            _focusRingImg.gameObject.SetActive(false);
        }

        public void SetCaptureUiLayer(bool enableUiLayer)
        {
            if (_canvas == null) return;
            int targetLayer = enableUiLayer ? 5 : 0;
            if (_canvas.gameObject.layer != targetLayer)
                SetLayerRecursive(_canvas.gameObject, targetLayer);
        }

        public void SetCaptureCamera(Camera cam)
        {
            if (_canvas == null || cam == null) return;
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 1f;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        private void UpdateFocusRingVisual()
        {
            if (_focusRingImg == null) return;
            bool show = _focusedBtn != null
                && _focusedBtn.gameObject.activeInHierarchy
                && (_badgesVisible || IsFocusBarActive || IsAnyOverlayOpen);
            if (!_badgesVisible && !_hudFocusActive && !_dollFocusActive) show = false;
            if (!show)
            {
                if (_focusRingImg.gameObject.activeSelf) _focusRingImg.gameObject.SetActive(false);
                if (_canvas != null && _focusRingImg.transform.parent != _canvas.transform)
                    _focusRingImg.transform.SetParent(_canvas.transform, false);
                return;
            }

            if (_focusRingImg.transform.parent != _focusedBtn.transform)
            {
                _focusRingImg.transform.SetParent(_focusedBtn.transform, false);
                var rrt = _focusRingImg.rectTransform;
                rrt.anchorMin = Vector2.zero;
                rrt.anchorMax = Vector2.one;
                rrt.offsetMin = new Vector2(-8f, -8f);
                rrt.offsetMax = new Vector2(8f, 8f);
                _focusRingImg.gameObject.layer = _focusedBtn.gameObject.layer;
            }
            if (!_focusRingImg.gameObject.activeSelf) _focusRingImg.gameObject.SetActive(true);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.045f;
            _focusRingImg.transform.localScale = Vector3.one * pulse;
            _focusRingImg.transform.SetAsLastSibling();
        }

        private GameObject AddAdaptiveBadge(Transform parent, string gpText, string tvText, Color bgCol, Vector2 offset, bool ignoreLayout = false, bool topCenter = false)
        {
            var badgeSprite = Palette.MakeRoundedSprite(64, 22f, bgCol, Palette.PureWhite, 4.5f);
            var badge = MakeImage("Badge_" + gpText, parent, badgeSprite, Palette.PureWhite, true);
            badge.raycastTarget = false;
            var rt = badge.rectTransform;
            float w = Mathf.Max(34f, Mathf.Max(gpText.Length, tvText.Length) * 10f + 18f);
            if (topCenter)
                SetRect(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 6f) + offset, new Vector2(w, 24f));
            else
                SetRect(rt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -4f) + offset, new Vector2(w, 24f));
            if (ignoreLayout)
            {
                var le = badge.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
            }
            var lbl = MakeText("Txt", badge.transform, gpText, 13, Palette.PureWhite, FontStyle.Bold);
            lbl.raycastTarget = false;
            Stretch(lbl.rectTransform);
            badge.gameObject.SetActive(false);
            _adaptiveBadges.Add((badge.gameObject, lbl, gpText, tvText));
            return badge.gameObject;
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

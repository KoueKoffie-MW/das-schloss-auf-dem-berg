using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Schloss
{
    /// <summary>
    /// Unified Unity Input System + NVIDIA Shield TV Remote controller.
    /// Supports Bluetooth Gamepads (Shield Controller, Switch Pro, Xbox, PlayStation),
    /// the 5-button NVIDIA Shield TV Remote (D-Pad, OK/DPAD_CENTER, Play/Pause, Menu, Back),
    /// and desktop Keyboard controls without altering pure touch UX on phones/tablets.
    /// </summary>
    public class DioramaInputController : MonoBehaviour
    {
        [SerializeField] private DioramaGameController _game;
        [SerializeField] private DioramaHudController _hud;
        [SerializeField] private CastleDollhouse3D _dollhouse;
        [SerializeField] private DioramaCameraRig _camRig;

        public bool IsTvMode { get; private set; }
        public bool IsGamepadConnected => Gamepad.current != null;

        private readonly Queue<string> _tvKeyQueue = new Queue<string>();
        private readonly object _tvLock = new object();
        private bool _tvKeySeen;
        private bool _prevL2Down;
        private bool _prevR2Down;
        private Vector2Int _lastNavDir;
        private float _navRepeatTimer;
        private bool _initialized;

        public void InjectReferences(DioramaGameController game, DioramaHudController hud, CastleDollhouse3D dollhouse, DioramaCameraRig camRig)
        {
            _game = game;
            _hud = hud;
            _dollhouse = dollhouse;
            _camRig = camRig;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            if (_game == null) _game = GetComponent<DioramaGameController>();
            if (_hud == null) _hud = GetComponent<DioramaHudController>();
            if (_dollhouse == null) _dollhouse = GetComponent<CastleDollhouse3D>();
            if (_camRig == null && Camera.main != null) _camRig = Camera.main.GetComponent<DioramaCameraRig>();
            IsTvMode = DetectAndroidTvDevice();
        }

        /// <summary>Called via UnityPlayer.UnitySendMessage("GameRoot", "OnAndroidTvKey", keyName) from SchlossTvActivity.</summary>
        public void OnAndroidTvKey(string keyName)
        {
            if (string.IsNullOrEmpty(keyName)) return;
            lock (_tvLock)
            {
                _tvKeyQueue.Enqueue(keyName);
            }
        }

        private static bool DetectAndroidTvDevice()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return false;

                using var uiModeMgr = activity.Call<AndroidJavaObject>("getSystemService", "uimode");
                if (uiModeMgr != null && uiModeMgr.Call<int>("getCurrentModeType") == 4) // UI_MODE_TYPE_TELEVISION
                    return true;

                using var pm = activity.Call<AndroidJavaObject>("getPackageManager");
                if (pm != null && pm.Call<bool>("hasSystemFeature", "android.software.leanback"))
                    return true;
            }
            catch
            {
                // Non-TV or restricted runtime fallback
            }
#endif
            return false;
        }

        private static void MoveAndroidAppToBackground()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                activity?.Call("moveAppToBackground");
            }
            catch
            {
                Application.Quit();
            }
#endif
        }

        private void Update()
        {
            EnsureInitialized();
            if (_game == null || _hud == null) return;
            if (_camRig == null && Camera.main != null) _camRig = Camera.main.GetComponent<DioramaCameraRig>();

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            bool tvOk = false, tvMenu = false, tvPlayPause = false, tvBack = false;
            lock (_tvLock)
            {
                while (_tvKeyQueue.Count > 0)
                {
                    _tvKeySeen = true;
                    IsTvMode = true;
                    switch (_tvKeyQueue.Dequeue())
                    {
                        case "DPAD_CENTER": tvOk = true; break;
                        case "MENU": tvMenu = true; break;
                        case "MEDIA_PLAY_PAUSE": tvPlayPause = true; break;
                        case "BACK": tvBack = true; break;
                    }
                }
            }

            var gp = Gamepad.current;
            var kb = Keyboard.current;

            bool hasGamepad = gp != null;
            bool showBadges = hasGamepad || IsTvMode || _tvKeySeen;
            bool remoteOnly = !hasGamepad && (IsTvMode || _tvKeySeen);
            _hud.SetTvAndControllerState(IsTvMode, showBadges, remoteOnly);

            // Gather analog + digital directional input
            Vector2 moveVec = Vector2.zero;
            Vector2 lookVec = Vector2.zero;
            if (gp != null)
            {
                Vector2 ls = gp.leftStick.ReadValue();
                if (ls.magnitude > 0.24f) moveVec += ls;
                Vector2 dp = gp.dpad.ReadValue();
                if (dp.sqrMagnitude > 0.04f) moveVec += dp;
                Vector2 rs = gp.rightStick.ReadValue();
                if (rs.magnitude > 0.18f) lookVec = rs;
            }
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) moveVec.x -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) moveVec.x += 1f;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) moveVec.y += 1f;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) moveVec.y -= 1f;
            }
            if (moveVec.sqrMagnitude > 1f) moveVec.Normalize();

            // Gather discrete button edge events
            bool okPressed = tvOk
                || (gp != null && gp.buttonSouth.wasPressedThisFrame)
                || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame));

            bool gpEastPressed = gp != null && gp.buttonEast.wasPressedThisFrame;
            bool rawBackPressed = tvBack || (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame));

            bool menuPressed = tvMenu
                || (gp != null && gp.startButton.wasPressedThisFrame)
                || (kb != null && (kb.contextMenuKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame));

            bool playPausePressed = tvPlayPause
                || (kb != null && (kb.mediaPlayPause.wasPressedThisFrame || kb.pKey.wasPressedThisFrame));

            bool westPressed = (gp != null && gp.buttonWest.wasPressedThisFrame)
                || (kb != null && kb.xKey.wasPressedThisFrame);
            bool northPressed = (gp != null && gp.buttonNorth.wasPressedThisFrame)
                || (kb != null && (kb.yKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame));

            bool l1Pressed = (gp != null && gp.leftShoulder.wasPressedThisFrame)
                || (kb != null && kb.qKey.wasPressedThisFrame);
            bool r1Pressed = (gp != null && gp.rightShoulder.wasPressedThisFrame)
                || (kb != null && kb.eKey.wasPressedThisFrame);

            bool l2Down = gp != null && gp.leftTrigger.ReadValue() > 0.55f;
            bool r2Down = gp != null && gp.rightTrigger.ReadValue() > 0.55f;
            bool l2Pressed = (l2Down && !_prevL2Down) || (kb != null && kb.tKey.wasPressedThisFrame);
            bool r2Pressed = (r2Down && !_prevR2Down) || (kb != null && kb.nKey.wasPressedThisFrame);
            _prevL2Down = l2Down;
            _prevR2Down = r2Down;

            bool selectPressed = (gp != null && gp.selectButton.wasPressedThisFrame)
                || (kb != null && kb.hKey.wasPressedThisFrame);

            // 1. Splash or Modal Overlays (UI Focus Navigation)
            if (_hud.IsAnyOverlayOpen)
            {
                HandleUiNavigation(moveVec, dt);
                if (okPressed)
                {
                    _hud.ConfirmFocused();
                    return;
                }
                if (rawBackPressed || gpEastPressed)
                {
                    if (_hud.IsSplashOpen && tvBack)
                    {
                        MoveAndroidAppToBackground();
                        return;
                    }
                    _hud.HandleBackAction();
                    return;
                }
                return;
            }

            // 2. ToyDock / HUD Focus Bar or Dollhouse HUD Focus Bar
            if (_hud.IsFocusBarActive)
            {
                HandleUiNavigation(moveVec, dt);
                if (okPressed)
                {
                    _hud.ConfirmFocused();
                    return;
                }
                if (menuPressed || rawBackPressed || gpEastPressed)
                {
                    _hud.HandleBackAction();
                    return;
                }
                return;
            }

            _lastNavDir = Vector2Int.zero;
            _navRepeatTimer = 0f;

            // Camera Right Stick orbit applies in both World and Dollhouse
            if (_camRig != null && lookVec.sqrMagnitude > 0.01f)
                _camRig.ApplyControllerOrbit(lookVec, dt);

            // 3. 3D Castle Dollhouse Mode
            if (_game.DollhouseOpen)
            {
                if (menuPressed) { _hud.ToggleMenuFocusBar(); return; }
                if (rawBackPressed || gpEastPressed) { _hud.HandleBackAction(); return; }
                if (westPressed || (kb != null && kb.cKey.wasPressedThisFrame)) { _hud.OpenWardrobeFromInput(); return; }
                if (l1Pressed) { CycleDollhouseRoom(-1); return; }
                if (r1Pressed || r2Pressed || playPausePressed || northPressed) { CycleDollhouseRoom(1); return; }
                if (l2Pressed) { _game.CycleTimeOfDay(); return; }
                if (selectPressed)
                {
                    _game.SwitchToNextHero();
                    _dollhouse?.RefreshHero(_game.SelectedHero, _game.GetSnapshot().equippedOutfit);
                    return;
                }
                if (okPressed) { _game.TryInteractContext(); return; }
                if (moveVec.sqrMagnitude > 0.01f)
                    _dollhouse?.MoveHeroDirect(CameraRelativeWorldDir(moveVec), dt);
                return;
            }

            // 4. World Diorama Gameplay
            if (menuPressed) { _hud.ToggleMenuFocusBar(); return; }
            if (rawBackPressed) { _hud.HandleBackAction(); return; }
            if (gpEastPressed || (kb != null && kb.cKey.wasPressedThisFrame)) { _hud.OpenWardrobeFromInput(); return; }
            if (okPressed) { _game.TryInteractContext(); return; }
            if (westPressed) { _game.CycleAndActivateToy(); return; }
            if (northPressed) { _game.SummonFairyHint(); return; }
            if (l1Pressed) { _game.RotateCamera(-1); return; }
            if (r1Pressed || playPausePressed) { _game.RotateCamera(1); return; }
            if (l2Pressed) { _game.CycleTimeOfDay(); return; }
            if (r2Pressed) { _game.SwitchToNextDiorama(); return; }
            if (selectPressed) { _game.SwitchToNextHero(); return; }

            if (moveVec.sqrMagnitude > 0.01f)
                _game.MoveHeroDirect(CameraRelativeWorldDir(moveVec), dt);
        }

        private void HandleUiNavigation(Vector2 moveVec, float dt)
        {
            Vector2Int dir = Vector2Int.zero;
            if (Mathf.Abs(moveVec.x) >= Mathf.Abs(moveVec.y))
            {
                if (moveVec.x > 0.5f) dir = Vector2Int.right;
                else if (moveVec.x < -0.5f) dir = Vector2Int.left;
            }
            else
            {
                if (moveVec.y > 0.5f) dir = Vector2Int.up;
                else if (moveVec.y < -0.5f) dir = Vector2Int.down;
            }

            if (dir == Vector2Int.zero)
            {
                _lastNavDir = Vector2Int.zero;
                _navRepeatTimer = 0f;
                return;
            }

            if (dir != _lastNavDir)
            {
                _lastNavDir = dir;
                _navRepeatTimer = 0.36f;
                _hud.NavigateFocus(dir);
            }
            else
            {
                _navRepeatTimer -= dt;
                if (_navRepeatTimer <= 0f)
                {
                    _navRepeatTimer = 0.16f;
                    _hud.NavigateFocus(dir);
                }
            }
        }

        private void CycleDollhouseRoom(int delta)
        {
            _hud?.CycleDollhouseRoom(delta);
        }

        private Vector2 CameraRelativeWorldDir(Vector2 stick)
        {
            Camera cam = Camera.main;
            if (cam == null) return stick.normalized;
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = new Vector3(-1f, 0f, -1f);
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 world = right * stick.x + fwd * stick.y;
            return new Vector2(world.x, world.z).normalized;
        }
    }
}

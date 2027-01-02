using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Schloss
{
    /// <summary>
    /// Smooth Captain Toad spherical orbit camera rig using the Unity Input System.
    /// Features DPI-normalized touch deadzone (~4.6mm) and orbit sensitivity, gentle inertia,
    /// closer hero-follow framing, brief mechanism focus, and 3D Cutaway Dollhouse camera mode.
    /// </summary>
    public class DioramaCameraRig : MonoBehaviour
    {
        public Action<Vector2> OnTapScreen;
        public Func<bool> IsInteractionBlocked;

        public float AzimuthRad { get; private set; } = Mathf.PI * 0.25f;
        private float _targetAzimuth = Mathf.PI * 0.25f;
        private float _polarRad = 0.88f;
        private float _targetPolar = 0.88f;
        private float _distance = 13.4f;
        private float _targetDistance = 13.4f;
        private float _targetY = 1.45f;
        private float _shakeTimer;

        private Vector3 _heroWorldPos;
        private Vector3 _currentLookTarget = new Vector3(0f, 1.45f, 0f);
        private Vector3 _focusPoint;
        private float _focusTimer;

        private bool _dollhouseMode;
        private Vector3 _dollCenter;

        private float _azVel;
        private float _lastDragAz;
        private float _lastDragTime;

        private bool _pointerDown;
        private bool _dragMoved;
        private Vector2 _startPos;
        private float _startAz;
        private float _startPol;
        private float _lastPinchDist;
        private int _downPointerId = -1;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        private static float GetTapDeadzonePx()
        {
            float dpi = Screen.dpi > 40f ? Screen.dpi : 0f;
            if (dpi > 0f) return Mathf.Clamp(dpi * 0.18f, 18f, 96f); // ~4.6 mm physical slop
            return Mathf.Max(22f, Screen.height * 0.036f);
        }

        private static float GetAzSens() => 4.2f / Mathf.Max(480f, Screen.height);
        private static float GetPolSens() => 2.6f / Mathf.Max(480f, Screen.height);

        public void SetFramingForDiorama(DioramaId id)
        {
            if (id == DioramaId.CastleTower)
            {
                _targetY = 3.55f;
                _targetDistance = 24.0f;
            }
            else if (id == DioramaId.RainbowElevator)
            {
                _targetY = 1.90f;
                _targetDistance = 15.2f;
            }
            else
            {
                _targetY = 1.45f;
                _targetDistance = 13.4f;
            }
            _focusTimer = 0f;
            _azVel = 0f;
        }

        public float TargetDistance => _targetDistance;
        public float MinDistance => _dollhouseMode ? 5.2f : 8.5f;
        public float MaxDistance => _dollhouseMode ? 10.2f : 28.0f;

        public void ApplyZoomDelta(float deltaDistance)
        {
            _targetDistance = Mathf.Clamp(_targetDistance + deltaDistance, MinDistance, MaxDistance);
        }

        public void SnapImmediate()
        {
            AzimuthRad = _targetAzimuth;
            _polarRad = _targetPolar;
            _distance = _targetDistance;
            _currentLookTarget = ComputeDesiredLookTarget();
            ApplyTransform(0f);
        }

        public void SetHeroWorldPosition(Vector3 heroPos)
        {
            _heroWorldPos = heroPos;
        }

        public void SetDollhouseMode(bool active, Vector3 center, float dist = 7.4f, float polar = 1.06f, float az = 0.28f)
        {
            _dollhouseMode = active;
            _dollCenter = center;
            _azVel = 0f;
            _focusTimer = 0f;
            if (active)
            {
                _targetDistance = dist;
                _targetPolar = polar;
                _targetAzimuth = az;
                SnapImmediate();
            }
            else
            {
                _targetPolar = 0.88f;
                _targetAzimuth = Mathf.PI * 0.25f;
            }
        }

        public void RotateBySteps(int deltaSteps)
        {
            _azVel = 0f;
            _targetAzimuth += deltaSteps * (Mathf.PI * 0.5f);
        }

        public void ApplyControllerOrbit(Vector2 stick, float dt)
        {
            if (stick.sqrMagnitude < 0.01f) return;
            _azVel = 0f;
            float az = _targetAzimuth + stick.x * 2.1f * dt;
            float pol = _targetPolar - stick.y * 1.15f * dt;
            if (_dollhouseMode)
            {
                az = Mathf.Clamp(az, -0.68f, 0.68f);
                pol = Mathf.Clamp(pol, 0.78f, 1.26f);
            }
            else
            {
                pol = Mathf.Clamp(pol, 0.50f, 1.06f);
            }
            _targetAzimuth = az;
            _targetPolar = pol;
        }

        public void NudgeTowardWorldPoint(Vector3 wp)
        {
            float desiredAz = Mathf.Atan2(wp.x, wp.z);
            float diff = Mathf.Atan2(Mathf.Sin(desiredAz - _targetAzimuth), Mathf.Cos(desiredAz - _targetAzimuth));
            if (Mathf.Abs(diff) > 1.25f)
            {
                _azVel = 0f;
                _targetAzimuth += Mathf.Sign(diff) * (Mathf.PI * 0.5f);
            }
        }

        public void FocusBrieflyOn(Vector3 wp, float duration = 1.35f)
        {
            NudgeTowardWorldPoint(wp);
            _focusPoint = wp;
            _focusTimer = Mathf.Max(_focusTimer, duration);
        }

        public void Shake(float duration = 0.25f)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private Vector3 ComputeDesiredLookTarget()
        {
            if (_dollhouseMode) return _dollCenter;
            Vector3 islandCenter = new Vector3(0f, _targetY, 0f);
            Vector3 heroBiased = Vector3.Lerp(islandCenter, _heroWorldPos + Vector3.up * 0.65f, 0.35f);
            if (_focusTimer > 0f)
                return Vector3.Lerp(heroBiased, _focusPoint, 0.55f);
            return heroBiased;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool blocked = IsInteractionBlocked != null && IsInteractionBlocked();
            if (!blocked)
            {
                HandleTouchInput();
                HandleMouseInput();
            }
            else
            {
                _pointerDown = false;
                _lastPinchDist = 0f;
                _azVel = 0f;
            }

            if (!_pointerDown && Mathf.Abs(_azVel) > 0.005f)
            {
                _targetAzimuth += _azVel * dt;
                _azVel *= Mathf.Exp(-dt * 5.5f);
                if (_dollhouseMode) _targetAzimuth = Mathf.Clamp(_targetAzimuth, -0.68f, 0.68f);
            }

            if (_focusTimer > 0f)
                _focusTimer = Mathf.Max(0f, _focusTimer - dt);

            float k = Mathf.Clamp01(dt * 8.5f);
            AzimuthRad = Mathf.Lerp(AzimuthRad, _targetAzimuth, k);
            _polarRad = Mathf.Lerp(_polarRad, _targetPolar, k);
            _distance = Mathf.Lerp(_distance, _targetDistance, k);
            _currentLookTarget = Vector3.Lerp(_currentLookTarget, ComputeDesiredLookTarget(), Mathf.Clamp01(dt * 5.0f));

            float shake = 0f;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                shake = Mathf.Sin(Time.unscaledTime * 55f) * 0.11f * _shakeTimer;
            }

            ApplyTransform(shake);
        }

        private void ApplyTransform(float shake)
        {
            Vector3 look = _currentLookTarget;
            Vector3 camPos = new Vector3(
                look.x + Mathf.Sin(_polarRad) * Mathf.Sin(AzimuthRad) * _distance + shake,
                look.y + Mathf.Cos(_polarRad) * _distance,
                look.z + Mathf.Sin(_polarRad) * Mathf.Cos(AzimuthRad) * _distance
            );
            transform.position = camPos;
            transform.LookAt(look);
        }

        private void ApplyDragDelta(Vector2 delta)
        {
            float az = _startAz + delta.x * GetAzSens();
            float pol = _startPol + delta.y * GetPolSens();
            if (_dollhouseMode)
            {
                az = Mathf.Clamp(az, -0.68f, 0.68f);
                pol = Mathf.Clamp(pol, 0.78f, 1.26f);
            }
            else
            {
                pol = Mathf.Clamp(pol, 0.50f, 1.06f);
            }
            float now = Time.unscaledTime;
            float dtDrag = now - _lastDragTime;
            if (dtDrag > 0.005f && dtDrag < 0.25f)
                _azVel = Mathf.Clamp((az - _lastDragAz) / dtDrag, -3.5f, 3.5f);
            _lastDragAz = az;
            _lastDragTime = now;
            _targetAzimuth = az;
            _targetPolar = pol;
        }

        private void HandleTouchInput()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                _pointerDown = false;
                _azVel = 0f;
                float d = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (_lastPinchDist > 1f && d > 1f)
                {
                    float pinchSens = 8.5f / Mathf.Max(480f, Screen.height);
                    ApplyZoomDelta(-(d - _lastPinchDist) * pinchSens);
                }
                _lastPinchDist = d;
                return;
            }
            _lastPinchDist = 0f;

            if (touches.Count == 1)
            {
                var t = touches[0];
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (IsOverUi(t.touchId)) return;
                    _pointerDown = true;
                    _downPointerId = t.touchId;
                    _dragMoved = false;
                    _azVel = 0f;
                    _startPos = t.screenPosition;
                    _startAz = _targetAzimuth;
                    _startPol = _targetPolar;
                    _lastDragAz = _targetAzimuth;
                    _lastDragTime = Time.unscaledTime;
                }
                else if (_pointerDown && t.touchId == _downPointerId &&
                         (t.phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                          t.phase == UnityEngine.InputSystem.TouchPhase.Stationary))
                {
                    Vector2 delta = t.screenPosition - _startPos;
                    if (delta.magnitude > GetTapDeadzonePx()) _dragMoved = true;
                    if (_dragMoved) ApplyDragDelta(delta);
                }
                else if (_pointerDown && t.touchId == _downPointerId &&
                         (t.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                          t.phase == UnityEngine.InputSystem.TouchPhase.Canceled))
                {
                    bool tap = !_dragMoved && t.phase == UnityEngine.InputSystem.TouchPhase.Ended;
                    _pointerDown = false;
                    _downPointerId = -1;
                    if (tap) OnTapScreen?.Invoke(t.screenPosition);
                }
            }
        }

        private void HandleMouseInput()
        {
            if (Touch.activeTouches.Count > 0) return;
            var mouse = Mouse.current;
            if (mouse == null) return;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUi(-1))
            {
                ApplyZoomDelta(-scroll * 0.01f);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (IsOverUi(-1)) return;
                _pointerDown = true;
                _dragMoved = false;
                _azVel = 0f;
                _startPos = mouse.position.ReadValue();
                _startAz = _targetAzimuth;
                _startPol = _targetPolar;
                _lastDragAz = _targetAzimuth;
                _lastDragTime = Time.unscaledTime;
            }
            else if (_pointerDown && mouse.leftButton.isPressed)
            {
                Vector2 delta = mouse.position.ReadValue() - _startPos;
                if (delta.magnitude > Mathf.Min(16f, GetTapDeadzonePx() * 0.6f)) _dragMoved = true;
                if (_dragMoved) ApplyDragDelta(delta);
            }
            else if (_pointerDown && mouse.leftButton.wasReleasedThisFrame)
            {
                bool tap = !_dragMoved;
                Vector2 pos = mouse.position.ReadValue();
                _pointerDown = false;
                if (tap) OnTapScreen?.Invoke(pos);
            }
        }

        private static bool IsOverUi(int pointerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject();
        }
    }
}

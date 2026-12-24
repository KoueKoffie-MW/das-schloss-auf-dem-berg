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
    /// Supports 1-finger touch drag / mouse drag to orbit, 2-finger pinch / scroll wheel to zoom,
    /// chunky 90-degree snap buttons, and tap callbacks ignoring UI clicks.
    /// </summary>
    public class DioramaCameraRig : MonoBehaviour
    {
        public Action<Vector2> OnTapScreen;
        public Func<bool> IsInteractionBlocked;

        public float AzimuthRad { get; private set; } = Mathf.PI * 0.25f;
        private float _targetAzimuth = Mathf.PI * 0.25f;
        private float _polarRad = 0.90f;
        private float _targetPolar = 0.90f;
        private float _distance = 17.5f;
        private float _targetDistance = 17.5f;
        private float _targetY = 1.65f;
        private float _shakeTimer;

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

        public void SetFramingForDiorama(DioramaId id)
        {
            if (id == DioramaId.CastleTower)
            {
                _targetY = 2.45f;
                _targetDistance = 20.5f;
            }
            else if (id == DioramaId.RainbowElevator)
            {
                _targetY = 2.0f;
                _targetDistance = 18.8f;
            }
            else
            {
                _targetY = 1.55f;
                _targetDistance = 16.5f;
            }
            _distance = _targetDistance;
        }

        public void RotateBySteps(int deltaSteps)
        {
            _targetAzimuth += deltaSteps * (Mathf.PI * 0.5f);
        }

        public void NudgeTowardWorldPoint(Vector3 wp)
        {
            float desiredAz = Mathf.Atan2(wp.x, wp.z);
            float diff = Mathf.Atan2(Mathf.Sin(desiredAz - _targetAzimuth), Mathf.Cos(desiredAz - _targetAzimuth));
            if (Mathf.Abs(diff) > 1.35f)
            {
                _targetAzimuth += Mathf.Sign(diff) * (Mathf.PI * 0.5f);
            }
        }

        public void Shake(float duration = 0.25f)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Update()
        {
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
            }

            float k = Mathf.Clamp01(Time.unscaledDeltaTime * 8.5f);
            AzimuthRad = Mathf.Lerp(AzimuthRad, _targetAzimuth, k);
            _polarRad = Mathf.Lerp(_polarRad, _targetPolar, k);
            _distance = Mathf.Lerp(_distance, _targetDistance, k);

            float shake = 0f;
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.unscaledDeltaTime);
                shake = Mathf.Sin(Time.unscaledTime * 55f) * 0.11f * _shakeTimer;
            }

            Vector3 camPos = new Vector3(
                Mathf.Sin(_polarRad) * Mathf.Sin(AzimuthRad) * _distance + shake,
                Mathf.Cos(_polarRad) * _distance + _targetY,
                Mathf.Sin(_polarRad) * Mathf.Cos(AzimuthRad) * _distance
            );
            transform.position = camPos;
            transform.LookAt(new Vector3(0f, _targetY, 0f));
        }

        private void HandleTouchInput()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                _pointerDown = false;
                float d = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (_lastPinchDist > 1f && d > 1f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - (d - _lastPinchDist) * 0.028f, 10.5f, 24.5f);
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
                    _startPos = t.screenPosition;
                    _startAz = _targetAzimuth;
                    _startPol = _targetPolar;
                }
                else if (_pointerDown && t.touchId == _downPointerId &&
                         (t.phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                          t.phase == UnityEngine.InputSystem.TouchPhase.Stationary))
                {
                    Vector2 delta = t.screenPosition - _startPos;
                    if (delta.magnitude > 16f) _dragMoved = true;
                    if (_dragMoved)
                    {
                        _targetAzimuth = _startAz + delta.x * 0.0085f;
                        _targetPolar = Mathf.Clamp(_startPol - delta.y * 0.0052f, 0.50f, 1.06f);
                    }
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
                _targetDistance = Mathf.Clamp(_targetDistance - scroll * 0.01f, 10.5f, 24.5f);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (IsOverUi(-1)) return;
                _pointerDown = true;
                _dragMoved = false;
                _startPos = mouse.position.ReadValue();
                _startAz = _targetAzimuth;
                _startPol = _targetPolar;
            }
            else if (_pointerDown && mouse.leftButton.isPressed)
            {
                Vector2 delta = mouse.position.ReadValue() - _startPos;
                if (delta.magnitude > 12f) _dragMoved = true;
                if (_dragMoved)
                {
                    _targetAzimuth = _startAz + delta.x * 0.0085f;
                    _targetPolar = Mathf.Clamp(_startPol - delta.y * 0.0052f, 0.50f, 1.06f);
                }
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

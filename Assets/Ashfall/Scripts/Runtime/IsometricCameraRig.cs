using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ashfall.Runtime
{
    /// <summary>
    /// Top-down orthographic isometric camera rig with Desktop WASD/Drag/Scroll/QE and Mobile 1-finger pan + 2-finger pinch zoom.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsometricCameraRig : MonoBehaviour
    {
        public Vector3 target = new Vector3(0f, 0f, 0f);
        public float yawDeg = -45f;
        public float pitchDeg = 38f;
        public float orthoSize = 15f;
        public float minOrthoSize = 7f;
        public float maxOrthoSize = 32f;
        public float panSpeed = 16f;
        public float boundsRadius = 40f;

        private Camera _cam;
        private Vector2 _lastDragPos;
        private bool _dragging;
        private float _lastPinchDist;
        private float _shakeTimer;
        private float _shakeIntensity;

        public Camera CameraRef
        {
            get
            {
                if (_cam == null) _cam = GetComponent<Camera>();
                return _cam;
            }
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = orthoSize;
            _cam.nearClipPlane = -80f;
            _cam.farClipPlane = 220f;
            ApplyTransform();
        }

        public void TriggerShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void ApplyConfig(AshfallVisualConfig cfg)
        {
            if (cfg == null) return;
            orthoSize = cfg.defaultOrthoSize;
            minOrthoSize = cfg.minOrthoSize;
            maxOrthoSize = cfg.maxOrthoSize;
            ApplyTransform();
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            HandleInput(dt);
            ClampTarget();
            ApplyTransform();
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }
        }

        private void HandleInput(float dt)
        {
            Vector3 right = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.right;
            Vector3 forward = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.forward;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float ix = 0f, iz = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ix -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ix += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) iz -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) iz += 1f;
                if (ix != 0f || iz != 0f)
                {
                    float speed = panSpeed * (orthoSize / 15f) * dt;
                    target += (right * ix + forward * iz).normalized * speed;
                }
                if (kb.qKey.isPressed) yawDeg -= 52f * dt;
                if (kb.eKey.isPressed) yawDeg += 52f * dt;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !IsPointerOverUi())
                {
                    orthoSize = Mathf.Clamp(orthoSize - Mathf.Sign(scroll) * 1.4f, minOrthoSize, maxOrthoSize);
                }

                bool dragBtn = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                if (dragBtn && !IsPointerOverUi())
                {
                    Vector2 pos = mouse.position.ReadValue();
                    if (!_dragging) { _dragging = true; _lastDragPos = pos; }
                    else
                    {
                        Vector2 delta = pos - _lastDragPos;
                        _lastDragPos = pos;
                        float scale = (orthoSize * 2f) / Mathf.Max(360f, Screen.height);
                        target -= right * (delta.x * scale);
                        target -= forward * (delta.y * scale * 1.25f);
                    }
                }
                else
                {
                    _dragging = false;
                }
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                int active = 0;
                Vector2 t0 = Vector2.zero, t1 = Vector2.zero;
                for (int i = 0; i < touch.touches.Count; i++)
                {
                    var tc = touch.touches[i];
                    if (tc.press.isPressed)
                    {
                        if (active == 0) t0 = tc.position.ReadValue();
                        else if (active == 1) t1 = tc.position.ReadValue();
                        active++;
                    }
                }
                if (active == 2)
                {
                    float dist = Vector2.Distance(t0, t1);
                    if (_lastPinchDist > 1f)
                    {
                        float diff = _lastPinchDist - dist;
                        orthoSize = Mathf.Clamp(orthoSize + diff * 0.04f, minOrthoSize, maxOrthoSize);
                    }
                    _lastPinchDist = dist;
                    _dragging = false;
                }
                else if (active == 1 && !IsPointerOverUi())
                {
                    _lastPinchDist = 0f;
                    if (!_dragging) { _dragging = true; _lastDragPos = t0; }
                    else
                    {
                        Vector2 delta = t0 - _lastDragPos;
                        _lastDragPos = t0;
                        float scale = (orthoSize * 2f) / Mathf.Max(360f, Screen.height);
                        target -= right * (delta.x * scale);
                        target -= forward * (delta.y * scale * 1.25f);
                    }
                }
                else
                {
                    _lastPinchDist = 0f;
                }
            }
#else
            float lx = Input.GetAxisRaw("Horizontal");
            float lz = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(lx) > 0.01f || Mathf.Abs(lz) > 0.01f)
            {
                float speed = panSpeed * (orthoSize / 15f) * dt;
                target += (right * lx + forward * lz).normalized * speed;
            }
            if (Input.GetKey(KeyCode.Q)) yawDeg -= 52f * dt;
            if (Input.GetKey(KeyCode.E)) yawDeg += 52f * dt;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && !IsPointerOverUi())
            {
                orthoSize = Mathf.Clamp(orthoSize - Mathf.Sign(wheel) * 1.4f, minOrthoSize, maxOrthoSize);
            }
            if ((Input.GetMouseButton(1) || Input.GetMouseButton(2)) && !IsPointerOverUi())
            {
                Vector2 pos = Input.mousePosition;
                if (!_dragging) { _dragging = true; _lastDragPos = pos; }
                else
                {
                    Vector2 delta = pos - _lastDragPos;
                    _lastDragPos = pos;
                    float scale = (orthoSize * 2f) / Mathf.Max(360f, Screen.height);
                    target -= right * (delta.x * scale);
                    target -= forward * (delta.y * scale * 1.25f);
                }
            }
            else
            {
                _dragging = false;
            }
#endif
        }

        private void ClampTarget()
        {
            target.x = Mathf.Clamp(target.x, -boundsRadius, boundsRadius);
            target.z = Mathf.Clamp(target.z, -boundsRadius, boundsRadius);
            target.y = 0f;
        }

        public void ApplyTransform()
        {
            Camera c = CameraRef;
            c.orthographic = true;
            c.orthographicSize = orthoSize;
            Quaternion rot = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -55f);
            Vector3 shake = Vector3.zero;
            if (_shakeTimer > 0f && _shakeIntensity > 0f)
            {
                shake = new Vector3(
                    Random.Range(-_shakeIntensity, _shakeIntensity),
                    Random.Range(-_shakeIntensity, _shakeIntensity) * 0.5f,
                    Random.Range(-_shakeIntensity, _shakeIntensity));
            }
            transform.position = target + offset + shake;
            transform.rotation = rot;
        }
    }
}

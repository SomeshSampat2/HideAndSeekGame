using UnityEngine;
using UnityEngine.EventSystems;

namespace ChromaHide
{
    /// <summary>
    /// Mobile-first input: a floating left joystick, a right-side look drag, and a primary
    /// pointer used by the paint studio. Falls back to keyboard and mouse in the editor.
    /// </summary>
    public class TouchInput : MonoBehaviour
    {
        public Vector2 Move;
        public Vector2 DebugMove;
        public Vector2 LookDelta;
        public bool LookActive;
        public bool PrimaryDown;
        public bool PrimaryPressed;
        public bool PrimaryReleased;
        public Vector2 PrimaryPosition;
        public Vector2 PrimaryStart;
        public Vector2 PrimaryDelta;
        public bool PrimaryMoved;
        public float PinchDelta;
        public bool PinchActive;
        public bool IsTouchDevice;
        public bool IsMobile;
        public bool InvertY;
        public float Sensitivity = 1f;
        public bool PaintMode;

        public Vector2 JoystickCenter;
        public float JoystickRadius = 120f;
        public bool JoystickVisible;

        private int joystickId = -1;
        private Vector2 joystickStart;
        private int lookId = -1;
        private Vector2 lastLook;
        private int paintId = -1;
        private Vector2 lastPaint;
        private float lastPinchDistance = -1f;
        private bool mousePainting;

        public void SetPaintMode(bool paint)
        {
            PaintMode = paint;
            joystickId = -1;
            lookId = -1;
            paintId = -1;
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            PrimaryDown = false;
            PrimaryPressed = false;
            PrimaryReleased = false;
            PrimaryDelta = Vector2.zero;
            PrimaryMoved = false;
            JoystickVisible = false;
            lastPinchDistance = -1f;
            mousePainting = false;
        }

        public void ResetAll()
        {
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            LookActive = false;
            PrimaryDown = false;
            PrimaryPressed = false;
            PrimaryReleased = false;
            PrimaryDelta = Vector2.zero;
            PinchDelta = 0f;
            PinchActive = false;
            joystickId = -1;
            lookId = -1;
            paintId = -1;
            JoystickVisible = false;
            lastPinchDistance = -1f;
            mousePainting = false;
        }

        private void Awake()
        {
            IsMobile = Application.isMobilePlatform || UnityEngine.Input.touchSupported;
            IsTouchDevice = IsMobile;
        }

        private void Update()
        {
            LookDelta = Vector2.zero;
            PrimaryDelta = Vector2.zero;
            PrimaryPressed = false;
            PrimaryReleased = false;
            PinchDelta = 0f;
            PinchActive = false;

            if (Input.touchCount > 0)
            {
                HandleTouches();
            }
            else
            {
                // A finger can lift between frames, so the Ended phase never arrives. Clear the
                // latched ids here or the first stroke would leave the paint pointer stuck.
                FinishTouches();
                HandleMouse();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Escape is consumed by the game manager through its own polling.
            }
        }

        private bool OverUi(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(fingerId);
        }

        private void FinishTouches()
        {
            if (paintId != -1)
            {
                PrimaryDown = false;
                PrimaryReleased = true;
                paintId = -1;
            }
            if (joystickId != -1)
            {
                joystickId = -1;
                Move = Vector2.zero;
                JoystickVisible = false;
            }
            if (lookId != -1)
            {
                lookId = -1;
                LookActive = false;
            }
            lastPinchDistance = -1f;
        }

        private void HandleTouches()
        {
            int active = 0;
            float pinchDist = 0f;
            Vector2 pinchA = Vector2.zero;
            Vector2 pinchB = Vector2.zero;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool overUi = OverUi(touch.fingerId);
                if (touch.phase == TouchPhase.Began)
                {
                    if (overUi) continue;
                    if (PaintMode)
                    {
                        if (paintId == -1)
                        {
                            paintId = touch.fingerId;
                            PrimaryDown = true;
                            PrimaryPressed = true;
                            PrimaryPosition = touch.position;
                            PrimaryStart = touch.position;
                            PrimaryMoved = false;
                            lastPaint = touch.position;
                        }
                    }
                    else
                    {
                        bool leftZone = touch.position.x < Screen.width * 0.44f && touch.position.y < Screen.height * 0.62f;
                        if (joystickId == -1 && leftZone)
                        {
                            joystickId = touch.fingerId;
                            joystickStart = touch.position;
                            JoystickCenter = touch.position;
                            JoystickRadius = Mathf.Max(90f, Screen.height * 0.115f);
                            JoystickVisible = true;
                        }
                        else if (lookId == -1)
                        {
                            lookId = touch.fingerId;
                            lastLook = touch.position;
                            LookActive = true;
                        }
                    }
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    if (touch.fingerId == joystickId)
                    {
                        Vector2 delta = touch.position - joystickStart;
                        float radius = JoystickRadius;
                        if (delta.magnitude > radius) delta = delta.normalized * radius;
                        Move = delta / radius;
                    }
                    else if (touch.fingerId == lookId)
                    {
                        LookDelta += (touch.position - lastLook) * Sensitivity;
                        lastLook = touch.position;
                    }
                    else if (touch.fingerId == paintId)
                    {
                        Vector2 delta = touch.position - lastPaint;
                        PrimaryDelta += delta;
                        PrimaryPosition = touch.position;
                        lastPaint = touch.position;
                        if ((touch.position - PrimaryStart).sqrMagnitude > 36f) PrimaryMoved = true;
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == joystickId)
                    {
                        joystickId = -1;
                        Move = Vector2.zero;
                        JoystickVisible = false;
                    }
                    else if (touch.fingerId == lookId)
                    {
                        lookId = -1;
                        LookActive = false;
                    }
                    else if (touch.fingerId == paintId)
                    {
                        PrimaryPosition = touch.position;
                        PrimaryDown = false;
                        PrimaryReleased = true;
                        paintId = -1;
                    }
                }

                if (!overUi)
                {
                    if (active == 0) pinchA = touch.position;
                    else if (active == 1) pinchB = touch.position;
                    active++;
                }
            }

            PinchActive = PaintMode && active >= 2;
            if (PaintMode && active >= 2)
            {
                pinchDist = Vector2.Distance(pinchA, pinchB);
                if (lastPinchDistance > 0f) PinchDelta = pinchDist - lastPinchDistance;
                lastPinchDistance = pinchDist;
            }
            else
            {
                lastPinchDistance = -1f;
            }

            if (!PaintMode && joystickId == -1)
            {
                Move = Vector2.zero;
                JoystickVisible = false;
            }
        }

        private void HandleMouse()
        {
            JoystickVisible = false;
            Move = Vector2.zero;
            LookActive = false;

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked || Input.GetMouseButton(1))
            {
                LookDelta += new Vector2(Input.GetAxisRaw("Mouse X") * 12f, Input.GetAxisRaw("Mouse Y") * 12f) * Sensitivity;
                LookActive = true;
            }

            if (PaintMode)
            {
                PinchDelta = Input.mouseScrollDelta.y * 24f;
                if (Input.GetMouseButtonDown(0))
                {
                    if (!OverUi(-1))
                    {
                        PrimaryDown = true;
                        PrimaryPressed = true;
                        PrimaryPosition = Input.mousePosition;
                        PrimaryStart = Input.mousePosition;
                        PrimaryMoved = false;
                        mousePainting = true;
                    }
                }
                if (mousePainting && Input.GetMouseButton(0))
                {
                    Vector2 pos = Input.mousePosition;
                    PrimaryDelta += pos - PrimaryPosition;
                    PrimaryPosition = pos;
                    if ((pos - PrimaryStart).sqrMagnitude > 36f) PrimaryMoved = true;
                }
                if (mousePainting && Input.GetMouseButtonUp(0))
                {
                    PrimaryDown = false;
                    PrimaryReleased = true;
                    mousePainting = false;
                }
            }
        }

        public bool KeyDown(KeyCode key)
        {
            return UnityEngine.Input.GetKeyDown(key);
        }

        public bool Key(KeyCode key)
        {
            return UnityEngine.Input.GetKey(key);
        }

        public bool GetMouseButton(int button)
        {
            return UnityEngine.Input.GetMouseButton(button);
        }

        public bool GetMouseButtonDown(int button)
        {
            return UnityEngine.Input.GetMouseButtonDown(button);
        }
    }
}

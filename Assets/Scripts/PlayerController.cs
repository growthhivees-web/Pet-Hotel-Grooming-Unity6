using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

namespace PetHotelGrooming
{
    /// <summary>Manager (player avatar) touch drag / WASD / gamepad se chalta hai. CharacterController ho to woh, warna transform move hota hai.</summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 5f;
        public float rotationSpeed = 10f;
        public float gravity = -9.81f;

        [Header("Touch Joystick")]
        public float touchSensitivity = 0.02f;
        public float touchDeadZone = 0.1f;

        public Vector2 MoveInput { get; private set; }
        public bool IsMoving => MoveInput.sqrMagnitude > 0.01f;

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private Vector2 touchDrag;
        private int dragTouchId = -1;
        private Vector2 dragStartPosition;

        private void Awake() { controller = GetComponent<CharacterController>(); }

#if ENABLE_INPUT_SYSTEM
        private void OnEnable() { EnhancedTouchSupport.Enable(); }
        private void OnDisable() { EnhancedTouchSupport.Disable(); }
#endif

        private void Update() { ReadInput(); Move(); }

        private void ReadInput()
        {
            Vector2 input = ReadKeyboardAndGamepad();
            HandleTouchDrag(ref input);
            MoveInput = Vector2.ClampMagnitude(input, 1f);
        }

#if ENABLE_INPUT_SYSTEM
        // Unity 6: new Input System (Keyboard WASD/arrows + gamepad stick + touch drag)
        private Vector2 ReadKeyboardAndGamepad()
        {
            Vector2 input = Vector2.zero;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            }
            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                if (stick.sqrMagnitude > input.sqrMagnitude) input = stick;
            }
            return input;
        }

        // Touch ya mouse drag: screen par kahin bhi ungli rakh kar kheencho (upar HUD aur neeche buttons chhod kar) — virtual joystick
        private bool mouseDragging;
        private bool InPlayArea(Vector2 pos) => pos.y > Screen.height * 0.2f && pos.y < Screen.height * 0.86f;
        private static bool OverUI(int pointerId = -1)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            return es != null && es.IsPointerOverGameObject(pointerId);
        }

        private void HandleTouchDrag(ref Vector2 input)
        {
            bool anyTouch = false;
            foreach (ETouch touch in ETouch.activeTouches)
            {
                anyTouch = true;
                if (touch.phase == ETouchPhase.Began && dragTouchId == -1 && InPlayArea(touch.screenPosition))
                {
                    dragTouchId = touch.touchId;
                    dragStartPosition = touch.screenPosition;
                    touchDrag = Vector2.zero;
                }
                else if (touch.touchId == dragTouchId)
                {
                    if (touch.phase == ETouchPhase.Moved || touch.phase == ETouchPhase.Stationary)
                        touchDrag = Vector2.ClampMagnitude((touch.screenPosition - dragStartPosition) * touchSensitivity, 1f);
                    else if (touch.phase == ETouchPhase.Ended || touch.phase == ETouchPhase.Canceled)
                    {
                        dragTouchId = -1;
                        touchDrag = Vector2.zero;
                    }
                }
            }

            // Editor / PC: mouse se drag karke bhi chala sakte hain
            Mouse mouse = Mouse.current;
            if (!anyTouch && mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame && InPlayArea(mp) && !OverUI())
                {
                    mouseDragging = true;
                    dragStartPosition = mp;
                }
                if (mouseDragging && mouse.leftButton.isPressed)
                    touchDrag = Vector2.ClampMagnitude((mp - dragStartPosition) * touchSensitivity, 1f);
                if (mouseDragging && !mouse.leftButton.isPressed)
                {
                    mouseDragging = false;
                    touchDrag = Vector2.zero;
                }
            }
            if (touchDrag.sqrMagnitude > touchDeadZone * touchDeadZone) input = touchDrag;
        }
#else
        private Vector2 ReadKeyboardAndGamepad()
        {
            return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        }

        private void HandleTouchDrag(ref Vector2 input)
        {
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase == TouchPhase.Began && dragTouchId == -1 && touch.position.x < Screen.width * 0.5f)
                {
                    dragTouchId = touch.fingerId;
                    dragStartPosition = touch.position;
                    touchDrag = Vector2.zero;
                }
                else if (touch.fingerId == dragTouchId)
                {
                    if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                        touchDrag = (touch.position - dragStartPosition) * touchSensitivity;
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        dragTouchId = -1;
                        touchDrag = Vector2.zero;
                    }
                }
            }
            if (touchDrag.sqrMagnitude > touchDeadZone * touchDeadZone) input = touchDrag;
        }
#endif

        private void Move()
        {
            Vector3 direction = new Vector3(MoveInput.x, 0f, MoveInput.y);
            if (direction.sqrMagnitude < 0.01f) { ApplyGravity(); return; }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
            Vector3 motion = direction.normalized * moveSpeed * Time.deltaTime;
            if (controller != null) controller.Move(motion + verticalVelocity * Time.deltaTime);
            else transform.position += motion;
            ApplyGravity();
        }

        private void ApplyGravity()
        {
            if (controller == null) return;
            if (controller.isGrounded && verticalVelocity.y < 0f) verticalVelocity.y = -2f;
            else verticalVelocity.y += gravity * Time.deltaTime;
        }
    }
}

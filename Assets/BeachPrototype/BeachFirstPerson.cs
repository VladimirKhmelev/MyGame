using UnityEngine;
using UnityEngine.InputSystem;

namespace BeachPrototype
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class BeachFirstPerson : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.6f;
        [SerializeField] private float jumpHeight = 1.15f;
        [SerializeField] private float mouseSensitivity = 0.11f;

        private const float Gravity = -19f;
        private CharacterController controller;
        private Vector3 spawnPosition;
        private float pitch;
        private float verticalSpeed;
        private bool gameplayInputBlocked;
        private int resumedFrame = -1;

        internal bool GameplayInputBlocked => gameplayInputBlocked || resumedFrame == Time.frameCount;
        internal bool Building { get; set; }
        internal int BuildActionFrame { get; set; } = -1;
        internal bool ToolsBlocked => GameplayInputBlocked || Building || BuildActionFrame == Time.frameCount;

        internal void SetGameplayInputBlocked(bool blocked)
        {
            gameplayInputBlocked = blocked;
            if (!blocked)
                resumedFrame = Time.frameCount;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (GetComponent<BeachInventory>() != null && !TryGetComponent<BeachBuilder>(out _))
                gameObject.AddComponent<BeachBuilder>();
            spawnPosition = transform.position;
            pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        }

        private void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
#endif
            SetCursorLock(true);
        }

        private void OnDisable() => SetCursorLock(false);

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                SetCursorLock(false);
        }

        private void Update()
        {
            if (GameplayInputBlocked)
                return;

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && BuildActionFrame != Time.frameCount)
            {
                SetCursorLock(false);
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    SetCursorLock(true);
                return;
            }

            if (mouse != null)
            {
                Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 movement = Vector2.zero;
            bool sprinting = false;
            bool jumping = false;
            if (keyboard != null)
            {
                movement = new Vector2(
                    (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                    (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
                sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                jumping = keyboard.spaceKey.wasPressedThisFrame;
            }

            if (controller.isGrounded && verticalSpeed < 0f)
                verticalSpeed = jumping ? Mathf.Sqrt(-2f * Gravity * jumpHeight) : -2f;

            verticalSpeed += Gravity * Time.deltaTime;
            movement = Vector2.ClampMagnitude(movement, 1f);
            Vector3 velocity = (transform.right * movement.x + transform.forward * movement.y)
                * (sprinting ? sprintSpeed : walkSpeed);
            velocity.y = verticalSpeed;
            CollisionFlags collision = controller.Move(velocity * Time.deltaTime);
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;

            if (transform.position.y < -0.85f)
            {
                controller.enabled = false;
                transform.position = spawnPosition;
                controller.enabled = true;
                verticalSpeed = 0f;
            }
        }

        internal static void SetCursorLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace SoTheySay.Player
{
    /// <summary>
    /// Moves Pip relative to the camera: walk, run (Shift), sneak (Ctrl or C) and jump (Space).
    /// Every movement number lives here.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PipController : MonoBehaviour
    {
        public Transform cameraTransform;

        [Header("Speeds (m/s)")]
        public float walkSpeed = 2.4f;
        public float runSpeed = 4.6f;
        public float sneakSpeed = 1.2f;

        [Header("Feel")]
        public float acceleration = 16f;
        public float turnSpeed = 720f;
        public float jumpSpeed = 4.8f;
        public float gravity = 22f;

        public bool Sneaking { get; private set; }
        public bool Grounded { get; private set; }
        public Vector3 Velocity => velocity;

        CharacterController controller;
        Vector3 velocity;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = ReadMove(out bool run, out bool sneak, out bool jump);
            Sneaking = sneak;

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            forward.y = 0;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            Vector3 right = new Vector3(forward.z, 0, -forward.x);
            Vector3 wish = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

            float speed = sneak ? sneakSpeed : run ? runSpeed : walkSpeed;
            Vector3 horizontal = new Vector3(velocity.x, 0, velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wish * speed, acceleration * dt);

            if (wish.sqrMagnitude > 0.01f)
            {
                Quaternion face = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, turnSpeed * dt);
            }

            Grounded = controller.isGrounded;
            float vertical = velocity.y;
            if (Grounded && vertical < 0) vertical = -2f;
            if (Grounded && jump && !sneak) vertical = jumpSpeed;
            vertical -= gravity * dt;

            velocity = horizontal + Vector3.up * vertical;
            controller.Move(velocity * dt);
        }

        static Vector2 ReadMove(out bool run, out bool sneak, out bool jump)
        {
            Vector2 v = Vector2.zero;
            run = sneak = jump = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                sneak = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > v.sqrMagnitude) v = stick;
                run |= pad.leftStickButton.isPressed;
                sneak |= pad.rightShoulder.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }
    }
}

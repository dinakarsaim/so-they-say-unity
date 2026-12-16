using UnityEngine;
using UnityEngine.InputSystem;

namespace SoTheySay.Player
{
    /// <summary>
    /// Close third-person camera. Click the game to steer with the mouse (Esc lets go),
    /// or hold the right mouse button. Scroll to zoom. When the mouse is idle it swings
    /// back behind Pip as he walks. Pulls in when a wall is in the way.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 focusOffset = new Vector3(0, 0.85f, 0);
        public float distance = 4.2f;
        public float minDistance = 1.6f;
        public float maxDistance = 8f;
        public float yaw;
        public float pitch = 14f;
        public float mouseSensitivity = 0.12f;
        public float autoFollowDelay = 1.2f;
        public float autoFollowSpeed = 90f;
        public float collisionRadius = 0.2f;

        float idleTime;
        Vector3 lastTargetPos;
        Vector3 smoothedFocus;

        void Start()
        {
            if (target == null) return;
            lastTargetPos = target.position;
            smoothedFocus = target.position + focusOffset;
            yaw = target.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector2 look = Vector2.zero;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                if (locked || mouse.rightButton.isPressed) look = mouse.delta.ReadValue() * mouseSensitivity;
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.4f, minDistance, maxDistance);
            }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            var pad = Gamepad.current;
            if (pad != null) look += pad.rightStick.ReadValue() * 120f * dt;

            if (look.sqrMagnitude > 1e-4f)
            {
                yaw += look.x;
                pitch -= look.y;
                idleTime = 0;
            }
            else idleTime += dt;

            Vector3 moved = target.position - lastTargetPos;
            lastTargetPos = target.position;
            bool walking = new Vector2(moved.x, moved.z).magnitude / dt > 0.5f;
            if (idleTime > autoFollowDelay && walking)
                yaw = Mathf.MoveTowardsAngle(yaw, target.eulerAngles.y, autoFollowSpeed * dt);

            pitch = Mathf.Clamp(pitch, -10f, 65f);
            smoothedFocus = Vector3.Lerp(smoothedFocus, target.position + focusOffset, 1f - Mathf.Exp(-12f * dt));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 dir = rot * Vector3.back;
            float dist = distance;
            if (Physics.SphereCast(smoothedFocus, collisionRadius, dir, out RaycastHit hit, distance,
                    ~0, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.4f, hit.distance - 0.05f);

            transform.position = smoothedFocus + dir * dist;
            transform.rotation = Quaternion.LookRotation(smoothedFocus - transform.position, Vector3.up);
        }
    }
}

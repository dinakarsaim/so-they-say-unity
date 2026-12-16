using UnityEngine;

namespace SoTheySay.Player
{
    /// <summary>
    /// Moves Pip relative to the camera: walk, run, sneak (a deep kid crouch that fits under
    /// low cover), jump, and climb or vault ledges 0.5–1.1 m high. Every movement number lives
    /// here; the targets are in docs/METRICS.md. Pip must be on a layer the default physics
    /// queries ignore (Ignore Raycast), so the head-room checks don't hit Pip.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PipController : MonoBehaviour
    {
        public Transform cameraTransform;

        [Header("Speeds (m/s)")]
        public float walkSpeed = 2.4f;
        public float runSpeed = 4.6f;
        public float sneakSpeed = 1.4f;

        [Header("Feel")]
        public float acceleration = 16f;
        public float turnSpeed = 720f;
        public float jumpSpeed = 4.8f;
        public float gravity = 22f;

        [Header("Size")]
        public float standingHeight = 1.08f;
        public float crouchedHeight = 0.70f;

        [Header("Climbing")]
        public float climbMin = 0.5f;
        public float climbMax = 1.1f;
        public float climbTime = 0.42f;

        public bool Sneaking { get; private set; }
        public bool Grounded { get; private set; }
        public bool Climbing => climbT >= 0f;
        public Vector3 Velocity => velocity;
        /// <summary>While true (a menu is open), Pip stands still.</summary>
        public bool Frozen { get; set; }

        CharacterController controller;
        Vector3 velocity;
        float climbT = -1f;
        Vector3 climbFrom, climbMid, climbTo;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            // The default (1 mm) drops small moves at high frame rates, so Pip never lands.
            controller.minMoveDistance = 0f;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            SetHeight(standingHeight);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Climbing)
            {
                StepClimb(dt);
                return;
            }

            Vector2 input = Frozen ? Vector2.zero : PipInput.Move();
            bool run = !Frozen && PipInput.Run;
            bool wantSneak = !Frozen && PipInput.Sneak;
            bool jump = !Frozen && PipInput.JumpPressed;

            // Stay crouched while there's no room to stand (under a table or a cart).
            Sneaking = wantSneak || (Sneaking && !RoomToStand());
            SetHeight(Sneaking ? crouchedHeight : standingHeight);

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            forward.y = 0;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            Vector3 right = new Vector3(forward.z, 0, -forward.x);
            Vector3 wish = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

            float speed = Sneaking ? sneakSpeed : run ? runSpeed : walkSpeed;
            Vector3 horizontal = new Vector3(velocity.x, 0, velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wish * speed, acceleration * dt);

            if (wish.sqrMagnitude > 0.01f)
            {
                Quaternion face = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, turnSpeed * dt);
            }

            Grounded = controller.isGrounded;
            if (Grounded && jump && !Sneaking && TryStartClimb()) return;

            float vertical = velocity.y;
            if (Grounded && vertical < 0) vertical = -2f;
            if (Grounded && jump && !Sneaking) vertical = jumpSpeed;
            vertical -= gravity * dt;

            velocity = horizontal + Vector3.up * vertical;
            controller.Move(velocity * dt);
        }

        void SetHeight(float h)
        {
            if (Mathf.Approximately(controller.height, h)) return;
            controller.height = h;
            controller.center = new Vector3(0, h / 2f + 0.02f, 0);
        }

        bool RoomToStand()
        {
            float r = controller.radius * 0.9f;
            Vector3 bottom = transform.position + Vector3.up * (r + 0.05f);
            Vector3 top = transform.position + Vector3.up * (standingHeight - r);
            return !Physics.CheckCapsule(bottom, top, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Facing a ledge 0.5–1.1 m high: climb onto it, or vault over it if it's thin
        /// (a fence, a hedge, a low wall).
        /// </summary>
        bool TryStartClimb()
        {
            Vector3 fwd = transform.forward;
            Vector3 pos = transform.position;
            float reach = controller.radius + 0.4f;
            const int mask = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction solid = QueryTriggerInteraction.Ignore;
            if (!Physics.Raycast(pos + Vector3.up * 0.3f, fwd, out RaycastHit wall, reach, mask, solid))
                return false;
            if (Physics.Raycast(pos + Vector3.up * (climbMax + 0.25f), fwd, reach, mask, solid))
                return false; // too tall: a wall, not a ledge

            Vector3 edge = wall.point;
            edge.y = pos.y;
            float probeTop = climbMax + 0.4f;
            Vector3 onTop = edge + fwd * 0.25f;
            if (!Physics.Raycast(onTop + Vector3.up * probeTop, Vector3.down, out RaycastHit top, probeTop + 0.1f, mask, solid))
                return false;
            float rise = top.point.y - pos.y;
            if (rise < climbMin || rise > climbMax) return false;

            // Thin obstacle (a fence, a hedge, a low wall)? Find its far face by looking back from
            // the other side, then vault to the ground just past it.
            Vector3 target = top.point + fwd * 0.15f;
            const float maxThickness = 1.2f;
            Vector3 backFrom = edge + Vector3.up * (rise * 0.5f) + fwd * (maxThickness + 0.3f);
            if (Physics.Raycast(backFrom, -fwd, out RaycastHit back, maxThickness + 0.3f, mask, solid))
            {
                float thickness = maxThickness + 0.3f - back.distance;
                Vector3 beyond = edge + fwd * (thickness + controller.radius + 0.12f);
                if (Physics.Raycast(beyond + Vector3.up * probeTop, Vector3.down, out RaycastHit far, probeTop + 1f, mask, solid)
                    && far.point.y < top.point.y - climbMin * 0.8f)
                    target = far.point;
            }

            float r = controller.radius * 0.9f;
            if (Physics.CheckCapsule(target + Vector3.up * (r + 0.06f), target + Vector3.up * (standingHeight - r), r, mask, solid))
                return false; // no room to land

            climbFrom = pos;
            climbTo = target;
            climbMid = new Vector3(Mathf.Lerp(pos.x, target.x, 0.35f), top.point.y + 0.25f, Mathf.Lerp(pos.z, target.z, 0.35f));
            climbT = 0f;
            controller.enabled = false;
            velocity = Vector3.zero;
            return true;
        }

        void StepClimb(float dt)
        {
            climbT += dt / climbTime;
            float t = Mathf.Clamp01(climbT);
            // A quadratic arc: up and over.
            Vector3 a = Vector3.Lerp(climbFrom, climbMid, t);
            Vector3 b = Vector3.Lerp(climbMid, climbTo, t);
            transform.position = Vector3.Lerp(a, b, t);
            if (t >= 1f)
            {
                climbT = -1f;
                controller.enabled = true;
            }
        }
    }
}

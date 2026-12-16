using UnityEngine;

namespace SoTheySay.Characters
{
    /// <summary>
    /// Procedural, springy animation for blockout characters: a bouncing walk with
    /// squash and stretch, swinging arms and feet, a lean, a crouch for sneaking and
    /// arms out in the air. Works from how the character actually moves.
    /// </summary>
    public class CharacterBounce : MonoBehaviour
    {
        public Transform visual;
        public Transform leftFoot, rightFoot, leftArm, rightArm;

        [Header("Walk")]
        public float strideLength = 0.42f;
        public float bobHeight = 0.05f;
        public float squash = 0.07f;
        public float footSwing = 0.11f;
        public float footLift = 0.05f;
        public float armSwing = 40f;
        public float lean = 7f;

        [Header("Idle")]
        public float breathe = 0.012f;
        public float breatheRate = 2.2f;

        /// <summary>0 = standing tall, 1 = fully crouched. Set by whoever drives the character.</summary>
        [Range(0, 1)] public float crouch;
        /// <summary>How much shorter a full crouch makes the character (0.4 = 40% shorter).</summary>
        public float crouchDepth = 0.16f;

        Vector3 lastPos, visualPos, visualScale;
        Vector3 leftFootRest, rightFootRest;
        Quaternion leftArmRest, rightArmRest;
        float phase, moveAmount, crouchSmoothed, airAmount, verticalSpeed;

        void Start()
        {
            lastPos = transform.position;
            if (visual != null)
            {
                visualPos = visual.localPosition;
                visualScale = visual.localScale;
            }
            if (leftFoot) leftFootRest = leftFoot.localPosition;
            if (rightFoot) rightFootRest = rightFoot.localPosition;
            if (leftArm) leftArmRest = leftArm.localRotation;
            if (rightArm) rightArmRest = rightArm.localRotation;
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 delta = transform.position - lastPos;
            lastPos = transform.position;
            float speed = new Vector2(delta.x, delta.z).magnitude / dt;
            verticalSpeed = Mathf.Lerp(verticalSpeed, delta.y / dt, 1f - Mathf.Exp(-10f * dt));

            moveAmount = Mathf.Lerp(moveAmount, Mathf.Clamp01(speed / 2f), 1f - Mathf.Exp(-10f * dt));
            crouchSmoothed = Mathf.Lerp(crouchSmoothed, crouch, 1f - Mathf.Exp(-10f * dt));
            bool airborne = Mathf.Abs(verticalSpeed) > 0.8f;
            airAmount = Mathf.Lerp(airAmount, airborne ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
            phase += speed / strideLength * Mathf.PI * dt;

            float step = Mathf.Sin(phase);
            float bob = Mathf.Abs(step) * bobHeight * moveAmount * (1f - airAmount);
            float idle = Mathf.Sin(Time.time * breatheRate) * breathe * (1f - moveAmount);

            if (visual != null)
            {
                float stretch = 1f + Mathf.Cos(phase * 2f) * squash * 0.5f * moveAmount
                                + idle + airAmount * 0.08f * Mathf.Sign(verticalSpeed)
                                - crouchSmoothed * crouchDepth;
                float widen = 1f / Mathf.Sqrt(Mathf.Max(0.5f, stretch));
                visual.localScale = Vector3.Scale(visualScale, new Vector3(widen, stretch, widen));
                visual.localPosition = visualPos + Vector3.up * bob;
                visual.localRotation = Quaternion.Euler(lean * moveAmount + crouchSmoothed * 10f, 0,
                    step * 3f * moveAmount);
            }

            Vector3 fwd = Vector3.forward;
            if (leftFoot)
                leftFoot.localPosition = leftFootRest + fwd * (step * footSwing * moveAmount)
                                         + Vector3.up * (Mathf.Max(0, Mathf.Cos(phase)) * footLift * moveAmount);
            if (rightFoot)
                rightFoot.localPosition = rightFootRest - fwd * (step * footSwing * moveAmount)
                                          + Vector3.up * (Mathf.Max(0, -Mathf.Cos(phase)) * footLift * moveAmount);

            float swing = step * armSwing * moveAmount;
            float up = airAmount * 70f;
            if (leftArm) leftArm.localRotation = leftArmRest * Quaternion.Euler(-swing, 0, -up);
            if (rightArm) rightArm.localRotation = rightArmRest * Quaternion.Euler(swing, 0, up);
        }
    }
}

using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// What villagers can see and hear (numbers from docs/METRICS.md). Being seen is fine;
    /// being seen *doing something* is what gets Pip caught.
    /// </summary>
    public static class Awareness
    {
        public const float SightRange = 7f;
        public const float SightRangeSneaking = 4f;
        public const float SightHalfAngle = 65f;
        public const float HearingWalking = 2.4f;
        public const float HearingSneaking = 0.9f;
        public const float HearingRunning = 4f;

        /// <summary>
        /// Can an observer standing at <paramref name="observer"/> (facing its forward) with eyes at
        /// <paramref name="eyeHeight"/> see a point? Cover between the eyes and the point blocks sight.
        /// </summary>
        public static bool Sees(Transform observer, float eyeHeight, Vector3 point, bool sneaking)
        {
            Vector3 eye = observer.position + Vector3.up * eyeHeight;
            Vector3 to = point - eye;
            Vector3 flat = new Vector3(to.x, 0, to.z);
            float range = sneaking ? SightRangeSneaking : SightRange;
            if (flat.magnitude > range) return false;
            if (flat.sqrMagnitude > 0.01f && Vector3.Angle(observer.forward, flat) > SightHalfAngle) return false;
            return !Physics.Linecast(eye, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                   HitsOnly(observer, eye, point);
        }

        /// <summary>True if the only things in the way are the observer itself.</summary>
        static bool HitsOnly(Transform observer, Vector3 from, Vector3 to)
        {
            foreach (RaycastHit h in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to),
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(observer)) return false;
            return true;
        }

        /// <summary>Can the observer hear Pip, from any side?</summary>
        public static bool Hears(Transform observer, Vector3 pipPosition, bool sneaking, bool running)
        {
            float range = sneaking ? HearingSneaking : running ? HearingRunning : HearingWalking;
            Vector3 d = pipPosition - observer.position;
            d.y = 0;
            return d.magnitude <= range;
        }
    }
}

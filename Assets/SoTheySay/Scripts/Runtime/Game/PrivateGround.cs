using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// Somebody's private grounds (Crump's manor garden). Pip may sneak in, but if the owner
    /// sees Pip here, Pip is shooed out of the front gate and the owner guards the gate for the
    /// rest of the block. Being seen anywhere public is fine; only mischief gets noticed there.
    /// </summary>
    public class PrivateGround : MonoBehaviour
    {
        /// <summary>The villager whose grounds these are.</summary>
        public string owner = "crump";
        /// <summary>The grounds, as a box in world space (y is ignored).</summary>
        public Vector3 centre;
        public Vector3 size;
        /// <summary>Where Pip lands after being shooed out (outside the gate).</summary>
        public Transform throwOut;
        /// <summary>Where the owner stands guard afterwards (inside the gate, facing out).</summary>
        public Transform gateWatch;

        public bool Contains(Vector3 p) =>
            Mathf.Abs(p.x - centre.x) <= size.x / 2f && Mathf.Abs(p.z - centre.z) <= size.z / 2f;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.7f, 0.5f, 0.9f, 0.6f);
            Gizmos.DrawWireCube(centre + Vector3.up * 0.5f, new Vector3(size.x, 1f, size.z));
        }
    }
}

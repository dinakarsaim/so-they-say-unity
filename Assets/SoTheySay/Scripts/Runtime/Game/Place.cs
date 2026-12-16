using System;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// A spot in the village villagers go to in their routines (the tea stall, the well, the
    /// manor…). Its id matches the place ids in the gossip data.
    /// </summary>
    public class Place : MonoBehaviour
    {
        /// <summary>A different spot for one villager at one time of day (Crump counts rent on the
        /// terrace in the morning, but sits on the front steps in the evening).</summary>
        [Serializable]
        public struct BlockStand
        {
            public int block;
            public int index;
            public Transform point;
        }

        public string id;
        /// <summary>Where villagers stand when they're here, in the order they arrive.</summary>
        public Transform[] standPoints = new Transform[0];
        /// <summary>True: villagers face the way their stand point faces (set by design, so it's
        /// known what they can see). False: they face the middle of the place.</summary>
        public bool faceStandPoints;
        /// <summary>Overrides for particular blocks; these always face the way the point faces.</summary>
        public BlockStand[] blockStands = new BlockStand[0];
        /// <summary>The sound that announces a meeting here, per block (morning…evening); empty for none.</summary>
        public string[] tells = new string[4];
        /// <summary>Where the camera looks from when something here comes true at dawn.</summary>
        public Transform viewpoint;
        /// <summary>The thing itself (the manor house, the well): what changes when a lie about it comes true.</summary>
        public Transform landmark;

        public Vector3 StandPoint(int index) => Stand(-1, index).position;

        /// <summary>Where the index-th villager here stands in this block, and which way they face.</summary>
        public (Vector3 position, Quaternion rotation) Stand(int block, int index)
        {
            foreach (BlockStand b in blockStands)
                if (b.block == block && b.index == index && b.point != null)
                    return (b.point.position, Flat(b.point.forward));
            if (standPoints.Length == 0) return (transform.position, Quaternion.identity);
            Transform t = standPoints[index % standPoints.Length];
            Vector3 toCentre = transform.position - t.position;
            return (t.position, faceStandPoints || toCentre.sqrMagnitude < 1e-4f ? Flat(t.forward) : Flat(toCentre));
        }

        static Quaternion Flat(Vector3 d)
        {
            d.y = 0;
            return d.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(d);
        }
    }
}

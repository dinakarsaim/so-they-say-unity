using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// A spot in the village villagers go to in their routines (the tea stall, the well, the
    /// manor gate…). Its id matches the place ids in the gossip data.
    /// </summary>
    public class Place : MonoBehaviour
    {
        public string id;
        /// <summary>Where villagers stand when they're here, in the order they arrive.</summary>
        public Transform[] standPoints = new Transform[0];
        /// <summary>Where the camera looks from when something here comes true at dawn.</summary>
        public Transform viewpoint;
        /// <summary>The thing itself (the manor house, the well): what changes when a lie about it comes true.</summary>
        public Transform landmark;

        public Vector3 StandPoint(int index) =>
            standPoints.Length == 0 ? transform.position : standPoints[index % standPoints.Length].position;
    }
}

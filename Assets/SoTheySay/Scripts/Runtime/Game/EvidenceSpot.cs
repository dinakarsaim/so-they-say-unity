using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// Somewhere Pip can plant evidence (a noticeboard, a post): a big doodle poster that makes
    /// everyone who sees it believe faster. Planting takes a moment, and being seen doing it gets
    /// Pip caught. Posters come down at dawn.
    /// </summary>
    public class EvidenceSpot : MonoBehaviour
    {
        public string id;
        /// <summary>Where the poster goes.</summary>
        public Transform posterPoint;
        public float seenWithin = 6f;

        public string Planted { get; set; }
        public DoodleCard Poster { get; set; }

        public Vector3 PosterPosition => posterPoint != null ? posterPoint.position : transform.position + Vector3.up * 1.4f;
    }
}

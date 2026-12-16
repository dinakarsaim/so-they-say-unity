using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// Where Pip finds a reason to tell a lie. Clues unlock lies: you can only whisper what
    /// you've found grounds for.
    /// </summary>
    public class ClueSource : MonoBehaviour
    {
        public enum ClueKind
        {
            /// <summary>Listen in, unseen, while these villagers are here.</summary>
            Eavesdrop,
            /// <summary>Watch these villagers here for a moment (no need to hide).</summary>
            Observe,
            /// <summary>Find a thing and pick it up.</summary>
            Pickup,
        }

        public ClueKind kind;
        /// <summary>The lie it unlocks ("subject:claim").</summary>
        public string unlocks;
        /// <summary>Villagers who must be at <see cref="place"/> (Eavesdrop and Observe).</summary>
        public string[] needs = new string[0];
        /// <summary>Where they must be. Empty: wherever they are, this clue follows the first one.</summary>
        public string place;
        /// <summary>Only in this block of the day (-1 = any).</summary>
        public int block = -1;
        public float radius = 3.5f;
        public float secondsNeeded = 3f;
        /// <summary>Something it reveals instead of (or as well as) a lie: "goal" shows Crump's reasons to stay.</summary>
        public string reveals;
        /// <summary>For pickups: the object that disappears when picked up.</summary>
        public GameObject item;

        public bool Found { get; set; }
        public float Progress { get; set; }
    }
}

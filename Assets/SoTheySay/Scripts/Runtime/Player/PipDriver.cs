using SoTheySay.Characters;
using UnityEngine;

namespace SoTheySay.Player
{
    /// <summary>Feeds Pip's controller state (sneaking) into his procedural animation.</summary>
    public class PipDriver : MonoBehaviour
    {
        public PipController controller;
        public CharacterBounce bounce;

        void Update()
        {
            if (controller != null && bounce != null) bounce.crouch = controller.Sneaking ? 1f : 0f;
        }
    }
}

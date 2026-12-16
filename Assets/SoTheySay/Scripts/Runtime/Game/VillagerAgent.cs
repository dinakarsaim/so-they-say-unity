using System.Collections.Generic;
using SoTheySay.Characters;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// A villager in the 3D village: walks their routine between places, chats, reacts with
    /// their face, and wears the doodles of what they believe over their head, so the player can
    /// watch a rumour spread. Their mind lives in the gossip sim; this is their body.
    /// </summary>
    public class VillagerAgent : MonoBehaviour
    {
        public string id;
        public FaceSwitcher face;
        /// <summary>Height above the feet where doodles stack.</summary>
        public float headTop = 2f;
        public float eyeHeight = 1.6f;
        public float strollSpeed = 1.2f;
        public float hurrySpeed = 2.2f;

        [Header("Faces (names in the FaceSwitcher)")]
        public string calmFace = "calm";
        public string suspiciousFace = "suspicious";
        public string shockedFace = "shocked";
        public string delightedFace = "delighted";

        public Place Destination { get; private set; }
        public bool Arrived => path.Count == 0;
        public bool Chatting => Time.time < chatUntil;
        public bool Gone { get; private set; }
        public Vector3 HeadPoint => transform.position + Vector3.up * headTop;

        readonly List<Vector3> path = new();
        Vector3 standPoint;
        Quaternion standRotation = Quaternion.identity;
        Transform lookAt;
        float chatUntil, reactUntil, lookUntil;
        bool hurrying, leaving;
        DoodleCard chatBubble;
        readonly List<DoodleCard> stack = new();

        /// <summary>Walk to a stand point at a place, along the village paths.</summary>
        public void GoTo(Place place, int standIndex, VillagePaths paths, bool hurry = false, int block = -1)
        {
            if (Gone) return;
            var (pos, rot) = place.Stand(block, standIndex);
            GoToPoint(place, pos, rot, paths, hurry);
        }

        /// <summary>Walk to a particular spot that counts as being at a place (Crump guarding his gate).</summary>
        public void GoToPoint(Place place, Vector3 point, Quaternion facing, VillagePaths paths, bool hurry = false)
        {
            if (Gone) return;
            Destination = place;
            standPoint = point;
            standRotation = facing;
            hurrying = hurry;
            path.Clear();
            path.AddRange(paths != null ? paths.Path(transform.position, standPoint) : new List<Vector3> { standPoint });
            lookAt = null;
        }

        /// <summary>Appear at a place at once (start of a day).</summary>
        public void PlaceAt(Place place, int standIndex, int block = -1)
        {
            if (Gone) return;
            Destination = place;
            (standPoint, standRotation) = place.Stand(block, standIndex);
            path.Clear();
            transform.position = standPoint;
            transform.rotation = standRotation;
        }

        /// <summary>The way this villager faces when settled at their spot.</summary>
        public Quaternion StandRotation => standRotation;

        /// <summary>Pack up and walk out of the village for good.</summary>
        public void Leave(Vector3 exit, VillagePaths paths)
        {
            leaving = true;
            hurrying = true;
            path.Clear();
            path.AddRange(paths != null ? paths.Path(transform.position, exit) : new List<Vector3> { exit });
            React(suspiciousFace, 2f);
        }

        public void StartChat(VillagerAgent other, float seconds, Material cardMat, Texture2D chatIcon)
        {
            chatUntil = Time.time + seconds;
            lookAt = other.transform;
            if (chatBubble == null && cardMat != null)
            {
                chatBubble = DoodleCard.Create(cardMat, chatIcon, null, 0.38f);
                chatBubble.Follow(transform, Vector3.up * (headTop + 0.25f) + Vector3.right * 0.25f);
            }
        }

        public void React(string mood, float seconds)
        {
            if (face == null || string.IsNullOrEmpty(mood)) return;
            face.Set(mood);
            reactUntil = Time.time + seconds;
        }

        public void FaceToward(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>Turn to watch something; after <paramref name="seconds"/> (0 = until a chat ends)
        /// they settle back to their spot's facing.</summary>
        public void LookAtTarget(Transform t, float seconds = 0f)
        {
            lookAt = t;
            lookUntil = seconds > 0f ? Time.time + seconds : 0f;
        }

        /// <summary>
        /// Show what this villager believes: a doodle card per rumour, biggest first. Half-believed
        /// rumours show smaller, so a story visibly grows as it spreads.
        /// </summary>
        public void ShowBeliefs(IList<(Texture2D picture, Texture2D badge, float belief)> beliefs, Material cardMat)
        {
            foreach (DoodleCard c in stack) if (c != null) Destroy(c.gameObject);
            stack.Clear();
            if (Gone || cardMat == null) return;
            // A little tower of cards over the head, the most believed at the bottom.
            float y = headTop + 0.15f;
            foreach (var (picture, badge, belief) in beliefs)
            {
                float size = belief >= Gossip.Tuning.BelieverAt ? 0.42f : 0.26f;
                var card = DoodleCard.Create(cardMat, picture, badge, size);
                card.Follow(transform, new Vector3(0, y + size / 2f, 0));
                stack.Add(card);
                y += size + 0.08f;
            }
        }

        void Update()
        {
            if (Gone) return;
            float dt = Time.deltaTime;

            if (path.Count > 0)
            {
                Vector3 next = path[0];
                next.y = transform.position.y;
                Vector3 d = next - transform.position;
                float speed = hurrying ? hurrySpeed : strollSpeed;
                float step = speed * dt;
                if (d.magnitude <= step)
                {
                    transform.position = next;
                    path.RemoveAt(0);
                    if (path.Count == 0)
                    {
                        if (leaving) { Vanish(); return; }
                        transform.rotation = standRotation;
                    }
                }
                else
                {
                    transform.position += d.normalized * step;
                    Quaternion want = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 360f * dt);
                }
            }
            else if (lookAt != null)
            {
                Vector3 d = lookAt.position - transform.position;
                d.y = 0;
                if (d.sqrMagnitude > 1e-3f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
                if (lookUntil > 0f && Time.time > lookUntil) { lookAt = null; lookUntil = 0f; }
            }
            else
            {
                // Settle back to facing the designed way, so what they can see stays predictable.
                transform.rotation = Quaternion.RotateTowards(transform.rotation, standRotation, 120f * dt);
            }

            if (chatBubble != null && !Chatting)
            {
                Destroy(chatBubble.gameObject);
                chatBubble = null;
                lookAt = null;
            }
            if (reactUntil > 0f && Time.time > reactUntil)
            {
                reactUntil = 0f;
                if (face != null) face.Set(calmFace);
            }
        }

        void Vanish()
        {
            Gone = true;
            foreach (DoodleCard c in stack) if (c != null) Destroy(c.gameObject);
            stack.Clear();
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (chatBubble != null) Destroy(chatBubble.gameObject);
        }
    }
}

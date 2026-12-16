using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// What happens to the world when a lie comes true at dawn. Each lie has its own literal
    /// effect (a ghost round the manor, a raincloud over a hat); anything without one gets Pip's
    /// doodle stamped over it for good, so every true lie is visible.
    /// The effect objects are templates the scene builder made (inactive children of this).
    /// </summary>
    public class Transformations : MonoBehaviour
    {
        public GameObject ghostTemplate;
        public GameObject cloudTemplate;
        public GameObject haloTemplate;
        public GameObject heartsTemplate;

        readonly List<GameObject> spawned = new();

        public IReadOnlyList<GameObject> Spawned => spawned;

        public void Apply(GossipDirector d, string key)
        {
            int colon = key.IndexOf(':');
            string subject = key.Substring(0, colon), claim = key.Substring(colon + 1);
            VillagerAgent agent = d.Agent(subject);
            Place place = d.PlaceById(subject);
            Transform target = agent != null ? agent.transform : place != null ? (place.landmark != null ? place.landmark : place.transform) : null;
            if (target == null) return;
            float top = agent != null ? agent.headTop : Height(target);

            switch (claim)
            {
                case "haunted" when ghostTemplate != null:
                {
                    var g = Spawn(ghostTemplate, target.position + Vector3.up * top * 0.8f);
                    var fx = g.AddComponent<TransformationFx>();
                    fx.Orbit(target.position + Vector3.up * top * 0.6f, Size(target) * 0.32f + 0.8f, 0.3f);
                    break;
                }
                case "sinking":
                    target.position += Vector3.down * 0.35f;
                    target.rotation *= Quaternion.Euler(0, 0, 4.5f);
                    break;
                case "blessed" when haloTemplate != null:
                {
                    var g = Spawn(haloTemplate, target.position + Vector3.up * (top + 0.6f));
                    g.transform.localScale = Vector3.one * Mathf.Max(1f, Size(target) * 0.35f);
                    g.AddComponent<TransformationFx>().Follow(target, Vector3.up * (top + 0.6f), 40f);
                    break;
                }
                case "cursed" when cloudTemplate != null:
                case "hat_cursed" when cloudTemplate != null:
                {
                    float scale = agent != null ? 1f : Mathf.Max(1.5f, Size(target) * 0.3f);
                    var g = Spawn(cloudTemplate, target.position + Vector3.up * (top + 0.7f));
                    g.transform.localScale = Vector3.one * scale;
                    g.AddComponent<TransformationFx>().Follow(target, Vector3.up * (top + 0.55f * scale), 0f, rain: true);
                    break;
                }
                case "in_love" when heartsTemplate != null:
                {
                    var g = Spawn(heartsTemplate, target.position + Vector3.up * (top + 0.3f));
                    g.AddComponent<TransformationFx>().Follow(target, Vector3.up * (top + 0.3f), 25f);
                    break;
                }
                default:
                {
                    // Pip's doodle, stuck over it for good.
                    var (picture, badge) = d.Pictures(key);
                    if (d.doodles == null) break;
                    var card = DoodleCard.Create(d.doodles.cardMaterial, picture, badge, agent != null ? 0.6f : 1.2f);
                    card.Follow(target, Vector3.up * (top + (agent != null ? 0.55f : 1f)));
                    spawned.Add(card.gameObject);
                    break;
                }
            }
        }

        /// <summary>Where to put the camera to show off a lie that came true, and what to look at.</summary>
        public (Vector3 position, Vector3 lookAt) Viewpoint(GossipDirector d, string key)
        {
            string subject = key.Substring(0, key.IndexOf(':'));
            VillagerAgent agent = d.Agent(subject);
            if (agent != null)
            {
                Vector3 head = agent.HeadPoint;
                return (head + agent.transform.forward * 3.4f + Vector3.up * 0.6f, head + Vector3.up * 0.3f);
            }
            Place place = d.PlaceById(subject);
            if (place == null) return (Vector3.up * 10f, Vector3.zero);
            Transform t = place.landmark != null ? place.landmark : place.transform;
            Vector3 look = t.position + Vector3.up * Height(t) * 0.55f;
            if (place.viewpoint != null) return (place.viewpoint.position, look);
            return (look - t.forward * (Size(t) + 6f) + Vector3.up * 2.5f, look);
        }

        GameObject Spawn(GameObject template, Vector3 at)
        {
            var g = Instantiate(template, at, Quaternion.identity);
            g.SetActive(true);
            spawned.Add(g);
            return g;
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static float Height(Transform t) => Mathf.Max(0.5f, BoundsOf(t).max.y - t.position.y);
        static float Size(Transform t) { var e = BoundsOf(t).extents; return Mathf.Max(e.x, e.z) * 2f; }
    }

    /// <summary>Keeps a transformation's effect moving: orbiting, following, raining.</summary>
    public class TransformationFx : MonoBehaviour
    {
        Vector3 centre;
        float radius, speed, spin;
        Transform follow;
        Vector3 offset;
        bool orbiting, rain;
        readonly List<Transform> drops = new();
        float seed;

        public void Orbit(Vector3 around, float r, float turnsPerSecond)
        {
            orbiting = true;
            centre = around;
            radius = r;
            speed = turnsPerSecond * 360f;
            seed = Random.value * 360f;
        }

        public void Follow(Transform target, Vector3 off, float spinDegreesPerSecond, bool rain = false)
        {
            follow = target;
            offset = off;
            spin = spinDegreesPerSecond;
            this.rain = rain;
            if (rain)
                foreach (Transform c in transform)
                    if (c.name.StartsWith("Drop")) drops.Add(c);
        }

        void LateUpdate()
        {
            float t = Time.time;
            if (orbiting)
            {
                float a = (seed + t * speed) * Mathf.Deg2Rad;
                Vector3 p = centre + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius + Vector3.up * Mathf.Sin(t * 2.3f) * 0.35f;
                Vector3 dir = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                transform.position = p;
                transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, Mathf.Sin(t * 3f) * 8f);
            }
            if (follow != null)
            {
                transform.position = follow.position + offset + Vector3.up * Mathf.Sin(t * 1.7f) * 0.06f;
                if (spin != 0f) transform.rotation = Quaternion.Euler(0, t * spin, 0);
            }
            if (rain)
                for (int i = 0; i < drops.Count; i++)
                {
                    float phase = Mathf.Repeat(t * 1.6f + i * 0.37f, 1f);
                    Vector3 lp = drops[i].localPosition;
                    lp.y = -0.15f - phase * 0.9f;
                    drops[i].localPosition = lp;
                    drops[i].localScale = Vector3.one * (1f - phase * 0.6f);
                }
        }
    }
}

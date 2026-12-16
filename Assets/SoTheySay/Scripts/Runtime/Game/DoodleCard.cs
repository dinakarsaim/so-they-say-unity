using System;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// One of Pip's doodles in the world: a little card that always faces the camera, with an
    /// optional round badge (who or what it's about) on its corner. It pops in, can fly in an
    /// arc from one head to another (a rumour hopping), and wobbles gently.
    /// </summary>
    public class DoodleCard : MonoBehaviour
    {
        static Mesh quad;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public float size = 0.45f;
        Transform follow;
        Vector3 followOffset;
        float pop;
        float wobbleSeed;

        // flight
        Vector3 flyFrom;
        Func<Vector3> flyTo;
        float flyT = -1f, flyDuration;
        Action onArrive;

        public bool Flying => flyT >= 0f;

        public static DoodleCard Create(Material material, Texture2D picture, Texture2D badge, float size, Transform parent = null)
        {
            var go = new GameObject("Doodle");
            if (parent != null) go.transform.SetParent(parent, false);
            var card = go.AddComponent<DoodleCard>();
            card.size = size;
            card.wobbleSeed = UnityEngine.Random.value * 10f;
            AddQuad(go.transform, material, picture, Vector3.zero, 1f, "Card");
            if (badge != null) AddQuad(go.transform, material, badge, new Vector3(0.36f, -0.36f, -0.02f), 0.46f, "Badge");
            go.transform.localScale = Vector3.one * 0.01f;
            return card;
        }

        static void AddQuad(Transform parent, Material material, Texture2D tex, Vector3 pos, float scale, string name)
        {
            if (quad == null) quad = BuildQuad();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            if (tex != null) block.SetTexture(BaseMap, tex);
            r.SetPropertyBlock(block);
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "DoodleQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            m.uv = new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Keep the card at an offset from a transform (a villager's head).</summary>
        public void Follow(Transform target, Vector3 offset)
        {
            follow = target;
            followOffset = offset;
        }

        /// <summary>Fly in an arc from where it is to a moving target, then call back.</summary>
        public void FlyTo(Func<Vector3> target, float duration, Action arrived)
        {
            follow = null;
            flyFrom = transform.position;
            flyTo = target;
            flyDuration = Mathf.Max(0.05f, duration);
            flyT = 0f;
            onArrive = arrived;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            pop = Mathf.MoveTowards(pop, 1f, dt * 5f);
            float overshoot = pop < 1f ? 1f + Mathf.Sin(pop * Mathf.PI) * 0.25f : 1f;
            transform.localScale = Vector3.one * (size * Mathf.SmoothStep(0f, 1f, pop) * overshoot);

            if (Flying)
            {
                flyT += dt / flyDuration;
                float t = Mathf.Clamp01(flyT);
                Vector3 to = flyTo();
                Vector3 p = Vector3.Lerp(flyFrom, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.9f;
                transform.position = p;
                if (t >= 1f)
                {
                    flyT = -1f;
                    var done = onArrive;
                    onArrive = null;
                    done?.Invoke();
                }
            }
            else if (follow != null)
            {
                transform.position = follow.position + followOffset;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 look = transform.position - cam.transform.position;
                if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look, Vector3.up);
                float wobble = Mathf.Sin(Time.time * 2.1f + wobbleSeed) * 4f;
                transform.rotation *= Quaternion.Euler(0, 0, wobble);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// The sounds that announce a meeting, so the player learns the village's clock by ear: the
    /// bakery bell, the kettle whistle, the bucket at the well, the shrine bell, the evening
    /// chime. Synthesised placeholders until the audio pass.
    /// </summary>
    public static class Tells
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> cache = new();

        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var c)) return c;
            float[] data = id switch
            {
                "bakery_bell" => Bell(new[] { 1320f, 990f }, 0.45f, 1.2f),
                "kettle" => Whistle(1.4f),
                "bucket" => Clank(0.7f),
                "shrine_bell" => Bell(new[] { 392f }, 0f, 2.8f),
                "lanterns" => Bell(new[] { 784f, 988f, 1175f }, 0.22f, 1.4f),
                _ => null,
            };
            if (data == null) return null;
            c = AudioClip.Create("Tell_" + id, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            cache[id] = c;
            return c;
        }

        /// <summary>Plays a tell at a point in the world (3D, heard from across the village).</summary>
        public static void Play(string id, Vector3 at)
        {
            AudioClip clip = Clip(id);
            if (clip == null) return;
            var go = new GameObject("Tell_" + id);
            go.transform.position = at + Vector3.up * 2f;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.spatialBlend = 0.75f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 8f;
            src.maxDistance = 70f;
            src.volume = 0.6f;
            src.Play();
            Object.Destroy(go, clip.length + 0.2f);
        }

        // A bell: one strike per note, each a few decaying partials.
        static float[] Bell(float[] notes, float gap, float ring)
        {
            int n = (int)((gap * (notes.Length - 1) + ring) * Rate);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * gap * Rate);
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)Rate;
                    float env = Mathf.Exp(-t * 3.2f / ring * 2f);
                    float f = notes[k];
                    d[i] += env * 0.3f * (Mathf.Sin(2 * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 4f)
                                          + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * 8f));
                }
            }
            return d;
        }

        // A kettle: a breathy whistle that rises.
        static float[] Whistle(float seconds)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rng = new System.Random(3);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(1500f, 2300f, Mathf.Clamp01(t / (seconds * 0.6f)));
                phase += 2 * Mathf.PI * f / Rate;
                float env = Mathf.Clamp01(t * 4f) * Mathf.Clamp01((seconds - t) * 5f);
                d[i] = env * (0.18f * Mathf.Sin(phase) + 0.05f * ((float)rng.NextDouble() * 2f - 1f));
            }
            return d;
        }

        // A bucket: a wooden knock and a short metal clank.
        static float[] Clank(float seconds)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var rng = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float knock = Mathf.Exp(-t * 30f) * ((float)rng.NextDouble() * 2f - 1f) * 0.5f;
                float t2 = Mathf.Max(0f, t - 0.18f);
                float clank = t >= 0.18f ? Mathf.Exp(-t2 * 9f) * 0.25f * (Mathf.Sin(2 * Mathf.PI * 620f * t2) + Mathf.Sin(2 * Mathf.PI * 1710f * t2)) : 0f;
                d[i] = knock + clank;
            }
            return d;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using SoTheySay.Game;
using UnityEditor;
using UnityEngine;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Draws Pip's doodles: ink drawings on little cream cards (lies), round badges (who or what
    /// a rumour is about) and HUD icons. Wordless by design: the whole core loop reads from
    /// these pictures. Saves them under Generated/Doodles and builds the DoodleLibrary asset.
    /// </summary>
    public static class DoodlePainter
    {
        const int Size = 256;
        static readonly Color Ink = new Color32(0x3A, 0x2A, 0x22, 255);
        static readonly Color Paper = new Color32(0xFB, 0xF4, 0xE2, 255);
        static readonly Color Clear = new(1, 1, 1, 0);
        static Color C(string hex) => ArtKit.Hex(hex);

        // ------------------------------------------------------------------ library

        public static DoodleLibrary BuildLibrary()
        {
            var lib = ScriptableObject.CreateInstance<DoodleLibrary>();
            foreach (var (id, draw) in Claims()) lib.claims.Add(Entry("claim_" + id, id, Card(draw)));
            foreach (var (id, draw) in Subjects()) lib.subjects.Add(Entry("subject_" + id, id, Badge(draw)));
            foreach (var (id, draw) in Icons()) lib.icons.Add(Entry("icon_" + id, id, Plain(draw)));

            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "DoodleCard" };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); // both sides
            mat.renderQueue = 2450;
            AssetDatabase.CreateAsset(mat, $"{ArtKit.Root}/Doodles/DoodleCard.mat");
            lib.cardMaterial = mat;

            AssetDatabase.CreateAsset(lib, $"{ArtKit.Root}/Doodles/DoodleLibrary.asset");
            AssetDatabase.SaveAssets();
            return lib;
        }

        static DoodleLibrary.Entry Entry(string file, string id, FaceCanvas canvas) =>
            new() { id = id, texture = Save(file, canvas.EncodePng()) };

        static Texture2D Save(string name, byte[] png)
        {
            string path = $"{ArtKit.Root}/Doodles/{name}.png";
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.maxTextureSize = 256;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ frames

        /// <summary>A lie: an ink doodle on a cream card with rounded corners.</summary>
        static FaceCanvas Card(System.Action<FaceCanvas> draw)
        {
            var c = new FaceCanvas(Size, Clear);
            c.Polygon(RoundRect(0.04f, 0.04f, 0.96f, 0.96f, 0.12f), Ink);
            c.Polygon(RoundRect(0.075f, 0.075f, 0.925f, 0.925f, 0.09f), Paper);
            draw(c);
            return c;
        }

        /// <summary>A subject: a round badge.</summary>
        static FaceCanvas Badge(System.Action<FaceCanvas> draw)
        {
            var c = new FaceCanvas(Size, Clear);
            c.Disc(new Vector2(0.5f, 0.5f), 0.47f, Ink);
            c.Disc(new Vector2(0.5f, 0.5f), 0.425f, Paper);
            draw(c);
            return c;
        }

        static FaceCanvas Plain(System.Action<FaceCanvas> draw)
        {
            var c = new FaceCanvas(Size, Clear);
            draw(c);
            return c;
        }

        // ------------------------------------------------------------------ lies

        static IEnumerable<(string, System.Action<FaceCanvas>)> Claims()
        {
            yield return ("haunted", c =>
            {
                House(c, new Vector2(0.4f, 0.2f), 0.46f, C("9C8BB5"));
                Ghost(c, new Vector2(0.64f, 0.54f), 0.2f);
            });
            yield return ("sinking", c =>
            {
                House(c, new Vector2(0.5f, 0.3f), 0.48f, C("9C8BB5"), -16f);
                for (int i = 0; i < 2; i++) Waves(c, 0.24f - i * 0.08f, C("5E9FD0"));
            });
            yield return ("blessed", c =>
            {
                House(c, new Vector2(0.5f, 0.18f), 0.48f, C("F2E2A0"));
                c.Stroke(Ellipse(new Vector2(0.5f, 0.8f), new Vector2(0.17f, 0.05f)), 0.028f, C("E8B92E"));
                Sparkle(c, new Vector2(0.22f, 0.66f), 0.06f, C("E8B92E"));
                Sparkle(c, new Vector2(0.8f, 0.6f), 0.05f, C("E8B92E"));
            });
            yield return ("cursed", c =>
            {
                Cloud(c, new Vector2(0.5f, 0.6f), 0.3f, C("5B4A72"));
                c.Polygon(new[] { V(0.5f, 0.48f), V(0.4f, 0.3f), V(0.49f, 0.3f), V(0.42f, 0.13f), V(0.6f, 0.36f), V(0.51f, 0.36f), V(0.58f, 0.48f) }, C("F5CF4B"));
                Swirl(c, new Vector2(0.5f, 0.62f), 0.07f, C("D9C9F0"));
            });
            yield return ("hat_cursed", c =>
            {
                TopHat(c, new Vector2(0.5f, 0.16f), 0.5f);
                Cloud(c, new Vector2(0.5f, 0.78f), 0.2f, C("8E96A6"));
                for (int i = 0; i < 4; i++)
                {
                    float x = 0.36f + i * 0.09f;
                    c.Stroke(new[] { V(x, 0.66f), V(x - 0.02f, 0.6f) }, 0.022f, C("5E9FD0"));
                }
            });
            yield return ("moustache_wig", c =>
            {
                Moustache(c, new Vector2(0.45f, 0.45f), 0.5f, C("D3CECB"));
                c.Stroke(new[] { V(0.7f, 0.52f), V(0.78f, 0.66f) }, 0.016f, Ink);
                c.Polygon(new[] { V(0.73f, 0.66f), V(0.88f, 0.66f), V(0.88f, 0.8f), V(0.73f, 0.8f) }, C("F2D7A6"));
                c.Disc(V(0.76f, 0.73f), 0.015f, Ink);
                QuestionMark(c, new Vector2(0.28f, 0.74f), 0.1f, C("D9453B"));
            });
            yield return ("fairy_gold", c =>
            {
                c.Disc(V(0.38f, 0.44f), 0.19f, Ink);
                c.Disc(V(0.38f, 0.44f), 0.165f, C("F2C33C"));
                c.Stroke(Ellipse(V(0.38f, 0.44f), new Vector2(0.11f, 0.11f)), 0.016f, C("D29A1F"));
                Leaf(c, new Vector2(0.66f, 0.56f), 0.2f, -35f, C("8DC56C"));
                Sparkle(c, new Vector2(0.7f, 0.25f), 0.06f, C("E8B92E"));
                Sparkle(c, new Vector2(0.2f, 0.76f), 0.045f, C("E8B92E"));
            });
            yield return ("lucky", c =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + 45f;
                    Vector2 d = new(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    Heart(c, V(0.5f, 0.55f) + d * 0.13f, 0.13f, C("5FAE5A"), a - 90f);
                }
                c.Stroke(new[] { V(0.5f, 0.5f), V(0.53f, 0.32f), V(0.6f, 0.18f) }, 0.025f, C("4E8E4A"));
            });
            yield return ("in_love", c => Heart(c, new Vector2(0.5f, 0.5f), 0.36f, C("E3675F"), 0f));
            yield return ("fibber", c =>
            {
                PipHood(c, new Vector2(0.44f, 0.46f), 0.3f);
                // Crossed fingers behind the back: two crossed strokes.
                c.Stroke(new[] { V(0.7f, 0.2f), V(0.82f, 0.46f) }, 0.05f, C("F6CBAA"));
                c.Stroke(new[] { V(0.84f, 0.22f), V(0.72f, 0.46f) }, 0.05f, C("F6CBAA"));
                QuestionMark(c, new Vector2(0.8f, 0.72f), 0.1f, C("D9453B"));
            });
        }

        // ------------------------------------------------------------------ subjects

        static IEnumerable<(string, System.Action<FaceCanvas>)> Subjects()
        {
            yield return ("crump", c => { c.Disc(V(0.5f, 0.5f), 0.4f, C("6B4CA0")); TopHat(c, new Vector2(0.5f, 0.24f), 0.5f); });
            yield return ("manor", c => { House(c, new Vector2(0.44f, 0.2f), 0.44f, C("9C8BB5")); Tower(c); });
            yield return ("well", c =>
            {
                c.Polygon(new[] { V(0.3f, 0.2f), V(0.7f, 0.2f), V(0.7f, 0.45f), V(0.3f, 0.45f) }, C("B3AB9F"));
                c.Stroke(new[] { V(0.34f, 0.45f), V(0.34f, 0.68f) }, 0.03f, Ink);
                c.Stroke(new[] { V(0.66f, 0.45f), V(0.66f, 0.68f) }, 0.03f, Ink);
                c.Polygon(new[] { V(0.24f, 0.66f), V(0.76f, 0.66f), V(0.5f, 0.82f) }, C("D7735A"));
            });
            yield return ("tea", c =>
            {
                c.Ellipse(V(0.48f, 0.42f), new Vector2(0.2f, 0.16f), C("4E9F9C"));
                c.Stroke(new[] { V(0.66f, 0.44f), V(0.8f, 0.54f), V(0.82f, 0.6f) }, 0.035f, C("4E9F9C"));
                c.Stroke(Ellipse(V(0.27f, 0.44f), new Vector2(0.06f, 0.07f)), 0.03f, C("4E9F9C"));
                c.Disc(V(0.48f, 0.6f), 0.04f, C("4E9F9C"));
                c.Curve(V(0.44f, 0.7f), V(0.5f, 0.78f), V(0.46f, 0.86f), 0.018f, C("B3AB9F"));
            });
            yield return ("bakery", c =>
            {
                c.Ellipse(V(0.5f, 0.45f), new Vector2(0.3f, 0.17f), C("DFA04F"));
                for (int i = 0; i < 3; i++)
                    c.Stroke(new[] { V(0.36f + i * 0.13f, 0.38f), V(0.42f + i * 0.13f, 0.52f) }, 0.022f, C("C4823A"));
            });
            yield return ("shrine", c =>
            {
                c.CurveFill(V(0.32f, 0.3f), V(0.5f, 0.95f), V(0.68f, 0.3f), C("E8B92E"));
                c.Polygon(new[] { V(0.28f, 0.26f), V(0.72f, 0.26f), V(0.72f, 0.32f), V(0.28f, 0.32f) }, C("D29A1F"));
                c.Disc(V(0.5f, 0.22f), 0.05f, C("D29A1F"));
            });
            yield return ("fields", c =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = 0.36f + i * 0.14f;
                    c.Stroke(new[] { V(x, 0.2f), V(x, 0.62f) }, 0.02f, C("C49D74"));
                    for (int j = 0; j < 3; j++)
                        c.Ellipse(V(x, 0.58f + j * 0.07f), new Vector2(0.03f, 0.045f), C("E8B92E"));
                }
            });
            yield return ("pip", c => PipHood(c, new Vector2(0.5f, 0.5f), 0.34f));
            yield return ("pell", c => { c.Disc(V(0.5f, 0.5f), 0.4f, C("F2CFC1")); Bun(c, C("FAF7F2")); });
            yield return ("juno", c => { c.Disc(V(0.5f, 0.5f), 0.4f, C("6DB3AC")); Bun(c, C("DE6A5C")); });
            yield return ("hollis", c =>
            {
                c.Disc(V(0.5f, 0.5f), 0.4f, C("8DC56C"));
                c.Ellipse(V(0.5f, 0.44f), new Vector2(0.32f, 0.07f), C("F5CF4B"));
                c.CurveFill(V(0.32f, 0.44f), V(0.5f, 0.78f), V(0.68f, 0.44f), C("F5CF4B"));
            });
            yield return ("wren", c =>
            {
                c.Disc(V(0.5f, 0.5f), 0.4f, C("F7DC86"));
                c.CurveFill(V(0.26f, 0.3f), V(0.5f, 0.98f), V(0.74f, 0.3f), C("8FB3E0"));
                c.Disc(V(0.5f, 0.45f), 0.12f, C("F6CBAA"));
            });
        }

        // ------------------------------------------------------------------ HUD icons

        static IEnumerable<(string, System.Action<FaceCanvas>)> Icons()
        {
            // Three families, three shapes, three colours (docs/MAP-SLICE.md section 10):
            // meetings on an orange circle, hints on a yellow diamond, poster spots on a red square.
            yield return ("chat", c =>
            {
                MeetingBacking(c);
                c.Ellipse(V(0.5f, 0.56f), new Vector2(0.42f, 0.3f), Ink);
                c.Ellipse(V(0.5f, 0.56f), new Vector2(0.385f, 0.265f), Paper);
                c.Polygon(new[] { V(0.3f, 0.34f), V(0.22f, 0.14f), V(0.44f, 0.3f) }, Ink);
                for (int i = 0; i < 3; i++) c.Disc(V(0.34f + i * 0.16f, 0.56f), 0.045f, Ink);
            });
            yield return ("clock0", c => { Sun(c, V(0.5f, 0.32f), 0.2f, C("F7B84B")); Horizon(c); });
            yield return ("clock1", c => Sun(c, V(0.5f, 0.55f), 0.22f, C("F5CF4B")));
            yield return ("clock2", c => { Sun(c, V(0.5f, 0.45f), 0.22f, C("F08A4B")); Horizon(c); });
            yield return ("clock3", c =>
            {
                Crescent(c, V(0.46f, 0.55f), 0.28f, C("F6E2A9"));
                Sparkle(c, V(0.78f, 0.3f), 0.06f, C("F6E2A9"));
            });
            yield return ("whisper", c =>
            {
                c.Ellipse(V(0.36f, 0.5f), new Vector2(0.14f, 0.09f), C("D9453B"));
                c.Stroke(new[] { V(0.27f, 0.5f), V(0.45f, 0.5f) }, 0.02f, Ink);
                for (int i = 0; i < 3; i++)
                    c.Curve(V(0.58f + i * 0.1f, 0.34f - i * 0.02f), V(0.66f + i * 0.1f, 0.5f), V(0.58f + i * 0.1f, 0.66f + i * 0.02f), 0.025f, Ink);
            });
            yield return ("plant", c =>
            {
                PosterBacking(c);
                c.Disc(V(0.5f, 0.66f), 0.17f, C("D9453B"));
                c.Disc(V(0.46f, 0.7f), 0.05f, C("F2A49B"));
                c.Stroke(new[] { V(0.5f, 0.5f), V(0.5f, 0.14f) }, 0.035f, C("5E6772"));
            });
            yield return ("pickup", c =>
            {
                HintBacking(c);
                c.Polygon(new[] { V(0.36f, 0.32f), V(0.64f, 0.32f), V(0.6f, 0.6f), V(0.4f, 0.6f) }, C("F6CBAA"));
                for (int i = 0; i < 4; i++)
                    c.Stroke(new[] { V(0.4f + i * 0.067f, 0.58f), V(0.4f + i * 0.067f, 0.72f) }, 0.045f, C("F6CBAA"));
                c.Stroke(new[] { V(0.36f, 0.42f), V(0.28f, 0.54f) }, 0.05f, C("F6CBAA"));
            });
            yield return ("wait", c =>
            {
                c.Polygon(new[] { V(0.3f, 0.82f), V(0.7f, 0.82f), V(0.5f, 0.5f) }, C("C49D74"));
                c.Polygon(new[] { V(0.3f, 0.18f), V(0.7f, 0.18f), V(0.5f, 0.5f) }, C("C49D74"));
                c.Polygon(new[] { V(0.38f, 0.24f), V(0.62f, 0.24f), V(0.5f, 0.42f) }, C("E6D3AC"));
                c.Stroke(new[] { V(0.26f, 0.84f), V(0.74f, 0.84f) }, 0.04f, Ink);
                c.Stroke(new[] { V(0.26f, 0.16f), V(0.74f, 0.16f) }, 0.04f, Ink);
            });
            yield return ("unlock", c =>
            {
                c.Disc(V(0.5f, 0.58f), 0.24f, C("F5CF4B"));
                c.Polygon(new[] { V(0.4f, 0.36f), V(0.6f, 0.36f), V(0.58f, 0.22f), V(0.42f, 0.22f) }, C("B3AB9F"));
                for (int i = 0; i < 5; i++)
                {
                    float a = (30f + i * 30f) * Mathf.Deg2Rad;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                    c.Stroke(new[] { V(0.5f, 0.58f) + d * 0.3f, V(0.5f, 0.58f) + d * 0.42f }, 0.03f, C("E8B92E"));
                }
            });
            yield return ("caught", c =>
            {
                c.Polygon(new[] { V(0.42f, 0.85f), V(0.58f, 0.85f), V(0.54f, 0.35f), V(0.46f, 0.35f) }, C("D9453B"));
                c.Disc(V(0.5f, 0.2f), 0.07f, C("D9453B"));
            });
            yield return ("refuse", c =>
            {
                c.Stroke(new[] { V(0.24f, 0.24f), V(0.76f, 0.76f) }, 0.09f, C("D9453B"));
                c.Stroke(new[] { V(0.76f, 0.24f), V(0.24f, 0.76f) }, 0.09f, C("D9453B"));
            });
            yield return ("already", c => c.Stroke(new[] { V(0.22f, 0.52f), V(0.42f, 0.3f), V(0.8f, 0.76f) }, 0.09f, C("5FAE5A")));
            yield return ("listen", c =>
            {
                HintBacking(c);
                c.Ellipse(V(0.5f, 0.52f), new Vector2(0.22f, 0.32f), C("F6CBAA"));
                c.Curve(V(0.42f, 0.64f), V(0.56f, 0.74f), V(0.58f, 0.52f), 0.03f, C("C98B6E"));
                c.Curve(V(0.58f, 0.52f), V(0.6f, 0.36f), V(0.48f, 0.34f), 0.03f, C("C98B6E"));
            });
            yield return ("eye", c =>
            {
                HintBacking(c);
                c.Ellipse(V(0.5f, 0.5f), new Vector2(0.36f, 0.2f), Ink);
                c.Ellipse(V(0.5f, 0.5f), new Vector2(0.32f, 0.16f), Paper);
                c.Disc(V(0.5f, 0.5f), 0.11f, C("4B3426"));
                c.Disc(V(0.47f, 0.54f), 0.03f, Paper);
            });
            yield return ("left", c =>
            {
                c.Polygon(RoundRect(0.2f, 0.2f, 0.8f, 0.66f, 0.06f), C("A86B45"));
                c.Stroke(new[] { V(0.4f, 0.66f), V(0.4f, 0.76f), V(0.6f, 0.76f), V(0.6f, 0.66f) }, 0.035f, Ink);
                c.Stroke(new[] { V(0.2f, 0.44f), V(0.8f, 0.44f) }, 0.025f, C("8A5536"));
            });
            yield return ("saved", c =>
            {
                c.Ellipse(V(0.5f, 0.36f), new Vector2(0.3f, 0.16f), C("DFA04F"));
                Heart(c, V(0.5f, 0.7f), 0.18f, C("E3675F"), 0f);
            });
            yield return ("dawn", c => { Sun(c, V(0.5f, 0.4f), 0.24f, C("F7B84B")); Horizon(c); });
            // Crump's reasons to stay: his rent (coins), his standing (top hat), his manor (house).
            yield return ("reason_rent", c =>
            {
                for (int i = 0; i < 4; i++)
                {
                    c.Ellipse(V(0.42f, 0.26f + i * 0.09f), new Vector2(0.2f, 0.07f), Ink);
                    c.Ellipse(V(0.42f, 0.26f + i * 0.09f), new Vector2(0.18f, 0.055f), C("F2C33C"));
                }
                c.Disc(V(0.68f, 0.4f), 0.15f, Ink);
                c.Disc(V(0.68f, 0.4f), 0.13f, C("F2C33C"));
                c.Stroke(Ellipse(V(0.68f, 0.4f), new Vector2(0.08f, 0.08f)), 0.014f, C("D29A1F"));
            });
            yield return ("reason_standing", c => TopHat(c, new Vector2(0.5f, 0.2f), 0.62f));
            yield return ("reason_manor", c => { House(c, new Vector2(0.44f, 0.16f), 0.5f, C("9C8BB5")); Tower(c); });
            yield return ("goal", c =>
            {
                c.Polygon(RoundRect(0.2f, 0.12f, 0.8f, 0.88f, 0.05f), Paper);
                c.Stroke(new[] { V(0.2f, 0.12f), V(0.8f, 0.12f), V(0.8f, 0.88f), V(0.2f, 0.88f), V(0.2f, 0.12f) }, 0.025f, Ink);
                TopHat(c, new Vector2(0.5f, 0.56f), 0.36f);
                c.Stroke(new[] { V(0.3f, 0.42f), V(0.7f, 0.42f) }, 0.03f, C("D9453B"));
                for (int i = 0; i < 3; i++) c.Stroke(new[] { V(0.3f, 0.32f - i * 0.07f), V(0.7f, 0.32f - i * 0.07f) }, 0.018f, Ink);
            });
            yield return ("shoo", c =>
            {
                c.Stroke(new[] { V(0.22f, 0.5f), V(0.72f, 0.5f) }, 0.08f, C("D9453B"));
                c.Polygon(new[] { V(0.66f, 0.68f), V(0.86f, 0.5f), V(0.66f, 0.32f) }, C("D9453B"));
                c.Stroke(new[] { V(0.18f, 0.24f), V(0.18f, 0.76f) }, 0.04f, C("966A4E"));
            });
        }

        // ------------------------------------------------------------------ drawing helpers

        static Vector2 V(float x, float y) => new(x, y);

        static void MeetingBacking(FaceCanvas c)
        {
            c.Disc(V(0.5f, 0.5f), 0.48f, Ink);
            c.Disc(V(0.5f, 0.5f), 0.455f, C("E8803A"));
        }

        static void HintBacking(FaceCanvas c)
        {
            c.Polygon(new[] { V(0.5f, 0.99f), V(0.99f, 0.5f), V(0.5f, 0.01f), V(0.01f, 0.5f) }, Ink);
            c.Polygon(new[] { V(0.5f, 0.95f), V(0.95f, 0.5f), V(0.5f, 0.05f), V(0.05f, 0.5f) }, C("F5CF4B"));
        }

        static void PosterBacking(FaceCanvas c)
        {
            c.Polygon(RoundRect(0.06f, 0.06f, 0.94f, 0.94f, 0.06f), Ink);
            c.Polygon(RoundRect(0.09f, 0.09f, 0.91f, 0.91f, 0.05f), C("F2B6AE"));
        }

        static List<Vector2> RoundRect(float x0, float y0, float x1, float y1, float r)
        {
            var pts = new List<Vector2>();
            void Corner(float cx, float cy, float a0)
            {
                for (int i = 0; i <= 6; i++)
                {
                    float a = (a0 + i * 15f) * Mathf.Deg2Rad;
                    pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r));
                }
            }
            Corner(x1 - r, y0 + r, -90f);
            Corner(x1 - r, y1 - r, 0f);
            Corner(x0 + r, y1 - r, 90f);
            Corner(x0 + r, y0 + r, 180f);
            return pts;
        }

        static List<Vector2> Ellipse(Vector2 c, Vector2 r, int n = 40)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                pts.Add(c + new Vector2(Mathf.Cos(a) * r.x, Mathf.Sin(a) * r.y));
            }
            return pts;
        }

        static Vector2 Rot(Vector2 p, Vector2 pivot, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            Vector2 d = p - pivot;
            return pivot + new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
        }

        /// <summary>A house of the given width standing on <paramref name="baseCentre"/>.</summary>
        static void House(FaceCanvas c, Vector2 baseCentre, float w, Color wall, float tilt = 0f)
        {
            float h = w * 0.72f;
            Vector2 b = baseCentre;
            Vector2[] body = { b + V(-w / 2, 0), b + V(w / 2, 0), b + V(w / 2, h), b + V(-w / 2, h) };
            Vector2[] roof = { b + V(-w / 2 - 0.04f, h), b + V(w / 2 + 0.04f, h), b + V(0, h + w * 0.5f) };
            Vector2[] door = { b + V(-0.05f, 0), b + V(0.05f, 0), b + V(0.05f, h * 0.45f), b + V(-0.05f, h * 0.45f) };
            Vector2 pivot = b;
            Vector2[] R(Vector2[] pts) { var o = new Vector2[pts.Length]; for (int i = 0; i < pts.Length; i++) o[i] = Rot(pts[i], pivot, tilt); return o; }
            c.Polygon(R(Outline(body, 0.018f)), Ink);
            c.Polygon(R(body), wall);
            c.Polygon(R(Outline(roof, 0.02f)), Ink);
            c.Polygon(R(roof), C("D7735A"));
            c.Polygon(R(door), C("4E9F9C"));
            Vector2 win = Rot(b + V(w * 0.25f, h * 0.6f), pivot, tilt);
            c.Disc(win, w * 0.08f, C("BCD8E6"));
        }

        /// <summary>Grows a convex polygon outward a little, for an ink outline drawn underneath.</summary>
        static Vector2[] Outline(Vector2[] pts, float by)
        {
            Vector2 centre = Vector2.zero;
            foreach (var p in pts) centre += p;
            centre /= pts.Length;
            var o = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) o[i] = pts[i] + (pts[i] - centre).normalized * by;
            return o;
        }

        static void Tower(FaceCanvas c)
        {
            c.Polygon(new[] { V(0.64f, 0.2f), V(0.78f, 0.2f), V(0.78f, 0.62f), V(0.64f, 0.62f) }, C("7D6A9A"));
            c.Polygon(new[] { V(0.6f, 0.62f), V(0.82f, 0.62f), V(0.71f, 0.84f) }, C("553A85"));
        }

        static void Ghost(FaceCanvas c, Vector2 centre, float r)
        {
            var body = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.PI * i / 16f;
                body.Add(centre + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            for (int i = 0; i <= 6; i++)
            {
                float x = -r + 2f * r * i / 6f;
                float y = -r * 1.1f + (i % 2 == 0 ? 0f : r * 0.22f);
                body.Add(centre + new Vector2(-x, y));
            }
            var ink = new List<Vector2>();
            foreach (var p in body) ink.Add(centre + (p - centre) * 1.09f);
            c.Polygon(ink, Ink);
            c.Polygon(body, C("FFFFFF"));
            c.Ellipse(centre + V(-r * 0.35f, r * 0.2f), new Vector2(r * 0.12f, r * 0.18f), Ink);
            c.Ellipse(centre + V(r * 0.35f, r * 0.2f), new Vector2(r * 0.12f, r * 0.18f), Ink);
            c.Ellipse(centre + V(0, -r * 0.3f), new Vector2(r * 0.14f, r * 0.2f), Ink);
        }

        static void Cloud(FaceCanvas c, Vector2 centre, float r, Color col)
        {
            Vector2[] lumps = { V(-0.5f, 0f), V(0f, 0.25f), V(0.5f, 0f), V(-0.2f, -0.1f), V(0.25f, -0.12f) };
            foreach (var l in lumps) c.Disc(centre + l * r, r * 0.52f, Ink);
            foreach (var l in lumps) c.Disc(centre + l * r, r * 0.46f, col);
        }

        static void Waves(FaceCanvas c, float y, Color col)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 24; i++)
            {
                float x = 0.14f + 0.72f * i / 24f;
                pts.Add(new Vector2(x, y + Mathf.Sin(i * 0.8f) * 0.02f));
            }
            c.Stroke(pts, 0.028f, col);
        }

        static void Sparkle(FaceCanvas c, Vector2 p, float r, Color col)
        {
            c.Polygon(new[] { p + V(0, r), p + V(r * 0.25f, r * 0.25f), p + V(r, 0), p + V(r * 0.25f, -r * 0.25f),
                p + V(0, -r), p + V(-r * 0.25f, -r * 0.25f), p + V(-r, 0), p + V(-r * 0.25f, r * 0.25f) }, col);
        }

        static void Swirl(FaceCanvas c, Vector2 p, float r, Color col)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f;
                float a = t * Mathf.PI * 3.2f;
                pts.Add(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * t));
            }
            c.Stroke(pts, 0.018f, col);
        }

        static void TopHat(FaceCanvas c, Vector2 baseCentre, float w)
        {
            Vector2 b = baseCentre;
            c.Ellipse(b + V(0, 0.02f), new Vector2(w * 0.5f, w * 0.09f), C("2E2B32"));
            c.Polygon(new[] { b + V(-w * 0.3f, 0.02f), b + V(w * 0.3f, 0.02f), b + V(w * 0.32f, w * 0.75f), b + V(-w * 0.32f, w * 0.75f) }, C("2E2B32"));
            c.Polygon(new[] { b + V(-w * 0.305f, w * 0.1f), b + V(w * 0.305f, w * 0.1f), b + V(w * 0.31f, w * 0.2f), b + V(-w * 0.31f, w * 0.2f) }, C("553A85"));
        }

        static void Moustache(FaceCanvas c, Vector2 centre, float w, Color col)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                c.CurveFill(centre, centre + V(s * w * 0.3f, w * 0.18f), centre + V(s * w * 0.5f, w * 0.06f), col);
                c.CurveFill(centre + V(0, -0.01f), centre + V(s * w * 0.3f, -w * 0.08f), centre + V(s * w * 0.5f, w * 0.06f), col);
                c.Curve(centre + V(s * w * 0.5f, w * 0.06f), centre + V(s * w * 0.58f, w * 0.18f), centre + V(s * w * 0.48f, w * 0.2f), 0.02f, col);
            }
            c.Disc(centre + V(0, 0.01f), w * 0.07f, col);
        }

        static void QuestionMark(FaceCanvas c, Vector2 p, float s, Color col)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 14; i++)
            {
                float a = Mathf.PI * (1.1f - i / 14f * 1.6f);
                pts.Add(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * 0.6f + V(0, s * 0.3f));
            }
            pts.Add(p + V(0, -s * 0.35f));
            c.Stroke(pts, s * 0.25f, col);
            c.Disc(p + V(0, -s * 0.75f), s * 0.16f, col);
        }

        static void Leaf(FaceCanvas c, Vector2 p, float s, float deg, Color col)
        {
            Vector2 a = p + (Vector2)(Quaternion.Euler(0, 0, deg) * new Vector3(-s, 0));
            Vector2 b = p + (Vector2)(Quaternion.Euler(0, 0, deg) * new Vector3(s, 0));
            Vector2 n = (Vector2)(Quaternion.Euler(0, 0, deg) * new Vector3(0, s * 0.9f));
            c.CurveFill(a, p + n, b, col);
            c.CurveFill(a, p - n, b, col);
            c.Stroke(new[] { a, b }, 0.016f, C("4E8E4A"));
        }

        static void Heart(FaceCanvas c, Vector2 p, float s, Color col, float deg)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2 * t) - 2f * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                pts.Add(Rot(p + new Vector2(x, y) * (s / 17f), p, deg));
            }
            c.Polygon(pts, col);
        }

        static void PipHood(FaceCanvas c, Vector2 p, float r)
        {
            c.Disc(p, r * 1.06f, Ink);
            c.Disc(p, r, C("FFC530"));
            c.Disc(p + V(0, -r * 0.08f), r * 0.66f, C("F6CBAA"));
            c.Disc(p + V(-r * 0.22f, 0), r * 0.07f, Ink);
            c.Disc(p + V(r * 0.22f, 0), r * 0.07f, Ink);
            c.Curve(p + V(-r * 0.25f, -r * 0.28f), p + V(0, -r * 0.42f), p + V(r * 0.28f, -r * 0.24f), 0.016f, Ink);
        }

        static void Bun(FaceCanvas c, Color col)
        {
            c.Disc(V(0.5f, 0.42f), 0.2f, C("F6CBAA"));
            c.Ellipse(V(0.5f, 0.66f), new Vector2(0.24f, 0.12f), col);
        }

        static void Sun(FaceCanvas c, Vector2 p, float r, Color col)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                c.Stroke(new[] { p + d * r * 1.25f, p + d * r * 1.6f }, 0.03f, col);
            }
            c.Disc(p, r, col);
        }

        /// <summary>A green hill in front of the sun (the canvas can't erase, so it covers).</summary>
        static void Horizon(FaceCanvas c)
        {
            c.CurveFill(V(0.02f, 0.06f), V(0.5f, 0.52f), V(0.98f, 0.06f), C("9CC47A"));
            c.Curve(V(0.02f, 0.06f), V(0.5f, 0.52f), V(0.98f, 0.06f), 0.03f, Ink);
        }

        /// <summary>A crescent moon: the outer arc, then back along a smaller, offset arc.</summary>
        static void Crescent(FaceCanvas c, Vector2 p, float r, Color col)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 20; i++)
            {
                float a = Mathf.Lerp(55f, 305f, i / 20f) * Mathf.Deg2Rad;
                pts.Add(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            // Back along the left side of a smaller circle further right: θ from 260° down to 100°.
            float ri = r * 0.83f;
            Vector2 q = p + new Vector2(r * 0.715f, 0f);
            for (int i = 0; i <= 20; i++)
            {
                float a = Mathf.Lerp(260f, 100f, i / 20f) * Mathf.Deg2Rad;
                pts.Add(q + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ri);
            }
            c.Polygon(pts, col);
        }
    }
}

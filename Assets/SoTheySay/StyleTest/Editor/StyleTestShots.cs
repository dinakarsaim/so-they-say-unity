using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SoTheySay.StyleTest.EditorTools
{
    /// <summary>Renders the style test at fixed moments of its loop to Captures/StyleTest/.</summary>
    public static class StyleTestShots
    {
        public static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "StyleTest"));

        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            var d = UnityEngine.Object.FindAnyObjectByType<StyleTestDirector>();
            var cam = d.cam;
            Vector3 look = d.lookAt;
            float dist = d.distance, pitch = d.pitch;

            void Shot(string name, float t, float yaw = 0, Vector3? at = null, float? distance = null, float? p = null, int w = 1600, int h = 900)
            {
                cam.aspect = (float)w / h;
                d.yaw = yaw;
                d.lookAt = at ?? look;
                d.distance = distance ?? dist;
                d.pitch = p ?? pitch;
                d.Evaluate(t);
                File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), Render(cam, w, h).EncodeToPNG());
            }

            d.Evaluate(14);
            Render(cam, 64, 64); // warm-up: the first frame can read stale material data
            Shot("01_midday", 14);
            Shot("02_whisper", 3.7f);
            Shot("03_evening", 24);
            Shot("04_night", 37);
            Shot("05_dawn_colouring_in", 48.2f);
            Shot("06_dawn_it_came_true", 57);
            Shot("07_turned_left", 14, -38);
            Shot("08_turned_right", 14, 40);
            Shot("09_close_hedge", 14, -8, new Vector3(-1.0f, 1.0f, 1.4f), 7.5f, 9f);
            Shot("10_close_night", 38, 6, new Vector3(-0.6f, 1.0f, 2.2f), 7.5f, 11f);

            // Belief sheet: Juno heard it / half sure / certain.
            var tiles = new List<Texture2D>();
            foreach (float level in new[] { 0f, 0.45f, 0.86f })
            {
                cam.aspect = 480f / 640f;
                d.yaw = 0; d.pitch = 5; d.distance = 4.6f;
                d.lookAt = d.juno.transform.position + Vector3.up * 0.95f;
                d.Evaluate(14);
                d.juno.fill = level;
                d.juno.Apply(14, cam);
                d.doodle.alpha = level > 0.8f ? 1 : 0;
                d.doodle.Apply(14, cam);
                tiles.Add(Render(cam, 480, 640));
            }
            var sheet = new Texture2D(480 * tiles.Count, 640, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i * 480, 0, 480, 640, tiles[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, "11_belief_scale.png"), sheet.EncodeToPNG());

            // The game's own view, cards vs 3D figures: each sheet has the drawn cards on top, 3D figures below.
            Texture2D Both(Action pose, float t, int w, int h)
            {
                var pair = new List<Texture2D>();
                foreach (bool fig in new[] { false, true })
                {
                    d.figures = fig;
                    cam.aspect = (float)w / h;
                    pose();
                    d.Evaluate(t);
                    Render(cam, 64, 64);
                    d.Evaluate(t);
                    pair.Add(Render(cam, w, h));
                }
                var both = new Texture2D(w, h * 2 + 8, TextureFormat.RGB24, false);
                var gap = new Color[w * 8];
                for (int i = 0; i < gap.Length; i++) gap[i] = new Color(0.16f, 0.17f, 0.27f);
                both.SetPixels(0, h * 2 + 8 - h, w, h, pair[0].GetPixels());
                both.SetPixels(0, h, w, 8, gap);
                both.SetPixels(0, 0, w, h, pair[1].GetPixels());
                both.Apply();
                return both;
            }
            void Save(string name, Texture2D tex) => File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());

            d.behindPip = true; d.behindYaw = 0; d.posed = true;
            // Night: Pip creeps up while Crump has turned to stare at his manor; Juno stands side-on.
            Save("13_behind_pip_night", Both(() =>
            {
                d.posedPip = new Vector3(0.3f, 0, 0.1f);
                d.posedPipFacing = 78; d.posedJunoFacing = 180; d.posedCrumpFacing = 62;
            }, 36, 1280, 720));
            // Day: Pip walks up the lane towards Juno, who turns to Pip; Crump watches Juno.
            Save("14_behind_pip_day", Both(() =>
            {
                d.posedPip = new Vector3(-1.6f, 0, -0.4f);
                d.posedPipFacing = 70; d.posedJunoFacing = -127; d.posedCrumpFacing = -106;
            }, 14, 1280, 720));
            // Night, Crump looks round: is he facing Pip or not?
            Save("15_behind_pip_caught", Both(() =>
            {
                d.posedPip = new Vector3(0.3f, 0, 0.1f);
                d.posedPipFacing = 78; d.posedJunoFacing = 180; d.posedCrumpFacing = -120;
            }, 36, 1280, 720));
            d.behindPip = false;

            // Turntable: Crump on open ground, facing the default camera, seen from 8 sides. Which way is he facing?
            Vector3 crumpHome = d.crump.transform.position;
            Vector3 open = new(0, 0, -9);
            d.crump.transform.position = open;
            d.crumpFigure.position = open;
            foreach (bool fig in new[] { false, true })
            {
                const int tw = 320, th = 440;
                var grid = new Texture2D(tw * 4, th * 2, TextureFormat.RGB24, false);
                for (int i = 0; i < 8; i++)
                {
                    d.figures = fig;
                    d.posedPip = new Vector3(-2.4f, 0, 2.2f);
                    d.posedPipFacing = 165; d.posedJunoFacing = 180; d.posedCrumpFacing = 180;
                    cam.aspect = (float)tw / th;
                    d.yaw = i * 45; d.pitch = 8; d.distance = 6f;
                    d.lookAt = open + Vector3.up * 1.25f;
                    d.Evaluate(14);
                    if (i == 0) { Render(cam, 64, 64); d.Evaluate(14); }
                    grid.SetPixels((i % 4) * tw, (1 - i / 4) * th, tw, th, Render(cam, tw, th).GetPixels());
                }
                grid.Apply();
                Save(fig ? "16_turntable_figure" : "16_turntable_card", grid);
            }
            d.crump.transform.position = crumpHome;
            d.crumpFigure.position = crumpHome;
            d.posed = false; d.figures = false;

            // A low-res frame sequence of the whole loop, for a moving preview.
            string seq = Path.Combine(OutDir, "seq");
            Directory.CreateDirectory(seq);
            for (int i = 0; i < 128; i++)
            {
                cam.aspect = 640f / 360f;
                d.yaw = Mathf.Sin(i * 0.5f * 0.22f) * 2.5f; d.lookAt = look; d.distance = dist; d.pitch = pitch;
                d.Evaluate(i * 0.5f);
                File.WriteAllBytes(Path.Combine(seq, $"f{i:000}.png"), Render(cam, 640, 360).EncodeToPNG());
            }

            d.yaw = 0; d.lookAt = look; d.distance = dist; d.pitch = pitch;
            cam.ResetAspect();
            d.Evaluate(d.previewTime);
            Debug.Log("[StyleTest] Captures written to " + OutDir);
        }

        public static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            return tex;
        }
    }
}

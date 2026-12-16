using System;
using System.Collections.Generic;
using System.IO;
using SoTheySay.Characters;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Renders a fixed tour of the look-test scene to Captures/ in the project folder:
    /// gameplay views, close-ups of both faces, a sheet of Pip's expressions and wide shots.
    /// </summary>
    public static class LookTestShots
    {
        public static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures"));

        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            var pip = GameObject.Find("Pip").transform;
            var crump = GameObject.Find("Crump").transform;
            var pipFace = pip.GetComponent<FaceSwitcher>();
            var crumpFace = crump.GetComponent<FaceSwitcher>();
            var main = Camera.main;

            var go = new GameObject("ShotCamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.enabled = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;

            void Pose(Transform t, Vector3 pos, float yaw)
            {
                t.position = pos;
                t.rotation = Quaternion.Euler(0, yaw, 0);
            }

            void Shot(string name, Vector3 from, Vector3 at, float fov = 46f, int w = 1600, int h = 900)
            {
                cam.fieldOfView = fov;
                cam.transform.position = from;
                cam.transform.LookAt(at);
                File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), Render(cam, w, h).EncodeToPNG());
            }

            Vector3 p = LookTestBuilder.PipStart;
            Pose(pip, p, 0);
            Pose(crump, LookTestBuilder.CrumpStart, LookTestBuilder.CrumpYaw);
            pipFace.Set("cheeky");
            crumpFace.Set("smug");

            Render(cam, 64, 64); // warm-up: the first frame can read stale material data
            Shot("01_gameplay", p + new Vector3(0, 1.75f, -4f), p + new Vector3(0, 0.9f, 3f));
            Shot("02_establishing", new Vector3(-11f, 7.5f, -13f), new Vector3(1f, 1.2f, 5f));
            Shot("03_pip_close", p + new Vector3(0.45f, 1.0f, 1.35f), p + new Vector3(0, 0.78f, 0), 38f);

            // Pip meets Crump by the well.
            Vector3 meet = new(0.55f, 0, 1.75f);
            Vector3 toCrump = LookTestBuilder.CrumpStart - meet;
            Pose(pip, meet, Mathf.Atan2(toCrump.x, toCrump.z) * Mathf.Rad2Deg);
            Pose(crump, LookTestBuilder.CrumpStart, Mathf.Atan2(-toCrump.x, -toCrump.z) * Mathf.Rad2Deg);
            pipFace.Set("innocent");
            crumpFace.Set("suspicious");
            Shot("04_meeting", new Vector3(-2.6f, 1.3f, 2.0f), new Vector3(1.0f, 1.0f, 2.7f), 42f);

            Vector3 cf = crump.forward;
            crumpFace.Set("smug");
            Shot("05_crump_close", crump.position + cf * 1.35f + Vector3.up * 1.72f + crump.right * 0.3f, crump.position + Vector3.up * 1.62f, 38f);

            Pose(pip, p, 0);
            Pose(crump, LookTestBuilder.CrumpStart, LookTestBuilder.CrumpYaw);
            pipFace.Set("sneaky");
            Shot("06_bakery", new Vector3(-2.8f, 1.5f, 0.2f), new Vector3(0.4f, 2.5f, 8.5f));
            Shot("07_high", new Vector3(8.5f, 11f, -8.5f), new Vector3(0, 0, 4f), 44f);
            Pose(pip, new Vector3(0.2f, 0, -9f), 0);
            Shot("08_lane", new Vector3(-0.9f, 1.0f, -13.6f), new Vector3(0.4f, 1.1f, -3f));

            // A sheet of Pip's faces.
            Pose(pip, p, 0);
            var tiles = new List<Texture2D>();
            foreach (string mood in CharacterBuilder.PipMoods)
            {
                pipFace.Set(mood);
                cam.fieldOfView = 26f;
                cam.transform.position = p + new Vector3(0.25f, 0.95f, 1.6f);
                cam.transform.LookAt(p + new Vector3(0, 0.84f, 0));
                tiles.Add(Render(cam, 512, 512));
            }
            var sheet = new Texture2D(512 * tiles.Count, 512, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i * 512, 0, 512, 512, tiles[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, "09_pip_faces.png"), sheet.EncodeToPNG());

            Turnaround(cam, pip, p, 0.55f, 2.6f, "10_pip_turnaround");
            Pose(pip, p, 0);
            Turnaround(cam, crump, new Vector3(0f, 0, -1.6f), 0.95f, 3.8f, "11_crump_turnaround");
            Pose(crump, LookTestBuilder.CrumpStart, LookTestBuilder.CrumpYaw);

            pipFace.Set("cheeky");
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log("[LookTest] Captures written to " + OutDir);
        }

        /// <summary>Front, three-quarter, side and back views of a character, side by side.</summary>
        static void Turnaround(Camera cam, Transform who, Vector3 spot, float lookHeight, float distance, string name)
        {
            var tiles = new List<Texture2D>();
            foreach (float yaw in new[] { 180f, 140f, 90f, 0f })
            {
                who.position = spot;
                who.rotation = Quaternion.Euler(0, yaw, 0);
                cam.fieldOfView = 30f;
                cam.transform.position = spot + new Vector3(0, lookHeight + 0.15f, -distance);
                cam.transform.LookAt(spot + Vector3.up * lookHeight);
                tiles.Add(Render(cam, 480, 640));
            }
            var sheet = new Texture2D(480 * tiles.Count, 640, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i * 480, 0, 480, 640, tiles[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), sheet.EncodeToPNG());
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

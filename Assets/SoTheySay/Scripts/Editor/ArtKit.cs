using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// The look test's palette, materials and mesh cache. Every colour in the scene comes
    /// from <see cref="Palette"/>, so the whole look can be retuned in one place.
    /// Generated meshes and materials are saved under Assets/SoTheySay/Generated.
    /// </summary>
    public class ArtKit
    {
        /// <summary>Where generated assets go. Each scene builder sets its own folder, so building
        /// one scene never deletes another's assets.</summary>
        public static string Root = "Assets/SoTheySay/Generated";

        /// <summary>Soft, warm storybook palette. Matte world, slightly glossier characters.</summary>
        public static readonly Dictionary<string, string> Palette = new()
        {
            // ground
            ["grass"] = "9CC47A", ["grassDark"] = "8BB86D", ["grassLight"] = "AFD48C",
            ["path"] = "E6D3AC", ["cobble"] = "D7C39D", ["cobbleLight"] = "EADCBD", ["cobbleDark"] = "C8B38D",
            // buildings
            ["cream"] = "F6EBD6", ["pink"] = "F2CFC1", ["sage"] = "DAE5C9", ["sky"] = "D3E1EC", ["butter"] = "F6E2A9",
            ["roof"] = "D7735A", ["roofDark"] = "B65E4B", ["roofPlum"] = "9E6B83", ["roofSlate"] = "7D90A8",
            ["timber"] = "966A4E", ["timberLight"] = "C49D74", ["glass"] = "BCD8E6",
            ["doorTeal"] = "4E9F9C", ["doorRed"] = "C45A4C", ["doorBlue"] = "5D84B5", ["shutterTeal"] = "6DB3AC",
            ["stone"] = "D0C9BD", ["stoneDark"] = "B3AB9F", ["brick"] = "C97B62",
            // plants
            ["hedge"] = "5F9C5A", ["hedgeLight"] = "73AF68", ["foliage"] = "8DC56C", ["foliageDark"] = "70AD5D",
            ["foliageWarm"] = "A9C964", ["trunk"] = "9A6D52",
            ["flowerPink"] = "F09AB0", ["flowerWhite"] = "FFF7EC", ["flowerYellow"] = "F5CF4B", ["flowerBlue"] = "8DB1E6",
            ["flowerRed"] = "E3675F",
            // props
            ["fence"] = "F6F0E2", ["bread"] = "DFA04F", ["breadDark"] = "C4823A", ["sack"] = "EEE4D0",
            ["metal"] = "5E6772", ["water"] = "73B6C6", ["awningRed"] = "DE6A5C", ["lampGlow"] = "FBE3A2",
            ["clothBlue"] = "8FB3E0", ["clothPink"] = "F2B6C6", ["clothYellow"] = "F7DC86",
            // distance
            ["hill"] = "A9CB8B", ["hillFar"] = "BCD5A6",
            // Pip
            ["pipYellow"] = "FFC530", ["pipYellowDark"] = "E8A91E", ["pipTeal"] = "2E9E92", ["skin"] = "F6CBAA",
            ["satchel"] = "A86B45", ["satchelDark"] = "8A5536", ["hairBrown"] = "7A4A30", ["notebook"] = "D9453B",
            // Crump
            ["crumpPurple"] = "6B4CA0", ["crumpPurpleDark"] = "553A85", ["crumpGold"] = "E2AE3C", ["crumpGrey"] = "57525E",
            ["black"] = "2E2B32", ["crumpSkin"] = "F2C2A2", ["crumpHair"] = "D3CECB", ["white"] = "FAF7F2",
        };

        static readonly HashSet<string> Glossy = new()
        {
            "pipYellow", "pipYellowDark", "pipTeal", "satchel", "satchelDark", "notebook",
            "crumpPurple", "crumpPurpleDark", "crumpGold", "crumpGrey", "black", "white", "glass", "water", "metal",
        };

        readonly Dictionary<string, Material> materials = new();
        readonly Dictionary<string, Mesh> meshes = new();
        public System.Random Rng = new(7);

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color c) ? c : Color.magenta;

        public static void ResetFolders()
        {
            if (AssetDatabase.IsValidFolder(Root)) AssetDatabase.DeleteAsset(Root);
            int slash = Root.LastIndexOf('/');
            AssetDatabase.CreateFolder(Root.Substring(0, slash), Root.Substring(slash + 1));
            foreach (string sub in new[] { "Meshes", "Materials", "Faces", "Lighting", "Doodles" })
                AssetDatabase.CreateFolder(Root, sub);
        }

        public Material Mat(string name)
        {
            if (materials.TryGetValue(name, out var m)) return m;
            if (!Palette.TryGetValue(name, out string hex)) throw new ArgumentException("No palette colour " + name);
            m = NewLit(Hex(hex), Glossy.Contains(name) ? 0.32f : 0.08f, Glossy.Contains(name));
            m.name = name;
            AssetDatabase.CreateAsset(m, $"{Root}/Materials/{name}.mat");
            materials[name] = m;
            return m;
        }

        public static Material NewLit(Color color, float smoothness, bool highlights)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (!highlights)
            {
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            return m;
        }

        /// <summary>Returns a cached mesh, building and saving it the first time.</summary>
        public Mesh Mesh(string key, Func<Mesh> make)
        {
            if (meshes.TryGetValue(key, out var m)) return m;
            m = make();
            m.name = key;
            string safe = key.Replace('/', '_').Replace(' ', '_');
            AssetDatabase.CreateAsset(m, $"{Root}/Meshes/{safe}.asset");
            meshes[key] = m;
            return m;
        }

        public Mesh Box(float x, float y, float z, float r = 0.06f, int seg = 3) =>
            Mesh($"box_{x:0.###}_{y:0.###}_{z:0.###}_{r:0.###}_{seg}",
                () => Art.MeshKit.RoundedBox(new Vector3(x, y, z), r, seg));

        public Mesh Blob(float x, float y, float z, int rings = 12, int sides = 20) =>
            Mesh($"blob_{x:0.###}_{y:0.###}_{z:0.###}_{rings}",
                () => Art.MeshKit.Blob(new Vector3(x, y, z), rings, sides));

        public Mesh Cyl(float r, float h, float bevel = 0.02f, int sides = 24) =>
            Mesh($"cyl_{r:0.###}_{h:0.###}_{bevel:0.###}_{sides}",
                () => Art.MeshKit.RoundedCylinder(r, h, bevel, sides));

        public Mesh Ring(float major, float minor) =>
            Mesh($"torus_{major:0.###}_{minor:0.###}", () => Art.MeshKit.Torus(major, minor));

        public GameObject Put(Transform parent, string name, Mesh mesh, string mat,
            Vector3 pos, Vector3 euler = default, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            return go;
        }

        public static Transform Group(Transform parent, string name, Vector3 pos = default, float yaw = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go.transform;
        }

        public static BoxCollider Solid(Transform t, Vector3 center, Vector3 size)
        {
            var b = t.gameObject.AddComponent<BoxCollider>();
            b.center = center;
            b.size = size;
            return b;
        }

        public float Range(float a, float b) => a + (float)Rng.NextDouble() * (b - a);

        public T Pick<T>(IList<T> items) => items[Rng.Next(items.Count)];

        public static void MarkStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }

        /// <summary>Saves a PNG under Generated/Faces and imports it as a crisp, clamped texture.</summary>
        public static Texture2D SaveFace(string name, byte[] png)
        {
            string path = $"{Root}/Faces/{name}.png";
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = 512;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

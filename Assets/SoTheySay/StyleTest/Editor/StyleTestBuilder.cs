using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SoTheySay.StyleTest.EditorTools
{
    /// <summary>
    /// Builds the "Coloured in" style test: one corner of the village (Nana's bakery, a hedge,
    /// Crump's manor) drawn in ink on a notebook page, with Pip, Juno and Crump as drawn cards,
    /// and a one-minute loop from midday to dawn. Kept apart from the game: its own folder,
    /// scene, scripts and shaders; nothing outside Assets/SoTheySay/StyleTest is touched.
    /// Menu: So They Say → Style test. Batch: -executeMethod SoTheySay.StyleTest.EditorTools.StyleTestBuilder.BuildAndCapture
    /// </summary>
    public static class StyleTestBuilder
    {
        public const string Root = "Assets/SoTheySay/StyleTest";
        const string Art = Root + "/Art";
        const string Gen = Root + "/Generated";
        public const string ScenePath = Root + "/StyleTest.unity";

        static readonly Color Paper = new Color32(0xF7, 0xF1, 0xE3, 0xFF);
        static readonly Color Ink = new Color32(0x2A, 0x2B, 0x45, 0xFF);
        static readonly Color Biro = new Color32(0x2F, 0x4B, 0xA0, 0xFF);
        static readonly Color RedPen = new Color32(0xD6, 0x28, 0x3B, 0xFF);
        static readonly Color PipYellow = new Color32(0xFF, 0xC9, 0x3C, 0xFF);
        static readonly Color Rose = new Color32(0xE8, 0x45, 0x7C, 0xFF);
        static readonly Color Lagoon = new Color32(0x1F, 0xB5, 0xA8, 0xFF);

        static Material _paper, _cover, _ground, _card, _lineInk, _lineBiro, _lineRed, _edges, _skin, _hair, _inkSolid;
        static Mesh _cube, _sphere, _cylinder, _roof, _pyramid, _frustum;
        static readonly Color Skin = new Color32(0xFB, 0xEB, 0xD8, 0xFF);
        static readonly Color Hair = new Color32(0x5A, 0x3A, 0x2A, 0xFF);
        static readonly Dictionary<Mesh, Mesh> EdgeMeshes = new();

        [MenuItem("So They Say/Style test/Build and open")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("So They Say/Style test/Render stills")]
        public static void CaptureMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            StyleTestShots.Capture();
        }

        public static void BuildAndCapture()
        {
            try
            {
                Build();
                StyleTestShots.Capture();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StyleTest] " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            SetUpArt();
            if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
            AssetDatabase.CreateFolder(Root, "Generated");
            MakeMaterials();
            MakeMeshes();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.intensity = 1f;
            sunGo.transform.rotation = Quaternion.Euler(50, 30, 0);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Paper;
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();

            var world = new GameObject("World").transform;
            BuildGround(world);
            BuildBakery(world, new Vector3(-5.8f, 0, 2.4f));
            BuildHedge(world);
            var manor = BuildManor(world, new Vector3(5.1f, 0, 3.0f));
            BuildTicks(world);

            var cast = new GameObject("Cast").transform;
            var cardCast = new GameObject("Cast (drawn cards)").transform;
            // The approved cast (Tools/CastArt/make_cards.py): sizes are the drawing canvases in
            // drawing units times 0.0064 m, with the feet 6 units above the bottom edge.
            var pip = CastCard("Pip", cardCast, "pip", new Vector3(-2.4f, 0, 2.2f), 222, 124, PipYellow);
            pip.fill = 1;
            var juno = CastCard("Juno", cardCast, "juno", new Vector3(0.5f, 0, 1.2f), 268, 200, Rose);
            var crump = CastCard("Crump", cardCast, "crump", new Vector3(2.7f, 0, 1.5f), 330, 164, Rose);

            var figureCast = new GameObject("Cast (3D figures)").transform;
            var (pipFig, pipBelief) = PipFigure(figureCast, pip.transform.position);
            var (junoFig, junoBelief) = JunoFigure(figureCast, juno.transform.position);
            var (crumpFig, crumpBelief) = CrumpFigure(figureCast, crump.transform.position);
            var doodle = Card("Whisper doodle", cast, Vector3.zero, 0.7f, 220f / 190f, Frames("doodle"), null, Rose, true, false);
            var ghostSketch = Card("Ghost (pencil sketch)", cast, new Vector3(4.9f, 1.0f, 1.0f), 2.0f, 400f / 300f, new[] { Tex("ghost_sketch") }, null, Rose, true, false);
            var ghostInk = Card("Ghost (it came true)", cast, new Vector3(4.9f, 1.0f, 1.0f), 2.0f, 400f / 300f, Frames("ghost_ink"), null, Rose, true, false);

            var sky = new GameObject("Sky").transform;
            var skyPage = Card("Sky page (follows the view)", sky, Vector3.zero, 20f, 4f, new[] { Tex("backdrop") }, null, Rose, false, false);
            skyPage.quad.sortingOrder = -100; // always behind the sun and moon drawings
            var sunCard = Card("Sun drawing", sky, new Vector3(12, 12, 26), 3.6f, 1f, new[] { Tex("sun") }, null, Rose, false, false);
            var moonCard = Card("Moon drawing", sky, new Vector3(-9, 9.5f, 26), 3.6f, 1f, new[] { Tex("moon") }, null, Rose, false, false);

            var capDay = Caption("Caption: day", cam, Tex("cap_day"));
            var capNight = Caption("Caption: night", cam, Tex("cap_night"));
            var capDawn = Caption("Caption: dawn", cam, Tex("cap_dawn"));

            var arc = Pen("Whisper arc", cast, _lineBiro, 0.045f, 0.32f);
            var gaze = Pen("Crump's gaze (red pen)", cast, _lineRed, 0.045f, 0.3f);

            var director = new GameObject("Style Test Director").AddComponent<StyleTestDirector>();
            director.cam = cam;
            director.sun = sun;
            director.pip = pip; director.juno = juno; director.crump = crump; director.doodle = doodle;
            director.ghostSketch = ghostSketch; director.ghostInk = ghostInk;
            director.sunCard = sunCard; director.moonCard = moonCard; director.skyPage = skyPage;
            director.capDay = capDay; director.capNight = capNight; director.capDawn = capDawn;
            director.manor = manor;
            director.whisperArc = arc; director.gaze = gaze;
            director.cardCast = cardCast.gameObject; director.figureCast = figureCast.gameObject;
            director.pipFigure = pipFig; director.junoFigure = junoFig; director.crumpFigure = crumpFig;
            director.pipFigureBelief = pipBelief; director.junoFigureBelief = junoBelief; director.crumpFigureBelief = crumpBelief;
            var figureBeliefs = new[] { pipBelief, junoBelief, crumpBelief };
            director.allCards = UnityEngine.Object.FindObjectsByType<NotebookCard>(FindObjectsSortMode.None);
            director.allBeliefs = UnityEngine.Object.FindObjectsByType<Belief>(FindObjectsSortMode.None).Where(b => !figureBeliefs.Contains(b)).ToArray();
            figureCast.gameObject.SetActive(false);
            director.Evaluate(director.previewTime);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[StyleTest] Built " + ScenePath);
        }

        // ------------------------------------------------------------------ assets

        static void SetUpArt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool mask = path.EndsWith("_mask.png");
                bool changed = ti.textureType != TextureImporterType.Default || ti.sRGBTexture == mask
                               || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.wrapMode != TextureWrapMode.Clamp;
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = !mask;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = !mask;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 4;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                if (changed) ti.SaveAndReimport();
            }
        }

        static Texture2D Tex(string name)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/{name}.png");
            if (t == null) throw new Exception("Missing art: " + name);
            return t;
        }

        static Texture2D[] Frames(string name) => Enumerable.Range(0, 3).Select(i => Tex($"{name}_{i}")).ToArray();

        static Material Mat(string name, Shader shader, Action<Material> setup)
        {
            var m = new Material(shader) { name = name };
            setup?.Invoke(m);
            AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
            return m;
        }

        static void MakeMaterials()
        {
            var surface = Shader.Find("SoTheySay/Notebook/Surface");
            var card = Shader.Find("SoTheySay/Notebook/Card");
            var line = Shader.Find("SoTheySay/Notebook/Line");
            if (surface == null || card == null || line == null) throw new Exception("Notebook shaders did not compile");
            var edges = Shader.Find("SoTheySay/Notebook/Edges");
            if (edges == null) throw new Exception("Edge shader did not compile");
            _paper = Mat("Paper", surface, m => m.SetColor("_Paper", Paper));
            _cover = Mat("Paper (cover)", surface, m => { m.SetColor("_Paper", Paper); m.SetFloat("_Cover", 1); });
            _ground = Mat("Ground page", surface, m => { m.SetColor("_Paper", Paper); m.SetFloat("_Ruled", 1); m.SetFloat("_LineWidth", 0); m.SetFloat("_MarginX", -10.5f); });
            _edges = Mat("Ink edges", edges, m => m.SetColor("_Ink", Ink));
            _skin = Mat("Skin", surface, m => m.SetColor("_Paper", Skin));
            _hair = Mat("Hair", surface, m => m.SetColor("_Paper", Hair));
            _inkSolid = Mat("Ink (solid)", surface, m => { m.SetColor("_Paper", Ink); m.SetFloat("_LineWidth", 0); });
            _card = Mat("Card", card, null);
            _lineInk = Mat("Line ink", line, m => m.SetColor("_Color", Ink));
            _lineBiro = Mat("Line biro", line, m => m.SetColor("_Color", Biro));
            _lineRed = Mat("Line red pen", line, m => m.SetColor("_Color", RedPen));
        }

        static void MakeMeshes()
        {
            _cube = Outlined(Primitive(PrimitiveType.Cube), "Cube");
            _sphere = Outlined(Primitive(PrimitiveType.Sphere), "Sphere");
            _cylinder = Outlined(Primitive(PrimitiveType.Cylinder), "Cylinder");
            _roof = Outlined(RoofMesh(), "Roof");
            _pyramid = Outlined(PyramidMesh(), "Pyramid");
            _frustum = Outlined(FrustumMesh(), "Frustum");
            EdgeMeshes.Clear();
            foreach (var m in new[] { _cube, _sphere, _cylinder, _roof, _pyramid, _frustum })
            {
                var e = EdgeMesh(m);
                if (e != null) EdgeMeshes[m] = e;
            }
        }

        /// <summary>
        /// The hard edges of a mesh (where faces meet at more than 25°, or open borders), as
        /// strips the Edges shader widens into pen strokes. Null if the mesh has none (a sphere).
        /// </summary>
        static Mesh EdgeMesh(Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            Vector3Int Key(Vector3 p) => new(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
            var faces = new Dictionary<(Vector3Int, Vector3Int), List<Vector3>>();
            var pos = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) continue;
                n.Normalize();
                foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
                {
                    var kp = Key(p); var kq = Key(q);
                    pos[kp] = p; pos[kq] = q;
                    var k = kp.x < kq.x || (kp.x == kq.x && (kp.y < kq.y || (kp.y == kq.y && kp.z < kq.z))) ? (kp, kq) : (kq, kp);
                    if (!faces.TryGetValue(k, out var list)) faces[k] = list = new List<Vector3>();
                    list.Add(n);
                }
            }
            var p0 = new List<Vector3>(); var p1 = new List<Vector3>(); var se = new List<Vector2>(); var tris = new List<int>();
            foreach (var kv in faces)
            {
                var ns = kv.Value;
                bool feature = ns.Count == 1;
                for (int i = 0; i < ns.Count && !feature; i++)
                    for (int j = i + 1; j < ns.Count && !feature; j++)
                        if (Vector3.Angle(ns[i], ns[j]) > 25f) feature = true;
                if (!feature) continue;
                Vector3 a = pos[kv.Key.Item1], b = pos[kv.Key.Item2];
                int baseIndex = p0.Count;
                foreach (var s2 in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(-1, 1), new Vector2(1, 1) })
                {
                    p0.Add(a); p1.Add(b); se.Add(s2);
                }
                tris.AddRange(new[] { baseIndex, baseIndex + 1, baseIndex + 2, baseIndex + 2, baseIndex + 1, baseIndex + 3 });
            }
            if (p0.Count == 0) return null;
            var e = new Mesh { name = m.name + " edges" };
            e.SetVertices(p0);
            e.SetUVs(0, p1);
            e.SetUVs(1, se);
            e.SetTriangles(tris, 0);
            var bounds = m.bounds;
            bounds.Expand(0.2f);
            e.bounds = bounds;
            AssetDatabase.CreateAsset(e, $"{Gen}/{e.name}.asset");
            return e;
        }

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = UnityEngine.Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(go);
            return mesh;
        }

        /// <summary>Stores averaged normals in UV3 so the ink outline stays closed at hard corners.</summary>
        static Mesh Outlined(Mesh m, string name)
        {
            var v = m.vertices;
            var n = m.normals;
            var sums = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
            for (int i = 0; i < v.Length; i++)
            {
                var k = Key(v[i]);
                sums[k] = (sums.TryGetValue(k, out var s) ? s : Vector3.zero) + n[i];
            }
            var smooth = v.Select(p => sums[Key(p)].normalized).ToList();
            m.SetUVs(3, smooth);
            m.name = name;
            AssetDatabase.CreateAsset(m, $"{Gen}/{name}.asset");
            return m;
        }

        static Mesh Faceted(List<Vector3[]> faces)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var norms = new List<Vector3>();
            foreach (var f in faces)
            {
                Vector3 nrm = Vector3.Cross(f[1] - f[0], f[2] - f[0]).normalized;
                int b = verts.Count;
                verts.AddRange(f);
                for (int i = 0; i < f.Length; i++) norms.Add(nrm);
                for (int i = 1; i < f.Length - 1; i++) { tris.Add(b); tris.Add(b + i); tris.Add(b + i + 1); }
            }
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A gable roof: triangle front and back (facing -Z/+Z), ridge along Z, base at y=0.</summary>
        static Mesh RoofMesh()
        {
            Vector3 a = new(-0.5f, 0, -0.5f), b = new(0.5f, 0, -0.5f), c = new(0, 1, -0.5f);
            Vector3 a2 = new(-0.5f, 0, 0.5f), b2 = new(0.5f, 0, 0.5f), c2 = new(0, 1, 0.5f);
            return Faceted(new List<Vector3[]>
            {
                new[] { a, c, b },
                new[] { b2, c2, a2 },
                new[] { a2, c2, c, a },
                new[] { b, c, c2, b2 },
                new[] { a, b, b2, a2 },
            });
        }

        /// <summary>A smooth cone with its tip cut off: base radius 0.5 at y=0, top radius 0.25 at y=1.</summary>
        static Mesh FrustumMesh(int seg = 18)
        {
            const float rb = 0.5f, rt = 0.25f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg, c = Mathf.Cos(a), s = Mathf.Sin(a);
                var nn = new Vector3(c, rb - rt, s).normalized;
                v.Add(new Vector3(c * rb, 0, s * rb)); n.Add(nn);
                v.Add(new Vector3(c * rt, 1, s * rt)); n.Add(nn);
            }
            for (int i = 0; i < seg; i++)
            {
                int b = i * 2;
                tr.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 });
            }
            foreach (var (y, r, up) in new[] { (1f, rt, true), (0f, rb, false) })
            {
                int centre = v.Count;
                v.Add(new Vector3(0, y, 0)); n.Add(up ? Vector3.up : Vector3.down);
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); n.Add(up ? Vector3.up : Vector3.down);
                }
                for (int i = 0; i < seg; i++)
                {
                    if (up) tr.AddRange(new[] { centre, centre + 2 + i, centre + 1 + i });
                    else tr.AddRange(new[] { centre, centre + 1 + i, centre + 2 + i });
                }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tr, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh PyramidMesh()
        {
            Vector3 top = new(0, 1, 0);
            Vector3 p0 = new(-0.5f, 0, -0.5f), p1 = new(0.5f, 0, -0.5f), p2 = new(0.5f, 0, 0.5f), p3 = new(-0.5f, 0, 0.5f);
            return Faceted(new List<Vector3[]>
            {
                new[] { p0, top, p1 }, new[] { p1, top, p2 }, new[] { p2, top, p3 }, new[] { p3, top, p0 },
                new[] { p0, p1, p2, p3 },
            });
        }

        // ------------------------------------------------------------------ scene pieces

        static GameObject Solid(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 size, float yaw = 0, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (EdgeMeshes.TryGetValue(mesh, out var edgeMesh))
            {
                var e = new GameObject("Ink edges");
                e.transform.SetParent(go.transform, false);
                e.AddComponent<MeshFilter>().sharedMesh = edgeMesh;
                var er = e.AddComponent<MeshRenderer>();
                er.sharedMaterial = _edges;
                er.shadowCastingMode = ShadowCastingMode.Off;
                er.receiveShadows = false;
            }
            return go;
        }

        /// <summary>A box whose base sits at <paramref name="basePos"/>.</summary>
        static GameObject Box(string name, Transform parent, Vector3 basePos, Vector3 size, Material mat = null) =>
            Solid(name, parent, _cube, mat ?? _paper, basePos + Vector3.up * size.y * 0.5f, size);

        static void BuildGround(Transform world)
        {
            var g = Solid("Ground (notebook page)", world, _cube, _ground, new Vector3(0, -0.05f, 20), new Vector3(160, 0.1f, 120), 0, false);
            g.GetComponent<MeshRenderer>().receiveShadows = true;

            // The path: two ink lines drawn on the page, running up between the hedge and Juno.
            foreach (var side in new[] { -1f, 1f })
            {
                var path = Pen(side < 0 ? "Path (left edge)" : "Path (right edge)", world, _lineInk, 0.045f, 0);
                path.Line.alignment = LineAlignment.TransformZ;
                path.transform.rotation = Quaternion.Euler(90, 0, 0);
                path.Line.useWorldSpace = true;
                var pp = new List<Vector3>();
                for (int i = 0; i <= 16; i++)
                {
                    float k = i / 16f;
                    float z = Mathf.Lerp(-9f, 0.2f, k);
                    float half = Mathf.Lerp(1.9f, 0.55f, k);
                    float cx = Mathf.Lerp(0.2f, -0.9f, k * k);
                    pp.Add(new Vector3(cx + side * half, 0.012f, z));
                }
                path.SetPoints(pp);
            }
        }

        static void BuildBakery(Transform world, Vector3 at)
        {
            var root = new GameObject("Nana's bakery").transform;
            root.SetParent(world, false);
            root.localPosition = at;
            const float w = 3.6f, h = 2.6f, d = 3.0f;
            float front = -d * 0.5f;
            Box("Walls", root, Vector3.zero, new Vector3(w, h, d));
            Solid("Roof", root, _roof, _paper, new Vector3(0, h, 0), new Vector3(w + 0.5f, 1.7f, d + 0.4f));
            Box("Chimney", root, new Vector3(1.0f, h + 0.6f, 0.4f), new Vector3(0.42f, 1.2f, 0.42f));

            var door = Box("Door (a second lie: turquoise)", root, new Vector3(0, 0, front - 0.04f), new Vector3(0.85f, 1.6f, 0.12f));
            var db = door.AddComponent<Belief>(); db.crayon = Lagoon; db.level = 1; db.Apply();
            var sign = Solid("Bun sign (turquoise)", root, _cylinder, _paper, new Vector3(0, h + 0.55f, front - 0.22f), new Vector3(0.6f, 0.04f, 0.6f));
            sign.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var sb = sign.AddComponent<Belief>(); sb.crayon = Lagoon; sb.level = 1; sb.Apply();

            foreach (float x in new[] { -1.3f, 1.3f })
            {
                Window(root, new Vector3(x * 0.88f, 1.25f, front), 0.85f, 0.75f, true);
            }
        }

        static void Window(Transform root, Vector3 baseCentre, float w, float h, bool cross)
        {
            var win = Box("Window", root, baseCentre + new Vector3(0, 0, -0.03f), new Vector3(w, h, 0.07f));
            if (!cross) return;
            Box("Window bar", root, baseCentre + new Vector3(0, 0, -0.08f), new Vector3(0.04f, h, 0.03f));
            Box("Window bar", root, baseCentre + new Vector3(0, h * 0.5f - 0.02f, -0.08f), new Vector3(w, 0.04f, 0.03f));
        }

        static void BuildHedge(Transform world)
        {
            var root = new GameObject("Hedge (cover: always shaded)").transform;
            root.SetParent(world, false);
            var blobs = new (Vector3 p, Vector3 s)[]
            {
                (new(-3.45f, 0.40f, 0.65f), new(1.25f, 0.85f, 1.1f)),
                (new(-2.75f, 0.50f, 0.55f), new(1.4f, 0.95f, 1.2f)),
                (new(-1.95f, 0.46f, 0.65f), new(1.3f, 0.9f, 1.1f)),
                (new(-1.25f, 0.36f, 0.6f), new(1.05f, 0.75f, 1.0f)),
                (new(-2.45f, 0.30f, 0.15f), new(1.2f, 0.62f, 0.8f)),
            };
            foreach (var (p, s) in blobs) Solid("Leaves", root, _sphere, _cover, p, s);
        }

        static Belief BuildManor(Transform world, Vector3 at)
        {
            var root = new GameObject("Crump's manor (the lie: haunted)").transform;
            root.SetParent(world, false);
            root.localPosition = at;
            const float w = 3.2f, h = 3.8f, d = 3.0f;
            float front = -d * 0.5f;
            Box("Walls", root, Vector3.zero, new Vector3(w, h, d));
            Solid("Roof", root, _roof, _paper, new Vector3(0, h, 0), new Vector3(w + 0.5f, 1.9f, d + 0.4f));
            var tower = new Vector3(w * 0.5f + 0.5f, 0, 0.3f);
            Box("Tower", root, tower, new Vector3(1.2f, 5.2f, 1.2f));
            Solid("Tower roof", root, _pyramid, _paper, tower + Vector3.up * 5.2f, new Vector3(1.65f, 1.6f, 1.65f));
            Box("Door", root, new Vector3(-0.25f, 0, front - 0.04f), new Vector3(0.9f, 1.8f, 0.12f));
            Window(root, new Vector3(-0.95f, 2.3f, front), 0.62f, 0.85f, false);
            Window(root, new Vector3(0.8f, 2.3f, front), 0.62f, 0.85f, false);
            Window(root, tower + new Vector3(0, 4.15f, -0.6f), 0.44f, 0.66f, false);
            var b = root.gameObject.AddComponent<Belief>();
            b.crayon = Rose;
            return b;
        }

        static void BuildTicks(Transform world)
        {
            var root = new GameObject("Grass ticks").transform;
            root.SetParent(world, false);
            var rng = new System.Random(4);
            int made = 0;
            while (made < 30)
            {
                var p = new Vector3((float)(rng.NextDouble() * 22 - 11), 0, (float)(rng.NextDouble() * 9 - 8));
                if (Mathf.Abs(p.x - Mathf.Lerp(0.2f, -0.9f, Mathf.Pow(Mathf.InverseLerp(-9, 0.2f, p.z), 2))) < 2.3f) continue;
                Card("Tick", root, p, 0.3f, 80f / 64f, new[] { Tex("ticks") }, null, Rose, true, false);
                made++;
            }
        }

        static NotebookCard Card(string name, Transform parent, Vector3 pos, float height, float aspect, Texture2D[] frames, Texture2D mask, Color fill, bool billboard, bool shadows)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Drawing";
            q.transform.SetParent(root.transform, false);
            q.transform.localScale = new Vector3(height * aspect, height, 1);
            q.transform.localPosition = new Vector3(0, height * 0.5f, 0);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = _card;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = false;
            var c = root.AddComponent<NotebookCard>();
            c.frames = frames;
            c.mask = mask;
            c.fillColor = fill;
            c.billboard = billboard;
            c.quad = r;
            c.Apply(0, Camera.main);
            return c;
        }

        const float CastUnit = 0.0064f;

        /// <summary>A character card with front, side and back drawings and a crayon mask for each.</summary>
        static NotebookCard CastCard(string name, Transform parent, string art, Vector3 pos, float unitsTall, float unitsWide, Color fill)
        {
            float height = unitsTall * CastUnit;
            var c = Card(name, parent, pos, height, unitsWide / unitsTall, Frames(art), Tex(art + "_mask"), fill, true, true);
            c.quad.transform.localPosition -= Vector3.up * (6 * CastUnit);
            c.directional = true;
            c.sideFrames = Frames(art + "_side");
            c.backFrames = Frames(art + "_back");
            c.sideMask = Tex(art + "_side_mask");
            c.backMask = Tex(art + "_back_mask");
            return c;
        }

        // ------------------------------------------------------------------ the cast as simple 3D figures
        // Each figure faces +Z. Its "Body" is coloured in by belief; face, hair and hat are not.

        static (Transform root, Transform body, Transform rest) Figure(string name, Transform parent, Vector3 pos, float scale)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            root.localScale = Vector3.one * scale;
            var body = new GameObject("Body (coloured in)").transform;
            body.SetParent(root, false);
            var rest = new GameObject("Face, hair, hat").transform;
            rest.SetParent(root, false);
            return (root, body, rest);
        }

        static GameObject Part(Transform p, string n, Mesh m, Material mat, Vector3 pos, Vector3 size, bool shadows = true) =>
            Solid(n, p, m, mat, pos, size, 0, shadows);

        static Belief Colour(Transform body, Color crayon, float level)
        {
            var b = body.gameObject.AddComponent<Belief>();
            b.crayon = crayon;
            b.level = level;
            b.Apply();
            return b;
        }

        static (Transform, Belief) PipFigure(Transform parent, Vector3 pos)
        {
            var (root, body, rest) = Figure("Pip (3D)", parent, pos, 0.85f);
            foreach (float x in new[] { -0.09f, 0.09f })
            {
                Part(body, "Leg", _cylinder, _paper, new Vector3(x, 0.16f, 0), new Vector3(0.11f, 0.16f, 0.11f));
                Part(rest, "Hand", _sphere, _skin, new Vector3(x * 3.6f, 0.6f, 0.02f), Vector3.one * 0.14f);
            }
            Part(body, "Raincoat", _frustum, _paper, new Vector3(0, 0.28f, 0), new Vector3(0.62f, 0.62f, 0.56f));
            Part(body, "Hood", _sphere, _paper, new Vector3(0, 1.13f, -0.04f), Vector3.one * 0.6f);
            Part(body, "Hood tail", _sphere, _paper, new Vector3(0.14f, 1.38f, -0.3f), new Vector3(0.14f, 0.12f, 0.4f))
                .transform.localRotation = Quaternion.Euler(-28, 32, 0);
            Part(rest, "Face", _sphere, _skin, new Vector3(0, 1.1f, 0.12f), new Vector3(0.44f, 0.44f, 0.36f));
            foreach (float x in new[] { -0.075f, 0.075f })
                Part(rest, "Eye", _sphere, _inkSolid, new Vector3(x, 1.14f, 0.285f), Vector3.one * 0.06f, false);
            Part(rest, "Grin", _sphere, _inkSolid, new Vector3(0, 1.03f, 0.27f), new Vector3(0.1f, 0.022f, 0.03f), false);
            return (root, Colour(body, PipYellow, 1));
        }

        static (Transform, Belief) JunoFigure(Transform parent, Vector3 pos)
        {
            var (root, body, rest) = Figure("Juno (3D)", parent, pos, 1f);
            foreach (float x in new[] { -0.1f, 0.1f })
                Part(body, "Leg", _cylinder, _paper, new Vector3(x, 0.1f, 0), new Vector3(0.1f, 0.1f, 0.1f));
            Part(body, "Dress", _frustum, _paper, new Vector3(0, 0.18f, 0), new Vector3(0.86f, 1.0f, 0.7f));
            Part(body, "Head", _sphere, _paper, new Vector3(0, 1.45f, 0), Vector3.one * 0.58f);
            Part(rest, "Hair", _sphere, _hair, new Vector3(0, 1.53f, -0.05f), new Vector3(0.62f, 0.48f, 0.6f));
            Part(rest, "Bun", _sphere, _hair, new Vector3(0, 1.62f, -0.3f), Vector3.one * 0.22f);
            foreach (float x in new[] { -0.09f, 0.09f })
                Part(rest, "Eye", _sphere, _inkSolid, new Vector3(x, 1.47f, 0.27f), Vector3.one * 0.055f, false);
            Part(rest, "Nose", _sphere, _paper, new Vector3(0, 1.42f, 0.3f), Vector3.one * 0.07f, false);
            return (root, Colour(body, Rose, 0));
        }

        static (Transform, Belief) CrumpFigure(Transform parent, Vector3 pos)
        {
            var (root, body, rest) = Figure("Crump (3D)", parent, pos, 1f);
            foreach (float x in new[] { -0.16f, 0.16f })
            {
                Part(body, "Leg", _cylinder, _paper, new Vector3(x, 0.25f, 0), new Vector3(0.17f, 0.25f, 0.17f));
                Part(rest, "Shoe", _cube, _paper, new Vector3(x, 0.04f, 0.07f), new Vector3(0.2f, 0.08f, 0.32f));
            }
            Part(body, "Belly", _sphere, _paper, new Vector3(0, 1.0f, 0), new Vector3(1.05f, 1.0f, 0.86f));
            Part(body, "Head", _sphere, _paper, new Vector3(0, 1.78f, 0.02f), Vector3.one * 0.6f);
            Part(rest, "Top hat", _cylinder, _cover, new Vector3(0, 2.28f, 0), new Vector3(0.42f, 0.23f, 0.42f));
            Part(rest, "Brim", _cylinder, _paper, new Vector3(0, 2.06f, 0), new Vector3(0.7f, 0.015f, 0.7f));
            foreach (float x in new[] { -0.1f, 0.1f })
                Part(rest, "Eye", _sphere, _inkSolid, new Vector3(x, 1.83f, 0.29f), Vector3.one * 0.055f, false);
            Part(rest, "Monocle", _cylinder, _paper, new Vector3(0.1f, 1.83f, 0.3f), new Vector3(0.13f, 0.006f, 0.13f), false)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            Part(rest, "Moustache", _sphere, _hair, new Vector3(0, 1.69f, 0.3f), new Vector3(0.3f, 0.06f, 0.08f), false);
            Part(rest, "Nose", _sphere, _paper, new Vector3(0, 1.76f, 0.32f), Vector3.one * 0.09f, false);
            return (root, Colour(body, Rose, 0));
        }

        static NotebookCard Caption(string name, Camera cam, Texture2D tex)
        {
            var c = Card(name, cam.transform, Vector3.zero, 1, 1, new[] { tex }, null, Rose, false, false);
            c.quad.transform.localScale = Vector3.one;
            c.quad.transform.localPosition = new Vector3(0, 0.5f, 0);
            return c;
        }

        static PenLine Pen(string name, Transform parent, Material mat, float width, float dash)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.widthMultiplier = width;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 2;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.useWorldSpace = true;
            var p = go.AddComponent<PenLine>();
            p.dashLength = dash;
            return p;
        }
    }
}

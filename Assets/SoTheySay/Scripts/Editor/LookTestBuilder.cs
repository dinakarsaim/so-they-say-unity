using System;
using System.Linq;
using SoTheySay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Builds the look-test scene: one corner of the village square (Nana's bakery,
    /// cottages, the well, hedges, a fence, props) with the lighting and post-processing
    /// that define the look, plus Pip (playable) and Crump.
    /// Menu: So They Say → Build look test. Batch: -executeMethod SoTheySay.EditorTools.LookTestBuilder.BuildAndCapture
    /// </summary>
    public static class LookTestBuilder
    {
        public const string ScenePath = "Assets/SoTheySay/Scenes/LookTest.unity";
        public static readonly Vector3 PipStart = new(0, 0, -5.5f);
        public static readonly Vector3 CrumpStart = new(1.4f, 0, 3.7f);
        public const float CrumpYaw = 200f;

        [MenuItem("So They Say/Build look test")]
        public static void Build()
        {
            ArtKit.Root = "Assets/SoTheySay/Generated";
            ArtKit.ResetFolders();
            var kit = new ArtKit();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetUpLighting();
            var world = new GameObject("World").transform;
            BuildWorld(kit, world);
            ArtKit.MarkStatic(world.gameObject);

            var chars = new GameObject("Characters").transform;
            var cb = new CharacterBuilder(kit);
            var pip = cb.Pip(chars, PipStart, 0);
            cb.Crump(chars, CrumpStart, CrumpYaw, pip.transform);

            var cam = MakeCamera(pip.transform);
            pip.GetComponent<PipController>().cameraTransform = cam.transform;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[LookTest] Built " + ScenePath);
        }

        public static void BuildAndCapture()
        {
            try
            {
                Build();
                LookTestShots.Capture();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void CaptureOnly()
        {
            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                LookTestShots.Capture();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------------ light and air

        public static void SetUpLighting()
        {
            // Soft, cool-tinted shade: the shadows pick up the sky, the sun is warm.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ArtKit.Hex("BDD3EC");
            RenderSettings.ambientEquatorColor = ArtKit.Hex("E6DACB");
            RenderSettings.ambientGroundColor = ArtKit.Hex("A5B68A");
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ArtKit.Hex("D5E3EE");
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 130f;

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "Sky" };
            sky.SetColor("_SkyTint", ArtKit.Hex("A9CBEF"));
            sky.SetColor("_GroundColor", ArtKit.Hex("CBD8C0"));
            sky.SetFloat("_AtmosphereThickness", 0.7f);
            sky.SetFloat("_Exposure", 1.2f);
            sky.SetFloat("_SunSize", 0.03f);
            AssetDatabase.CreateAsset(sky, $"{ArtKit.Root}/Lighting/Sky.mat");
            RenderSettings.skybox = sky;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = ArtKit.Hex("FFE6C2");
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;
            sunGo.transform.rotation = Quaternion.Euler(47f, 32f, 0f);
            RenderSettings.sun = sun;

            var volumeGo = new GameObject("Post Processing");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, $"{ArtKit.Root}/Lighting/LookTestProfile.asset");

            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }

            Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var grade = Add<ColorAdjustments>();
            grade.postExposure.Override(0.2f);
            grade.contrast.Override(4f);
            grade.saturation.Override(6f);
            var wb = Add<WhiteBalance>();
            wb.temperature.Override(6f);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.6f);
            var vignette = Add<Vignette>();
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
            volume.sharedProfile = profile;
            DynamicGI.UpdateEnvironment();
        }

        public static Camera MakeCamera(Transform pip)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 400f;
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            var follow = go.AddComponent<FollowCamera>();
            follow.target = pip;
            follow.yaw = pip.eulerAngles.y;
            go.transform.position = pip.position + new Vector3(0, 1.75f, -4f);
            go.transform.LookAt(pip.position + Vector3.up * 0.85f);
            return cam;
        }

        // ------------------------------------------------------------------ the corner of the square

        /// <param name="eastCottage">False in the slice, where Crump's manor stands east of the fence.</param>
        public static void BuildWorld(ArtKit k, Transform world, bool eastCottage = true)
        {
            var v = new VillageBuilder(k);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(world, false);
            ground.transform.localScale = new Vector3(16, 1, 16);
            ground.GetComponent<MeshRenderer>().sharedMaterial = k.Mat("grass");

            // The square and the lane that leads into it.
            v.CobbledArea(world, "Square", new Vector3(0, 0, 1.6f), new Vector2(14f, 11.2f), 0.6f);
            v.CobbledArea(world, "Lane", new Vector3(0, 0, -10.5f), new Vector2(2.8f, 13f), 0.45f);
            v.CobbledArea(world, "BakeryApron", new Vector3(0, 0.005f, 7.6f), new Vector2(7.5f, 1.6f), 0.7f);

            // Nana Pell's bakery: gable to the square, striped awning, bread out front.
            var bakery = v.House(world, new HouseSpec
            {
                name = "Bakery", width = 6.6f, depth = 5.4f, wallHeight = 4.7f, roofRise = 2.6f, wall = "cream",
                roof = "roof", trim = "timberLight", door = "doorTeal", doorX = -1.6f, floorBand = true,
                windows =
                {
                    new WindowSpec(1.35f, 1.75f, 2.1f, 1.35f),
                    new WindowSpec(-1.6f, 3.6f, 0.95f, 1.05f, shutters: true, flowers: true),
                    new WindowSpec(1.35f, 3.6f, 0.95f, 1.05f, shutters: true, flowers: true),
                    new WindowSpec(0f, 5.7f, 0.9f, 0.9f, round: true),
                },
            }, new Vector3(0, 0, 10.9f), 0);
            v.Awning(bakery, 1.35f, 2.75f, -2.7f, 2.7f);
            v.HangingSign(bakery, new Vector3(-3.0f, 3.05f, -2.7f), "cream", "bread");
            v.BreadTable(world, new Vector3(1.4f, 0, 6.9f), 0);
            v.FlowerPot(world, new Vector3(-2.55f, 0, 7.6f), "flowerPink");
            v.FlowerPot(world, new Vector3(-0.6f, 0, 7.6f), "flowerYellow");
            v.Crate(world, new Vector3(-4.1f, 0, 8.0f), 12);
            v.Crate(world, new Vector3(-4.0f, 0.6f, 8.05f), -8, 0.5f);
            v.Sack(world, new Vector3(-3.4f, 0, 7.4f), 20);
            v.Sack(world, new Vector3(-3.05f, 0, 7.75f), -40);
            v.Barrel(world, new Vector3(3.9f, 0, 7.7f));

            // Cottages either side.
            v.House(world, new HouseSpec
            {
                name = "PinkCottage", width = 5.2f, depth = 4.4f, wallHeight = 3.3f, roofRise = 2.1f, wall = "pink",
                roof = "roofPlum", trim = "fence", door = "doorBlue", doorX = 0.9f, ridgeAlongDepth = false,
                windows = { new WindowSpec(-1.2f, 1.75f, 1.0f, 1.0f, shutters: true, flowers: true) },
            }, new Vector3(-10.6f, 0, 6.2f), -75f);
            if (eastCottage) v.House(world, new HouseSpec
            {
                name = "SageCottage", width = 5.0f, depth = 4.4f, wallHeight = 3.2f, roofRise = 2.3f, wall = "sage",
                roof = "roofDark", trim = "timberLight", door = "doorRed", doorX = -1.0f,
                windows = { new WindowSpec(1.2f, 1.75f, 1.0f, 1.0f, shutters: true, flowers: true), new WindowSpec(0, 3.7f, 0.7f, 0.7f, round: true) },
            }, new Vector3(11.4f, 0, 4.6f), 82f);

            // Village behind, so the square feels like part of something bigger.
            v.House(world, new HouseSpec { name = "BackHouse1", width = 5.5f, depth = 5f, wallHeight = 3.6f, roofRise = 2.2f, wall = "butter", roof = "roofSlate", ridgeAlongDepth = false, doorX = 0.8f,
                windows = { new WindowSpec(-1.3f, 1.8f, 1f, 1f, shutters: true) } }, new Vector3(-8.5f, 0, 17f), 15f);
            v.House(world, new HouseSpec { name = "BackHouse2", width = 4.6f, depth = 4.6f, wallHeight = 4.2f, roofRise = 2.4f, wall = "sky", roof = "roof", doorX = -0.9f,
                windows = { new WindowSpec(1f, 1.8f, 0.9f, 1f, flowers: true), new WindowSpec(0, 3.4f, 0.9f, 0.9f, shutters: true) } }, new Vector3(8.6f, 0, 16.5f), -12f);
            v.House(world, new HouseSpec { name = "BackHouse3", width = 4.2f, depth = 4f, wallHeight = 3.0f, roofRise = 1.9f, wall = "pink", roof = "roofDark", doorX = 0.6f, chimney = false,
                windows = { new WindowSpec(-1f, 1.7f, 0.9f, 0.9f, shutters: true) } }, new Vector3(1.5f, 0, 21.5f), 5f);

            // The well, where Crump likes to stand.
            v.Well(world, new Vector3(3.0f, 0, 2.2f), 20f);

            // Hedges frame the square and line the lane: good for sneaking along.
            v.Hedge(world, new Vector3(-7.4f, 0, -3.8f), new Vector3(-7.6f, 0, 2.6f));
            v.Hedge(world, new Vector3(-1.9f, 0, -4.6f), new Vector3(-6.8f, 0, -4.6f));
            v.Hedge(world, new Vector3(1.9f, 0, -4.6f), new Vector3(5.6f, 0, -4.6f));
            v.Hedge(world, new Vector3(-1.9f, 0, -5.2f), new Vector3(-1.9f, 0, -15f), 0.85f, 0.7f);
            v.Hedge(world, new Vector3(1.9f, 0, -5.2f), new Vector3(1.9f, 0, -15f), 0.85f, 0.7f);
            v.Hedge(world, new Vector3(-6.5f, 0, 13.6f), new Vector3(-3.6f, 0, 13.9f));
            v.Hedge(world, new Vector3(3.6f, 0, 13.9f), new Vector3(6.6f, 0, 13.4f));

            // Picket fence round the sage cottage's garden, with a gap for the gate.
            v.Fence(world, new Vector3(7.6f, 0, -3.6f), new Vector3(7.6f, 0, 0.6f));
            v.Fence(world, new Vector3(7.6f, 0, 1.9f), new Vector3(7.6f, 0, 8.6f));
            v.Fence(world, new Vector3(5.7f, 0, -4.4f), new Vector3(7.5f, 0, -3.7f));
            v.FlowerPatch(world, new Vector3(8.9f, 0, -1.8f), 1.0f, 26);
            v.FlowerPatch(world, new Vector3(8.6f, 0, 6.6f), 0.9f, 20);
            if (eastCottage) v.Bush(world, new Vector3(9.2f, 0, 1.4f), 1.1f, true);
            v.Bush(world, new Vector3(-8.6f, 0, 2.2f), 1.0f, true);
            v.Bush(world, new Vector3(-6.2f, 0, 9.6f), 1.2f, false);
            v.Bush(world, new Vector3(4.8f, 0, 9.4f), 0.9f, true);

            // Trees, a lamp, a bench and a washing line.
            v.Tree(world, new Vector3(-6.3f, 0, 7.4f), 1.15f);
            v.Tree(world, new Vector3(6.4f, 0, 11.2f), 0.95f, "foliageWarm");
            v.Tree(world, new Vector3(-12.5f, 0, -3.5f), 1.25f);
            v.Tree(world, new Vector3(12.5f, 0, -6f), 1.1f, "foliageWarm");
            v.LampPost(world, new Vector3(-3.3f, 0, -3.4f));
            v.LampPost(world, new Vector3(5.2f, 0, 6.6f));
            v.Bench(world, new Vector3(-6.4f, 0, -0.6f), -90f);
            v.WashingLine(world, new Vector3(-8.0f, 0, 10.2f), new Vector3(-4.5f, 0, 12.6f));
            v.FlowerPatch(world, new Vector3(-2.6f, 0, -6.4f), 0.5f, 10);
            v.FlowerPatch(world, new Vector3(2.7f, 0, -7.6f), 0.5f, 10);

            v.Hills(world);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoTheySay.Art;
using SoTheySay.Characters;
using SoTheySay.Game;
using SoTheySay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Builds the vertical-slice scene in blockout: the look-test square plus Crump's manor, the
    /// tea stall, the shrine and the fields; all five villagers walking their routines; clues,
    /// a noticeboard for evidence; and the director that runs the gossip, the day and dawn.
    /// Menu: So They Say → Build slice. Batch: -executeMethod SoTheySay.EditorTools.SliceBuilder.BuildAndCapture
    /// </summary>
    public static class SliceBuilder
    {
        public const string ScenePath = "Assets/SoTheySay/Scenes/Slice.unity";
        public static readonly Vector3 PipHome = new(-1.6f, 0, 7.2f);

        [MenuItem("So They Say/Build slice")]
        public static void Build()
        {
            ArtKit.Root = "Assets/SoTheySay/GeneratedSlice";
            ArtKit.ResetFolders();
            var kit = new ArtKit();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LookTestBuilder.SetUpLighting();
            var world = new GameObject("World").transform;
            LookTestBuilder.BuildWorld(kit, world, eastCottage: false);

            // Places whose lies can move them stay out of static batching.
            var landmarks = new GameObject("Landmarks").transform;
            Transform bakery = world.Find("Bakery");
            Transform well = world.Find("Well");
            bakery.SetParent(landmarks, true);
            well.SetParent(landmarks, true);
            var v = new VillageBuilder(kit);
            Transform manor = Manor(kit, v, landmarks);
            Transform tea = TeaStall(kit, landmarks, new Vector3(-4.7f, 0, 3.7f), 100f);
            Transform shrine = Shrine(kit, landmarks, new Vector3(10.2f, 0, 11.7f), 210f);
            Transform fields = Fields(kit, v, landmarks, new Vector3(-11.8f, 0, -7.6f));
            ArtKit.MarkStatic(world.gameObject);

            var game = new GameObject("Game").transform;
            var places = new Dictionary<string, Place>
            {
                ["bakery"] = MakePlace(game, "bakery", new Vector3(1.4f, 0, 6.9f), bakery,
                    new(1.4f, 0, 5.9f), new(0.2f, 0, 6.0f), new(2.6f, 0, 6.0f), new(1.4f, 0, 5.0f)),
                ["tea"] = MakePlace(game, "tea", new Vector3(-4.6f, 0, 3.6f), tea,
                    new(-3.3f, 0, 3.0f), new(-3.5f, 0, 4.6f), new(-4.4f, 0, 2.1f), new(-2.6f, 0, 3.9f)),
                ["well"] = MakePlace(game, "well", new Vector3(3f, 0, 2.2f), well,
                    new(3f, 0, 0.75f), new(4.4f, 0, 2.8f), new(1.6f, 0, 2.8f), new(3.2f, 0, 3.7f)),
                ["manor"] = MakePlace(game, "manor", new Vector3(10.6f, 0, 3.4f), manor,
                    new(9.5f, 0, 3.0f), new(9.4f, 0, 2.0f), new(9.6f, 0, 4.1f), new(8.9f, 0, 1.3f)),
                ["shrine"] = MakePlace(game, "shrine", new Vector3(10.2f, 0, 11.7f), shrine,
                    new(9.3f, 0, 10.7f), new(10.8f, 0, 10.4f), new(8.7f, 0, 11.6f), new(10.0f, 0, 9.8f)),
                ["fields"] = MakePlace(game, "fields", new Vector3(-11.8f, 0, -6.4f), fields,
                    new(-10.4f, 0, -5.0f), new(-11.2f, 0, -4.5f), new(-9.8f, 0, -5.8f), new(-10.6f, 0, -3.9f)),
            };
            var view = new GameObject("View").transform;
            view.SetParent(places["manor"].transform, false);
            view.position = new Vector3(0.5f, 5.2f, -6.5f);
            places["manor"].viewpoint = view;

            var paths = new GameObject("Paths").AddComponent<VillagePaths>();
            paths.transform.SetParent(game, false);
            paths.nodes = new[]
            {
                new Vector3(0, 0, 1.2f), new Vector3(0.8f, 0, 5.2f), new Vector3(-2.9f, 0, 2.6f), new Vector3(2.9f, 0, -0.3f),
                new Vector3(6.9f, 0, 1.25f), new Vector3(8.3f, 0, 1.25f), new Vector3(9.4f, 0, 2.5f), new Vector3(5.9f, 0, 7.9f),
                new Vector3(8.3f, 0, 9.8f), new Vector3(9.3f, 0, 10.6f), new Vector3(-6.3f, 0, 3.4f), new Vector3(-7.9f, 0, 3.4f),
                new Vector3(-9.4f, 0, 3.0f), new Vector3(-9.6f, 0, -1.0f), new Vector3(-10.3f, 0, -4.0f), new Vector3(0, 0, -3.4f),
                new Vector3(0, 0, -15f),
            };
            paths.edges = new[]
            {
                E(0, 1), E(0, 2), E(0, 3), E(0, 4), E(3, 4), E(4, 5), E(5, 6), E(1, 7), E(7, 8), E(8, 9), E(1, 2),
                E(2, 10), E(10, 11), E(11, 12), E(12, 13), E(13, 14), E(0, 15), E(3, 15), E(15, 16),
            };

            // Characters
            var chars = new GameObject("Characters").transform;
            var cb = new CharacterBuilder(kit);
            var pip = cb.Pip(chars, PipHome, 180f);
            cb.Crump(chars, places["manor"].StandPoint(0), -90f, pip.transform, walks: true);
            cb.Villager(chars, CharacterBuilder.Nana(), places["bakery"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Juno(), places["tea"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Hollis(), places["fields"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Wren(), places["shrine"].StandPoint(0), 0);

            var cam = LookTestBuilder.MakeCamera(pip.transform);
            pip.GetComponent<PipController>().cameraTransform = cam.transform;

            // Doodles, clues, evidence, effects
            var lib = DoodlePainter.BuildLibrary();
            Noticeboard(kit, game, new Vector3(-1.6f, 0, 5.7f), 0f);
            Pickup(game, "manor:haunted", new Vector3(-6.0f, 0, 10.9f), SheetBasket(kit));
            Pickup(game, "manor:sinking", new Vector3(6.7f, 0, -2.3f), Frog(kit));
            Pickup(game, "well:blessed", new Vector3(11.3f, 0, 12.7f), Feather(kit));
            Clue(game, ClueSource.ClueKind.Observe, "crump:fairy_gold", places["manor"], 4.2f, 3f, "crump");
            Clue(game, ClueSource.ClueKind.Observe, "crump:hat_cursed", places["well"], 4f, 3f, "crump");
            Clue(game, ClueSource.ClueKind.Eavesdrop, "crump:moustache_wig", places["tea"], 3.5f, 4f, "crump", "juno");

            var effects = new GameObject("Effects").AddComponent<Transformations>();
            effects.transform.SetParent(game, false);
            effects.ghostTemplate = Ghost(kit, effects.transform);
            effects.cloudTemplate = Cloud(kit, effects.transform);
            effects.haloTemplate = Halo(kit, effects.transform);
            effects.heartsTemplate = Hearts(kit, effects.transform);

            var home = new GameObject("PipHome").transform;
            home.SetParent(game, false);
            home.position = PipHome;
            home.rotation = Quaternion.Euler(0, 180f, 0);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(game, false);
            exit.position = new Vector3(0, 0, -15f);

            var director = new GameObject("Director").AddComponent<GossipDirector>();
            director.transform.SetParent(game, false);
            director.doodles = lib;
            director.pip = pip.transform;
            director.pipController = pip.GetComponent<PipController>();
            director.paths = paths;
            director.transformations = effects;
            director.pipHome = home;
            director.exit = exit;

            var interactor = pip.AddComponent<PipInteractor>();
            interactor.director = director;
            interactor.controller = pip.GetComponent<PipController>();
            interactor.face = pip.GetComponent<FaceSwitcher>();
            interactor.face.numberKeysPickExpression = false;

            var hud = director.gameObject.AddComponent<SliceHud>();
            hud.director = director;
            hud.interactor = interactor;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Slice] Built " + ScenePath);
        }

        public static void BuildAndCapture()
        {
            try
            {
                Build();
                Capture();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static Vector2Int E(int a, int b) => new(a, b);

        // ------------------------------------------------------------------ places

        static Place MakePlace(Transform parent, string id, Vector3 centre, Transform landmark, params Vector3[] stands)
        {
            var go = new GameObject("Place_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var p = go.AddComponent<Place>();
            p.id = id;
            p.landmark = landmark;
            p.standPoints = new Transform[stands.Length];
            for (int i = 0; i < stands.Length; i++)
            {
                var s = new GameObject("Stand" + i).transform;
                s.SetParent(go.transform, false);
                s.position = stands[i];
                p.standPoints[i] = s;
            }
            return p;
        }

        static void Clue(Transform parent, ClueSource.ClueKind kind, string unlocks, Place at, float radius, float seconds, params string[] needs)
        {
            var go = new GameObject("Clue_" + unlocks.Replace(':', '_'));
            go.transform.SetParent(parent, false);
            go.transform.position = at.transform.position;
            var c = go.AddComponent<ClueSource>();
            c.kind = kind;
            c.unlocks = unlocks;
            c.place = at.id;
            c.needs = needs;
            c.radius = radius;
            c.secondsNeeded = seconds;
        }

        static void Pickup(Transform parent, string unlocks, Vector3 at, GameObject item)
        {
            var go = new GameObject("Clue_" + unlocks.Replace(':', '_'));
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            item.transform.SetParent(go.transform, false);
            var c = go.AddComponent<ClueSource>();
            c.kind = ClueSource.ClueKind.Pickup;
            c.unlocks = unlocks;
            c.item = item;
        }

        // ------------------------------------------------------------------ buildings and props

        /// <summary>Crump's manor: tall, grand and a bit gloomy, with a tower, behind its garden fence.</summary>
        static Transform Manor(ArtKit k, VillageBuilder v, Transform parent)
        {
            var manor = v.House(parent, new HouseSpec
            {
                name = "Manor", width = 8.2f, depth = 6f, wallHeight = 5.8f, roofRise = 3.2f, wall = "stone", roof = "roofSlate",
                trim = "timber", door = "doorRed", doorX = 0f, doorWidth = 1.4f, doorHeight = 2.4f, floorBand = true, shutter = "roofPlum",
                windows =
                {
                    new WindowSpec(-2.6f, 1.9f, 1.0f, 1.5f, shutters: true), new WindowSpec(2.6f, 1.9f, 1.0f, 1.5f, shutters: true),
                    new WindowSpec(-2.6f, 4.3f, 1.0f, 1.3f, shutters: true), new WindowSpec(0f, 4.3f, 1.0f, 1.3f),
                    new WindowSpec(2.6f, 4.3f, 1.0f, 1.3f, shutters: true), new WindowSpec(0f, 7.0f, 1.0f, 1.0f, round: true),
                },
            }, new Vector3(13.6f, 0, 3.4f), 90f);
            // The tower on the north corner, with a pointed plum roof and a weathervane.
            var tower = ArtKit.Group(manor, "Tower", new Vector3(-4.6f, 0, -1.6f));
            k.Put(tower, "Body", k.Cyl(1.25f, 8.2f, 0.05f, 20), "stoneDark", Vector3.zero);
            k.Put(tower, "Band", k.Ring(1.27f, 0.08f), "timber", new Vector3(0, 5.8f, 0));
            k.Put(tower, "Roof", k.Mesh("towerRoof", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(1.55f, 0), new(1.55f, 0.1f), new(0.05f, 3.3f), new(0, 3.3f) }, 20)),
                "roofPlum", new Vector3(0, 8.1f, 0));
            k.Put(tower, "Vane", k.Box(0.05f, 0.9f, 0.05f, 0.01f), "metal", new Vector3(0, 11.7f, 0));
            k.Put(tower, "Arrow", k.Box(0.7f, 0.06f, 0.04f, 0.01f), "metal", new Vector3(0, 11.9f, 0));
            foreach (float y in new[] { 2.4f, 6.6f })
                k.Put(tower, "Slit", k.Box(0.32f, 0.85f, 0.06f, 0.03f), "glass", new Vector3(0, y, -1.24f));
            // Steps up to the door and stone urns either side.
            k.Put(manor, "Step", k.Box(2.4f, 0.22f, 0.8f, 0.05f), "stone", new Vector3(0, 0.11f, -3.35f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Put(manor, "Urn", k.Mesh("urn", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.18f, 0), new(0.14f, 0.15f), new(0.28f, 0.45f), new(0.3f, 0.62f), new(0, 0.62f) }, 16)),
                    "stoneDark", new Vector3(side * 1.6f, 0, -3.4f));
                k.Put(manor, "Topiary", k.Blob(0.32f, 0.36f, 0.32f), "hedge", new Vector3(side * 1.6f, 0.9f, -3.4f));
            }
            // A garden path from the gate.
            v.CobbledArea(parent, "ManorPath", new Vector3(9.1f, 0.004f, 2.3f), new Vector2(3.2f, 1.6f), 0.5f, -35f);
            return manor;
        }

        static Transform TeaStall(ArtKit k, Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "TeaStall", pos, yaw);
            k.Put(g, "Counter", k.Box(2.2f, 1.0f, 0.8f, 0.06f), "timberLight", new Vector3(0, 0.5f, 0));
            k.Put(g, "Top", k.Box(2.35f, 0.08f, 0.9f, 0.03f), "timber", new Vector3(0, 1.04f, 0));
            k.Put(g, "Cloth", k.Box(2.25f, 0.4f, 0.03f, 0.01f), "shutterTeal", new Vector3(0, 0.78f, 0.42f));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "Pole", k.Cyl(0.05f, 2.6f, 0.02f, 10), "timber", new Vector3(side * 1.05f, 0, -0.35f));
            // Striped canopy.
            for (int i = 0; i < 6; i++)
                k.Put(g, "Stripe", k.Box(0.4f, 0.05f, 1.3f, 0.02f), i % 2 == 0 ? "shutterTeal" : "cream",
                    new Vector3(-1.0f + i * 0.4f, 2.55f, 0.15f), new Vector3(-14f, 0, 0));
            k.Put(g, "Urn", k.Mesh("teaUrn", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.2f, 0), new(0.24f, 0.25f), new(0.22f, 0.5f), new(0.08f, 0.58f), new(0.1f, 0.65f), new(0, 0.66f) }, 18)),
                "metal", new Vector3(-0.6f, 1.08f, -0.1f));
            for (int i = 0; i < 4; i++)
                k.Put(g, "Cup", k.Cyl(0.06f, 0.08f, 0.015f, 12), i % 2 == 0 ? "white" : "flowerBlue", new Vector3(0.1f + i * 0.2f, 1.08f, 0.15f));
            k.Put(g, "Teapot", k.Blob(0.14f, 0.12f, 0.14f), "doorTeal", new Vector3(0.75f, 1.2f, -0.15f));
            // Stools for the gossips.
            foreach (var p in new[] { new Vector3(-0.7f, 0, 1.2f), new Vector3(0.6f, 0, 1.3f) })
            {
                k.Put(g, "Stool", k.Cyl(0.2f, 0.06f, 0.02f, 14), "timberLight", p + Vector3.up * 0.48f);
                k.Put(g, "StoolLeg", k.Cyl(0.05f, 0.48f, 0.01f, 8), "timber", p);
            }
            ArtKit.Solid(g, new Vector3(0, 0.55f, 0), new Vector3(2.35f, 1.1f, 0.9f));
            return g;
        }

        static Transform Shrine(ArtKit k, Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "Shrine", pos, yaw);
            k.Put(g, "Base", k.Box(1.5f, 0.35f, 1.5f, 0.06f), "stoneDark", new Vector3(0, 0.17f, 0));
            k.Put(g, "Plinth", k.Box(0.8f, 0.9f, 0.8f, 0.06f), "stone", new Vector3(0, 0.8f, 0));
            k.Put(g, "Bell", k.Mesh("shrineBell", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.3f, 0), new(0.28f, 0.08f), new(0.2f, 0.3f), new(0.17f, 0.5f), new(0.08f, 0.58f), new(0, 0.6f) }, 20)),
                "crumpGold", new Vector3(0, 1.25f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "Post", k.Box(0.14f, 2.6f, 0.14f, 0.03f), "timber", new Vector3(side * 0.7f, 1.3f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "Roof", k.Box(1.9f, 0.08f, 0.85f, 0.03f), "roofDark", new Vector3(0, 2.7f, side * 0.32f), new Vector3(side * 30f, 0, 0));
            k.Put(g, "Candle", k.Cyl(0.04f, 0.16f, 0.01f, 8), "white", new Vector3(0.45f, 0.35f, -0.55f));
            k.Put(g, "Flame", k.Blob(0.025f, 0.05f, 0.025f), "lampGlow", new Vector3(0.45f, 0.55f, -0.55f));
            FlowerRing(k, g);
            ArtKit.Solid(g, new Vector3(0, 0.7f, 0), new Vector3(1.5f, 1.4f, 1.5f));
            return g;
        }

        static void FlowerRing(ArtKit k, Transform g)
        {
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                k.Put(g, "Flower", k.Blob(0.07f, 0.05f, 0.07f), i % 2 == 0 ? "flowerWhite" : "flowerYellow",
                    new Vector3(Mathf.Cos(a) * 1.05f, 0.05f, Mathf.Sin(a) * 1.05f));
            }
        }

        static Transform Fields(ArtKit k, VillageBuilder v, Transform parent, Vector3 pos)
        {
            var g = ArtKit.Group(parent, "Fields", pos);
            k.Put(g, "Soil", k.Box(6.5f, 0.12f, 4.6f, 0.05f), "trunk", new Vector3(0, 0.02f, -0.6f));
            for (int row = 0; row < 5; row++)
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3(-2.8f + i * 0.7f, 0.08f, -2.4f + row * 0.85f);
                k.Put(g, "Cabbage", k.Blob(0.2f, 0.16f, 0.2f), (i + row) % 3 == 0 ? "foliageWarm" : "foliage", p);
            }
            // A scarecrow Hollis is rather proud of.
            var s = ArtKit.Group(g, "Scarecrow", new Vector3(2.6f, 0, 1.3f), 200f);
            k.Put(s, "Pole", k.Cyl(0.05f, 1.9f, 0.01f, 8), "timber", Vector3.zero);
            k.Put(s, "Arms", k.Box(1.3f, 0.06f, 0.06f, 0.02f), "timber", new Vector3(0, 1.4f, 0));
            k.Put(s, "Shirt", k.Box(0.5f, 0.55f, 0.25f, 0.08f), "clothBlue", new Vector3(0, 1.3f, 0));
            k.Put(s, "Head", k.Blob(0.17f, 0.19f, 0.17f), "sack", new Vector3(0, 1.82f, 0));
            k.Put(s, "Hat", k.Cyl(0.26f, 0.03f, 0.01f, 16), "flowerYellow", new Vector3(0, 1.96f, 0));
            k.Put(s, "HatTop", k.Blob(0.12f, 0.1f, 0.12f), "flowerYellow", new Vector3(0, 2.02f, 0));
            v.Fence(g, new Vector3(-3.3f, 0, 1.7f), new Vector3(1.0f, 0, 1.7f));
            v.Crate(g, new Vector3(3.6f, 0, -0.5f), 20);
            return g;
        }

        static void Noticeboard(ArtKit k, Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "Noticeboard", pos, yaw);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Put(g, "Post", k.Box(0.12f, 2.1f, 0.12f, 0.03f), "timber", new Vector3(side * 0.7f, 1.05f, 0));
                // Only the posts are solid, so villagers behind the board still notice a poster.
                ArtKit.Solid(g, new Vector3(side * 0.7f, 1.05f, 0), new Vector3(0.14f, 2.1f, 0.14f));
            }
            k.Put(g, "Board", k.Box(1.6f, 1.0f, 0.08f, 0.03f), "timberLight", new Vector3(0, 1.45f, 0));
            k.Put(g, "Roof", k.Box(1.8f, 0.08f, 0.4f, 0.03f), "roofDark", new Vector3(0, 2.1f, 0));
            k.Put(g, "OldNote", k.Box(0.3f, 0.36f, 0.01f, 0.005f), "cream", new Vector3(-0.5f, 1.6f, 0.05f), new Vector3(0, 0, 6));
            k.Put(g, "OldNote", k.Box(0.26f, 0.3f, 0.01f, 0.005f), "clothPink", new Vector3(0.5f, 1.3f, 0.05f), new Vector3(0, 0, -8));
            var spot = g.gameObject.AddComponent<EvidenceSpot>();
            spot.id = "noticeboard";
            // The board faces -Z (towards the square at yaw 0).
            var poster = new GameObject("PosterPoint").transform;
            poster.SetParent(g, false);
            poster.localPosition = new Vector3(0, 1.45f, -0.25f);
            spot.posterPoint = poster;
        }

        static GameObject SheetBasket(ArtKit k)
        {
            var g = new GameObject("SheetBasket");
            k.Put(g.transform, "Basket", k.Mesh("laundryBasket", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.3f, 0), new(0.36f, 0.3f), new(0.33f, 0.3f), new(0.27f, 0.04f), new(0, 0.04f) }, 18)),
                "timberLight", Vector3.zero);
            k.Put(g.transform, "Sheet", k.Blob(0.32f, 0.16f, 0.3f), "flowerWhite", new Vector3(0, 0.32f, 0));
            k.Put(g.transform, "SheetFold", k.Blob(0.18f, 0.12f, 0.2f), "flowerWhite", new Vector3(0.14f, 0.45f, 0.05f), new Vector3(0, 0, 30));
            return g;
        }

        static GameObject Frog(ArtKit k)
        {
            var g = new GameObject("Frog");
            k.Put(g.transform, "Lilypad", k.Cyl(0.35f, 0.02f, 0.01f, 16), "hedge", Vector3.zero);
            k.Put(g.transform, "Puddle", k.Cyl(0.6f, 0.01f, 0.005f, 20), "water", new Vector3(0.1f, 0, 0.1f));
            k.Put(g.transform, "Body", k.Blob(0.14f, 0.1f, 0.16f), "foliageDark", new Vector3(0, 0.1f, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Put(g.transform, "Eye", k.Blob(0.045f, 0.045f, 0.045f), "white", new Vector3(side * 0.07f, 0.2f, 0.09f));
                k.Put(g.transform, "Pupil", k.Blob(0.022f, 0.022f, 0.015f), "black", new Vector3(side * 0.07f, 0.21f, 0.13f));
            }
            return g;
        }

        static GameObject Feather(ArtKit k)
        {
            var g = new GameObject("Feather");
            k.Put(g.transform, "Vane", k.Blob(0.07f, 0.03f, 0.26f), "flowerWhite", new Vector3(0, 0.06f, 0), new Vector3(0, 30, 10));
            k.Put(g.transform, "Shaft", k.Box(0.015f, 0.015f, 0.6f, 0.005f), "crumpGold", new Vector3(0, 0.07f, 0), new Vector3(0, 30, 10));
            k.Put(g.transform, "Glow", k.Cyl(0.3f, 0.01f, 0.005f, 16), "lampGlow", Vector3.zero);
            return g;
        }

        // ------------------------------------------------------------------ dawn effects (templates)

        static GameObject Template(Transform parent, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.SetActive(false);
            return g;
        }

        static GameObject Ghost(ArtKit k, Transform parent)
        {
            var g = Template(parent, "Ghost");
            k.Put(g.transform, "Body", k.Blob(0.55f, 0.75f, 0.5f), "white", Vector3.zero);
            for (int i = 0; i < 4; i++)
                k.Put(g.transform, "Tail", k.Blob(0.16f, 0.22f, 0.16f), "white", new Vector3(-0.36f + i * 0.24f, -0.66f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g.transform, "Eye", k.Blob(0.08f, 0.12f, 0.04f), "black", new Vector3(side * 0.17f, 0.15f, 0.47f));
            k.Put(g.transform, "Mouth", k.Blob(0.1f, 0.13f, 0.04f), "black", new Vector3(0, -0.15f, 0.47f));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g.transform, "Arm", k.Blob(0.12f, 0.24f, 0.12f), "white", new Vector3(side * 0.55f, 0.05f, 0.1f), new Vector3(0, 0, side * -40f));
            return g;
        }

        static GameObject Cloud(ArtKit k, Transform parent)
        {
            var g = Template(parent, "RainCloud");
            foreach (var (p, r) in new[] { (new Vector3(-0.28f, 0, 0), 0.26f), (new Vector3(0.05f, 0.1f, 0), 0.32f), (new Vector3(0.34f, 0, 0.02f), 0.24f), (new Vector3(0, -0.05f, 0.12f), 0.25f) })
                k.Put(g.transform, "Puff", k.Blob(r, r * 0.85f, r), "roofSlate", p);
            for (int i = 0; i < 7; i++)
                k.Put(g.transform, "Drop" + i, k.Blob(0.03f, 0.06f, 0.03f), "water", new Vector3(-0.36f + i * 0.12f, -0.2f, (i % 3 - 1) * 0.1f));
            return g;
        }

        static GameObject Halo(ArtKit k, Transform parent)
        {
            var g = Template(parent, "Halo");
            k.Put(g.transform, "Ring", k.Ring(0.7f, 0.07f), "crumpGold", Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                k.Put(g.transform, "Sparkle", k.Blob(0.07f, 0.07f, 0.07f), "lampGlow", new Vector3(Mathf.Cos(a) * 0.95f, 0.15f, Mathf.Sin(a) * 0.95f));
            }
            return g;
        }

        static GameObject Hearts(ArtKit k, Transform parent)
        {
            var g = Template(parent, "Hearts");
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f;
                var h = ArtKit.Group(g.transform, "Heart", new Vector3(Mathf.Cos(a) * 0.45f, (i % 2) * 0.15f, Mathf.Sin(a) * 0.45f));
                k.Put(h, "L", k.Blob(0.07f, 0.07f, 0.05f), "flowerRed", new Vector3(-0.045f, 0.03f, 0));
                k.Put(h, "R", k.Blob(0.07f, 0.07f, 0.05f), "flowerRed", new Vector3(0.045f, 0.03f, 0));
                k.Put(h, "Tip", k.Blob(0.06f, 0.08f, 0.05f), "flowerRed", new Vector3(0, -0.04f, 0), new Vector3(0, 0, 45));
            }
            return g;
        }

        // ------------------------------------------------------------------ stills

        /// <summary>Stills of the built scene (not playing): the whole slice, each place, the cast.</summary>
        public static void Capture()
        {
            string dir = Path.Combine(LookTestShots.OutDir, "Slice");
            Directory.CreateDirectory(dir);
            var go = new GameObject("ShotCamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            void Shot(string name, Vector3 from, Vector3 at, float fov = 46f)
            {
                cam.fieldOfView = fov;
                cam.transform.position = from;
                cam.transform.LookAt(at);
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), LookTestShots.Render(cam, 1600, 900).EncodeToPNG());
            }

            LookTestShots.Render(cam, 64, 64);
            Shot("01_overview", new Vector3(-4f, 24f, -20f), new Vector3(1f, 0, 4f), 50f);
            Shot("02_manor", new Vector3(3.8f, 3.4f, -2.6f), new Vector3(12f, 3f, 3.4f));
            Shot("03_tea", new Vector3(-0.6f, 2.2f, 0.4f), new Vector3(-4.6f, 1f, 3.6f));
            Shot("04_shrine", new Vector3(6.5f, 2.4f, 7.5f), new Vector3(10.2f, 1.2f, 11.7f));
            Shot("05_fields", new Vector3(-7.5f, 3f, -1.5f), new Vector3(-11.5f, 0.6f, -6.5f));

            // The cast in a row.
            var names = new[] { "Pip", "Pell", "Juno", "Hollis", "Wren", "Crump" };
            var saved = new List<(Transform t, Vector3 p, Quaternion r)>();
            for (int i = 0; i < names.Length; i++)
            {
                var t = GameObject.Find(names[i]).transform;
                saved.Add((t, t.position, t.rotation));
                t.position = new Vector3(-3.5f + i * 1.4f, 0, -1.5f);
                t.rotation = Quaternion.Euler(0, 180f, 0);
            }
            Shot("06_cast", new Vector3(0, 1.6f, -7.4f), new Vector3(0, 1.0f, -1.5f), 40f);
            foreach (var (t, p, r) in saved) { t.position = p; t.rotation = r; }

            // The doodles, as a contact sheet.
            var lib = AssetDatabase.LoadAssetAtPath<DoodleLibrary>($"{ArtKit.Root}/Doodles/DoodleLibrary.asset");
            var all = lib.claims.Concat(lib.subjects).Concat(lib.icons).ToList();
            int cols = 10, rows = (all.Count + cols - 1) / cols, cell = 128;
            var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGBA32, false);
            var bg = Enumerable.Repeat(new Color(0.85f, 0.9f, 0.8f), cols * cell * rows * cell).ToArray();
            sheet.SetPixels(bg);
            for (int i = 0; i < all.Count; i++)
            {
                var src = all[i].texture;
                string path = AssetDatabase.GetAssetPath(src);
                var raw = new Texture2D(2, 2);
                raw.LoadImage(File.ReadAllBytes(path));
                int x0 = (i % cols) * cell, y0 = (rows - 1 - i / cols) * cell;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    Color c = raw.GetPixelBilinear((x + 0.5f) / cell, (y + 0.5f) / cell);
                    Color under = sheet.GetPixel(x0 + x, y0 + y);
                    sheet.SetPixel(x0 + x, y0 + y, Color.Lerp(under, c, c.a));
                }
                UnityEngine.Object.DestroyImmediate(raw);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, "07_doodles.png"), sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log("[Slice] Captures written to " + dir);
        }
    }
}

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
    /// Builds the vertical-slice scene in blockout, from the map in docs/MAP-SLICE.md (positions
    /// in metres, x east, z north; docs/slice_map.py draws the same plan): a hub-and-spoke village
    /// round the green, Crump's private manor grounds to the east, a ring of kid-only back lanes
    /// behind every garden with kid-sized gaps, three poster spots that are each quiet at a
    /// predictable time, hiding spots beside every meeting, timed clues, and the director that
    /// runs the gossip, the day and dawn.
    /// Menu: So They Say → Build slice. Batch: -executeMethod SoTheySay.EditorTools.SliceBuilder.BuildAndCapture
    /// </summary>
    public static class SliceBuilder
    {
        public const string ScenePath = "Assets/SoTheySay/Scenes/Slice.unity";
        /// <summary>Pip wakes in Nana's back yard, facing Crump's tower over the hedge.</summary>
        public static readonly Vector3 PipHome = new(1.8f, 0, 17.4f);
        public const float PipHomeYaw = 117f;

        // The back-lane ring: inner hedge lines (the lane runs outside them) and the outer boundary.
        const float RingW = -29.8f, RingE = 30.8f, RingS = -18.1f, RingN = 22.8f;
        const float OuterW = -32.6f, OuterE = 33.6f, OuterS = -20.9f, OuterN = 25.6f, FarS = -27.6f;
        const float LaneHedge = 1.5f, BoundaryHedge = 1.8f, GardenHedge = 1.3f, Gap = 1.1f;
        // Crump's grounds: west wall, north wall (the house sits inside, the orchard north of it).
        const float ManorW = 13f, ManorN = 9f;

        static Vector3 P(float x, float z) => new(x, 0, z);

        [MenuItem("So They Say/Build slice")]
        public static void Build()
        {
            ArtKit.Root = "Assets/SoTheySay/GeneratedSlice";
            ArtKit.ResetFolders();
            var kit = new ArtKit();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            LookTestBuilder.SetUpLighting();
            // The village is 68 m across: keep all of it clear, and only haze the hills beyond.
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 190f;
            var world = new GameObject("World").transform;
            var v = new VillageBuilder(kit);
            Ground(kit, v, world);
            BackLanes(kit, v, world);
            Districts(kit, v, world);
            Backdrop(kit, v, world);

            // Places whose lies can move them stay out of static batching.
            var landmarks = new GameObject("Landmarks").transform;
            Transform bakery = Bakery(kit, v, landmarks);
            Transform well = v.Well(landmarks, P(1.5f, -1.0f), 20f);
            Transform manor = Manor(kit, v, landmarks);
            Transform tea = TeaStall(kit, landmarks, P(-15f, 3.9f), 180f);
            Transform shrine = Shrine(kit, landmarks, P(17f, 18.5f), 200f);
            Transform fields = Fields(kit, v, landmarks, P(-21.4f, -13.1f));
            ArtKit.MarkStatic(world.gameObject);

            var game = new GameObject("Game").transform;
            var places = new Dictionary<string, Place>();
            // Who stands where, facing which way (degrees: 0 north, 90 east), from docs/MAP-SLICE.md section 5.
            places["bakery"] = MakePlace(game, "bakery", P(-1.6f, 8.7f), bakery, true,
                (P(-1.6f, 9.6f), 180f), (P(-1.6f, 7.9f), 0f));
            places["tea"] = MakePlace(game, "tea", P(-15f, 0.5f), tea, true,
                (P(-15f, -0.6f), 0f), (P(-15f, 1.6f), 180f));
            places["well"] = MakePlace(game, "well", P(1.5f, -1.0f), well, true,
                (P(1.5f, 0.6f), 180f), (P(1.5f, -2.6f), 0f), (P(-0.1f, -1.0f), 90f), (P(3.1f, -1.0f), 270f));
            places["manor"] = MakePlace(game, "manor", P(21f, 2.5f), manor, true,
                (P(19.8f, 2.5f), 270f));
            places["shrine"] = MakePlace(game, "shrine", P(17f, 18.5f), shrine, false,
                (P(15.4f, 17.4f), 0f), (P(18.6f, 17.4f), 0f), (P(17f, 20.3f), 0f));
            places["fields"] = MakePlace(game, "fields", P(-20f, -11f), fields, true,
                (P(-19.6f, -10.8f), 0f), (P(-18.2f, -10.4f), 315f));
            BlockStand(places["manor"], 0, 0, P(24f, -4.9f), 180f);   // morning: counting rent on the terrace
            BlockStand(places["shrine"], 0, 0, P(14.2f, 15.6f), 225f); // morning: Wren sweeps the steps
            BlockStand(places["tea"], 2, 0, P(-15f, 1.6f), 180f);     // afternoon: Juno minds her stall
            BlockStand(places["well"], 2, 0, P(0.1f, -1.0f), 90f);    // afternoon: Crump alone at the well
            places["bakery"].tells[0] = "bakery_bell";
            places["tea"].tells[1] = "kettle";
            places["well"].tells[1] = "bucket";
            places["shrine"].tells[2] = "shrine_bell";
            places["well"].tells[3] = "lanterns";
            var view = new GameObject("View").transform;
            view.SetParent(places["manor"].transform, false);
            view.position = new Vector3(9f, 6.5f, -7f);
            places["manor"].viewpoint = view;

            var paths = new GameObject("Paths").AddComponent<VillagePaths>();
            paths.transform.SetParent(game, false);
            paths.nodes = new[]
            {
                P(0, 0), P(-1.6f, 7.0f), P(-9.5f, 0.8f), P(-12.6f, 0.4f), P(-14f, 0f), P(9.5f, 2.2f), P(13f, 2.2f), P(17.5f, 2.2f),
                P(19.5f, -3.0f), P(8.5f, 7f), P(12f, 12f), P(14.6f, 15.6f), P(-9f, -7f), P(-14.5f, -10.5f), P(-19f, -12f),
                P(0, -8.5f), P(0, -27f), P(23.5f, -4.6f), P(15.4f, 20.4f),
            };
            paths.edges = new[]
            {
                E(0, 1), E(0, 2), E(2, 3), E(3, 4), E(0, 5), E(5, 6), E(6, 7), E(7, 8), E(8, 17), E(0, 9), E(5, 9), E(1, 9),
                E(9, 10), E(10, 11), E(11, 18), E(0, 12), E(12, 13), E(13, 14), E(0, 15), E(15, 16),
            };

            // Characters
            var chars = new GameObject("Characters").transform;
            var cb = new CharacterBuilder(kit);
            var pip = cb.Pip(chars, PipHome, PipHomeYaw);
            cb.Crump(chars, places["manor"].StandPoint(0), -90f, pip.transform, walks: true);
            cb.Villager(chars, CharacterBuilder.Nana(), places["bakery"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Juno(), places["tea"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Hollis(), places["fields"].StandPoint(0), 0);
            cb.Villager(chars, CharacterBuilder.Wren(), places["shrine"].StandPoint(0), 0);

            var cam = LookTestBuilder.MakeCamera(pip.transform);
            pip.GetComponent<PipController>().cameraTransform = cam.transform;

            // Doodles, clues, evidence, hiding spots, effects
            var lib = DoodlePainter.BuildLibrary();
            Noticeboard(kit, game, "tea_gate", P(-11.2f, -1.9f), -90f);     // P1: quiet morning and evening; Juno reads it
            Noticeboard(kit, game, "green_board", P(-1.4f, -5.3f), 180f);   // P2: quiet in the morning; the evening crowd reads it
            Noticeboard(kit, game, "shrine_sign", P(11.3f, 13.3f), -54.7f); // P3: quiet at midday; read on the walk up to the shrine
            Pickup(game, "manor:haunted", P(-3.2f, 17.6f), SheetBasket(kit));   // H1: Nana's washing
            Pickup(game, "manor:sinking", P(26.0f, -11.4f), Frog(kit));         // H2: Crump's pond
            Pickup(game, "well:blessed", P(18.6f, 21.4f), Feather(kit));        // H3: behind the shrine bell
            Clue(game, ClueSource.ClueKind.Observe, "crump:fairy_gold", "manor", P(24f, -4.9f), 0, 4.2f, 3f, "crump");  // H4
            Clue(game, ClueSource.ClueKind.Observe, "crump:hat_cursed", "well", P(1.5f, -1.0f), 2, 4.2f, 3f, "crump");  // H5
            Clue(game, ClueSource.ClueKind.Eavesdrop, "crump:moustache_wig", "tea", P(-15f, 0.5f), 1, 3.6f, 4f, "crump", "juno"); // H6
            var goal = Clue(game, ClueSource.ClueKind.Eavesdrop, "", "bakery", P(-1.6f, 8.7f), 0, 4.0f, 3f, "pell", "juno"); // M1
            goal.reveals = "goal";
            HidingSpots(kit, v, game);
            Grounds(game);

            var effects = new GameObject("Effects").AddComponent<Transformations>();
            effects.transform.SetParent(game, false);
            effects.ghostTemplate = Ghost(kit, effects.transform);
            effects.cloudTemplate = Cloud(kit, effects.transform);
            effects.haloTemplate = Halo(kit, effects.transform);
            effects.heartsTemplate = Hearts(kit, effects.transform);

            var home = new GameObject("PipHome").transform;
            home.SetParent(game, false);
            home.position = PipHome;
            home.rotation = Quaternion.Euler(0, PipHomeYaw, 0);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(game, false);
            exit.position = P(0, -27f);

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

        static Place MakePlace(Transform parent, string id, Vector3 centre, Transform landmark, bool faceStands, params (Vector3 pos, float yaw)[] stands)
        {
            var go = new GameObject("Place_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var p = go.AddComponent<Place>();
            p.id = id;
            p.landmark = landmark;
            p.faceStandPoints = faceStands;
            p.standPoints = new Transform[stands.Length];
            for (int i = 0; i < stands.Length; i++)
            {
                var s = new GameObject("Stand" + i).transform;
                s.SetParent(go.transform, false);
                s.position = stands[i].pos;
                s.rotation = Quaternion.Euler(0, stands[i].yaw, 0);
                p.standPoints[i] = s;
            }
            return p;
        }

        static void BlockStand(Place place, int block, int index, Vector3 pos, float yaw)
        {
            var s = new GameObject($"Stand_block{block}_{index}").transform;
            s.SetParent(place.transform, false);
            s.position = pos;
            s.rotation = Quaternion.Euler(0, yaw, 0);
            var list = place.blockStands.ToList();
            list.Add(new Place.BlockStand { block = block, index = index, point = s });
            place.blockStands = list.ToArray();
        }

        static ClueSource Clue(Transform parent, ClueSource.ClueKind kind, string unlocks, string place, Vector3 at, int block, float radius, float seconds, params string[] needs)
        {
            var go = new GameObject("Clue_" + (string.IsNullOrEmpty(unlocks) ? "goal" : unlocks.Replace(':', '_')));
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var c = go.AddComponent<ClueSource>();
            c.kind = kind;
            c.unlocks = unlocks;
            c.place = place;
            c.block = block;
            c.needs = needs;
            c.radius = radius;
            c.secondsNeeded = seconds;
            return c;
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

        /// <summary>Crump's grounds: being seen in here by him gets Pip shooed out of the gate.</summary>
        static void Grounds(Transform game)
        {
            var go = new GameObject("CrumpsGrounds");
            go.transform.SetParent(game, false);
            var g = go.AddComponent<PrivateGround>();
            g.owner = "crump";
            g.centre = P((ManorW + RingE) / 2f, (RingS + ManorN) / 2f);
            g.size = new Vector3(RingE - ManorW, 2f, ManorN - RingS);
            var outSide = new GameObject("ThrowOut").transform;
            outSide.SetParent(go.transform, false);
            outSide.position = P(11.2f, 2.2f);
            outSide.rotation = Quaternion.Euler(0, 270f, 0);
            g.throwOut = outSide;
            var watch = new GameObject("GateWatch").transform;
            watch.SetParent(go.transform, false);
            watch.position = P(14.4f, 2.2f);
            watch.rotation = Quaternion.Euler(0, 270f, 0);
            g.gateWatch = watch;
        }

        /// <summary>
        /// Cover beside every meeting (at least 0.9 m: a crouched Pip, 0.7 m, is hidden behind it).
        /// Named HidingSpot_* so tests can check each one hides Pip from the talkers.
        /// </summary>
        static void HidingSpots(ArtKit k, VillageBuilder v, Transform parent)
        {
            var g = ArtKit.Group(parent, "HidingSpots");
            // M1, the bakery door: a stack of flour sacks and crates.
            var m1 = ArtKit.Group(g, "HidingSpot_BakerySacks", P(1.1f, 8.7f));
            v.Crate(m1, new Vector3(0, 0, 0.3f), 10, 0.7f);
            v.Crate(m1, new Vector3(0.05f, 0.7f, 0.25f), -6, 0.5f);
            v.Sack(m1, new Vector3(0.1f, 0, -0.45f), 30);
            v.Sack(m1, new Vector3(-0.1f, 0, -0.7f), -20);
            ArtKit.Solid(m1, new Vector3(0, 0.6f, 0), new Vector3(0.8f, 1.2f, 1.6f));
            // M2, the tea garden: a fat bush under the chestnut.
            var m2 = ArtKit.Group(g, "HidingSpot_Chestnut", P(-17.1f, 0.5f));
            v.Bush(m2, Vector3.zero, 1.9f, true);
            ArtKit.Solid(m2, new Vector3(0, 0.55f, 0), new Vector3(1.4f, 1.1f, 1.6f));
            // M3 and H5, the well: a flower cart.
            var m3 = ArtKit.Group(g, "HidingSpot_FlowerCart", P(0.4f, -3.7f));
            k.Put(m3, "Bed", k.Box(1.5f, 0.5f, 0.9f, 0.05f), "timberLight", new Vector3(0, 0.6f, 0));
            for (int i = 0; i < 6; i++)
                k.Put(m3, "Pot", k.Blob(0.2f, 0.22f, 0.2f), i % 2 == 0 ? "flowerPink" : "flowerYellow", new Vector3(-0.55f + i * 0.22f, 1.0f, (i % 2) * 0.2f - 0.1f));
            for (int side = -1; side <= 1; side += 2)
                k.Put(m3, "Wheel", k.Cyl(0.3f, 0.06f, 0.02f, 16), "timber", new Vector3(side * 0.5f, 0.3f, 0.48f), new Vector3(90, 0, 0));
            ArtKit.Solid(m3, new Vector3(0, 0.55f, 0), new Vector3(1.5f, 1.1f, 0.9f));
            // H4, the terrace: a big stone urn with a clipped ball of box.
            var h4 = ArtKit.Group(g, "HidingSpot_TerraceUrn", P(21.4f, -4.6f));
            k.Put(h4, "Urn", k.Mesh("bigUrn", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.3f, 0), new(0.24f, 0.2f), new(0.48f, 0.6f), new(0.5f, 0.8f), new(0, 0.8f) }, 18)),
                "stoneDark", Vector3.zero);
            k.Put(h4, "Ball", k.Blob(0.5f, 0.45f, 0.5f), "hedge", new Vector3(0, 1.15f, 0));
            ArtKit.Solid(h4, new Vector3(0, 0.75f, 0), new Vector3(1.0f, 1.5f, 1.0f));
            // M4, the shrine: a stone lantern and a clump of ferns.
            var m4 = ArtKit.Group(g, "HidingSpot_ShrineLantern", P(19.9f, 16.2f));
            k.Put(m4, "Base", k.Box(0.6f, 0.9f, 0.6f, 0.06f), "stone", new Vector3(0, 0.45f, 0));
            k.Put(m4, "Lamp", k.Box(0.5f, 0.35f, 0.5f, 0.05f), "stoneDark", new Vector3(0, 1.05f, 0));
            v.Bush(m4, new Vector3(0.5f, 0, 0.3f), 1.1f, false);
            ArtKit.Solid(m4, new Vector3(0, 0.6f, 0), new Vector3(1.2f, 1.2f, 1.0f));
            // The fields: a haystack.
            var hay = ArtKit.Group(g, "HidingSpot_Haystack", P(-23f, -10.2f));
            k.Put(hay, "Hay", k.Blob(1.0f, 0.75f, 0.9f), "flowerYellow", new Vector3(0, 0.6f, 0));
            k.Put(hay, "Top", k.Blob(0.6f, 0.4f, 0.55f), "bread", new Vector3(0, 1.2f, 0));
            ArtKit.Solid(hay, new Vector3(0, 0.7f, 0), new Vector3(1.8f, 1.4f, 1.6f));
        }

        // ------------------------------------------------------------------ the map

        static void Ground(ArtKit k, VillageBuilder v, Transform world)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(world, false);
            ground.transform.localScale = new Vector3(24, 1, 24);
            ground.GetComponent<MeshRenderer>().sharedMaterial = k.Mat("grass");
            v.GroundPatches(world, 40, 30f);

            // The green (the hub) and the public paths off it.
            v.CobbledArea(world, "Green", new Vector3(0, 0.004f, 0), new Vector2(20f, 16f), 0.5f);
            v.CobbledArea(world, "BakeryApron", new Vector3(0, 0.008f, 9.0f), new Vector2(8f, 2.4f), 0.6f);
            v.CobbledArea(world, "Road", new Vector3(0, 0.006f, -17.5f), new Vector2(3.0f, 19f), 0.45f);
            v.CobbledArea(world, "TeaPath", new Vector3(-11f, 0.006f, 0.6f), new Vector2(2.6f, 2.4f), 0.5f);
            v.CobbledArea(world, "ManorPath", new Vector3(13.5f, 0.006f, 2.2f), new Vector2(7.2f, 2.4f), 0.5f);
            v.CobbledArea(world, "ManorDrive", new Vector3(18.9f, 0.01f, 2.4f), new Vector2(3.6f, 2.6f), 0.6f);
            v.CobbledArea(world, "ShrinePath", new Vector3(11.55f, 0.006f, 11.3f), new Vector2(2.4f, 10.6f), 0.45f, 35.3f);
            v.CobbledArea(world, "FieldsPath", new Vector3(-11.75f, 0.006f, -8.75f), new Vector2(2.4f, 6.6f), 0.4f, 57.5f);
            v.CobbledArea(world, "Terrace", new Vector3(24f, 0.012f, -3.5f), new Vector2(6.2f, 3.8f), 0.9f);

            // The stream along the south, with the bridge the road crosses.
            k.Put(world, "Stream", k.Box(70f, 0.04f, 2.6f, 0.02f, 2), "water", P(0, -23.4f) + Vector3.up * 0.01f);
            var bridge = ArtKit.Group(world, "Bridge", P(0, -23.4f));
            k.Put(bridge, "Deck", k.Box(3.4f, 0.24f, 3.6f, 0.06f), "timberLight", new Vector3(0, 0.12f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(bridge, "Rail", k.Box(0.12f, 0.6f, 3.6f, 0.03f), "timber", new Vector3(side * 1.6f, 0.55f, 0));
            // Too wide to jump: the bridge is the only way over.
            var bank = ArtKit.Group(world, "StreamBank", P(0, -23.4f));
            float half = (OuterE - OuterW) / 2f + 1f;
            ArtKit.Solid(bank, new Vector3(-(half + 1.7f) / 2f, 0.75f, 0), new Vector3(half - 1.7f, 1.5f, 2.6f));
            ArtKit.Solid(bank, new Vector3((half + 1.7f) / 2f, 0.75f, 0), new Vector3(half - 1.7f, 1.5f, 2.6f));
        }

        /// <summary>
        /// The back-lane ring: a dirt lane between the village's inner hedge and the boundary
        /// hedge, all the way round. Adults never use it. Kid-sized gaps open into each district.
        /// </summary>
        static void BackLanes(ArtKit k, VillageBuilder v, Transform world)
        {
            var g = ArtKit.Group(world, "BackLanes");
            float laneN = (RingN + OuterN) / 2f, laneS = (RingS + OuterS) / 2f, laneW = (RingW + OuterW) / 2f, laneE = (RingE + OuterE) / 2f;
            float wide = OuterE - OuterW, tall = OuterN - OuterS;
            k.Put(g, "LaneN", k.Box(wide, 0.05f, OuterN - RingN - 0.6f, 0.02f, 2), "cobbleDark", P((OuterW + OuterE) / 2f, laneN));
            k.Put(g, "LaneS", k.Box(wide, 0.05f, RingS - OuterS - 0.6f, 0.02f, 2), "cobbleDark", P((OuterW + OuterE) / 2f, laneS));
            k.Put(g, "LaneW", k.Box(RingW - OuterW - 0.6f, 0.05f, tall, 0.02f, 2), "cobbleDark", P(laneW, (OuterN + OuterS) / 2f));
            k.Put(g, "LaneE", k.Box(OuterE - RingE - 0.6f, 0.05f, tall, 0.02f, 2), "cobbleDark", P(laneE, (OuterN + OuterS) / 2f));

            // Inner hedge, with the kid-sized gaps (and the road's opening in the south).
            HedgeX(v, g, RingN, RingW, RingE, LaneHedge, -15f, 0f, 18f, 26f);
            HedgeZ(v, g, RingW, RingS, RingN, LaneHedge, 0.5f, -13f);
            HedgeZ(v, g, RingE, RingS, RingN, LaneHedge, -12f);
            HedgeX(v, g, RingS, RingW, -2.6f, LaneHedge);
            HedgeX(v, g, RingS, 2.6f, RingE, LaneHedge, 15f);
            // Boundary: tall hedges all round; in the south they reach past the stream.
            HedgeX(v, g, OuterN, OuterW, OuterE, BoundaryHedge);
            HedgeZ(v, g, OuterW, FarS, OuterN, BoundaryHedge);
            HedgeZ(v, g, OuterE, FarS, OuterN, BoundaryHedge);
            HedgeX(v, g, OuterS, OuterW, -2.6f, BoundaryHedge);
            HedgeX(v, g, OuterS, 2.6f, OuterE, BoundaryHedge);
            HedgeX(v, g, FarS, OuterW, OuterE, BoundaryHedge);
            // The road from the green to the bridge runs between hedges: cover for Pip.
            // Low (0.95 m): a crouched Pip is hidden behind them, and can vault in and out.
            HedgeZ(v, g, -2.6f, RingS, -8.6f, 0.95f);
            HedgeZ(v, g, 2.6f, RingS, -8.6f, 0.95f);

            // A few things along the lanes, so they feel like Pip's own world.
            v.FlowerPatch(g, P(-24f, laneN), 0.6f, 10);
            v.FlowerPatch(g, P(9f, laneN), 0.6f, 10);
            v.FlowerPatch(g, P(laneW, -5f), 0.6f, 10);
            v.FlowerPatch(g, P(laneE, 6f), 0.6f, 10);
            v.Crate(g, P(-30.9f, 14f), 20, 0.5f);
            v.Barrel(g, P(laneE, -16.5f));
        }

        /// <summary>A hedge along x at height z, from x0 to x1, with gaps centred on the given x values.</summary>
        static void HedgeX(VillageBuilder v, Transform parent, float z, float x0, float x1, float height, params float[] gaps)
        {
            float from = x0;
            foreach (float gx in gaps.OrderBy(x => x))
            {
                if (gx - Gap / 2f > from + 0.3f) v.Hedge(parent, P(from, z), P(gx - Gap / 2f, z), height);
                from = gx + Gap / 2f;
            }
            if (x1 > from + 0.3f) v.Hedge(parent, P(from, z), P(x1, z), height);
        }

        /// <summary>A hedge along z at x, from z0 to z1, with gaps centred on the given z values.</summary>
        static void HedgeZ(VillageBuilder v, Transform parent, float x, float z0, float z1, float height, params float[] gaps)
        {
            float from = z0;
            foreach (float gz in gaps.OrderBy(z => z))
            {
                if (gz - Gap / 2f > from + 0.3f) v.Hedge(parent, P(x, from), P(x, gz - Gap / 2f), height);
                from = gz + Gap / 2f;
            }
            if (z1 > from + 0.3f) v.Hedge(parent, P(x, from), P(x, z1), height);
        }

        static void Districts(ArtKit k, VillageBuilder v, Transform world)
        {
            // Nana's back yard: hedged both sides, side alleys down to the green, a gap to the lane.
            var yard = ArtKit.Group(world, "BakeryYard");
            v.Hedge(yard, P(-5.5f, 10.4f), P(-5.5f, RingN), LaneHedge);
            v.Hedge(yard, P(5.5f, 10.4f), P(5.5f, RingN), LaneHedge);
            v.WashingLine(yard, P(-4.5f, 18.6f), P(-1.2f, 19.6f));
            v.Barrel(yard, P(4.6f, 16.6f));
            v.FlowerPatch(yard, P(3.5f, 21.4f), 0.8f, 14);
            v.Tree(yard, P(-4.0f, 21.4f), 0.85f, "foliageWarm");

            // The tea garden: hedged round (too tall to vault), the gate east, a back gap west.
            var tea = ArtKit.Group(world, "TeaGarden");
            k.Put(tea, "Lawn", k.Box(13.4f, 0.03f, 13.4f, 0.01f, 2), "grassLight", P(-19f, 1f));
            HedgeX(v, tea, 8f, -26f, -12f, GardenHedge);
            HedgeX(v, tea, -6f, -26f, -12f, GardenHedge);
            HedgeZ(v, tea, -26f, -6f, 8f, GardenHedge, 0.5f);
            v.Hedge(tea, P(-12f, -6f), P(-12f, -1.7f), GardenHedge);
            v.Hedge(tea, P(-12f, 2.1f), P(-12f, 8f), GardenHedge);
            v.Tree(tea, P(-19.6f, 1.2f), 1.5f);
            var table = ArtKit.Group(tea, "TeaTable", P(-15f, 0.5f));
            k.Put(table, "Top", k.Cyl(0.55f, 0.06f, 0.02f, 20), "timberLight", new Vector3(0, 0.72f, 0));
            k.Put(table, "Leg", k.Cyl(0.06f, 0.72f, 0.02f, 10), "timber", Vector3.zero);
            k.Put(table, "Pot", k.Blob(0.12f, 0.1f, 0.12f), "doorTeal", new Vector3(0.1f, 0.82f, 0));
            ArtKit.Solid(table, new Vector3(0, 0.4f, 0), new Vector3(1.1f, 0.8f, 1.1f));
            v.Bench(tea, P(-21f, 5.5f), 180f);
            v.FlowerPatch(tea, P(-24f, -4f), 1.0f, 18);
            v.FlowerPatch(tea, P(-14f, 6.5f), 0.8f, 14);

            // Cottages (public, filler) and life on the green.
            Cottage(v, world, "PinkCottage", P(-14f, 12.5f), 0f, "pink", "roofPlum");
            // (Set back, out of the line from Pip's yard to Crump's tower: the goal is the first thing Pip sees.)
            Cottage(v, world, "SkyCottage", P(8.6f, 18.9f), 0f, "sky", "roof");
            Cottage(v, world, "ButterCottage", P(-7f, -13.4f), 180f, "butter", "roofSlate");
            Cottage(v, world, "SageCottage", P(7f, -13.4f), 180f, "sage", "roofDark");
            v.LampPost(world, P(-8.6f, 6.6f));
            v.LampPost(world, P(8.6f, -6.6f));
            v.FlowerPatch(world, P(-6f, -4f), 0.7f, 14);
            v.FlowerPatch(world, P(6.5f, 4.5f), 0.7f, 14);
            v.Tree(world, P(-9.8f, -9.9f), 1.0f, "foliageWarm");
            v.Tree(world, P(11.5f, -5f), 1.2f);
            v.Tree(world, P(-9.5f, 14.5f), 1.0f);

            // Crump's grounds: a tall hedge wall with a stone gateway; the orchard north of it.
            var grounds = ArtKit.Group(world, "ManorGrounds");
            k.Put(grounds, "Tint", k.Box(RingE - ManorW - 0.8f, 0.02f, ManorN - RingS - 0.8f, 0.01f, 2), "grassDark",
                new Vector3((ManorW + RingE) / 2f, 0.001f, (RingS + ManorN) / 2f));
            v.Hedge(grounds, P(ManorW, RingS), P(ManorW, 1.1f), LaneHedge);
            v.Hedge(grounds, P(ManorW, 3.3f), P(ManorW, ManorN), LaneHedge);
            HedgeX(v, grounds, ManorN, ManorW, RingE, LaneHedge, 25f);
            for (int side = -1; side <= 1; side += 2)
            {
                var pillar = ArtKit.Group(grounds, "GatePillar", P(ManorW, 2.2f + side * 1.25f));
                k.Put(pillar, "Stone", k.Box(0.6f, 1.9f, 0.6f, 0.06f), "stone", new Vector3(0, 0.95f, 0));
                k.Put(pillar, "Ball", k.Blob(0.26f, 0.26f, 0.26f), "stoneDark", new Vector3(0, 2.1f, 0));
                ArtKit.Solid(pillar, new Vector3(0, 0.95f, 0), new Vector3(0.6f, 1.9f, 0.6f));
            }
            // Topiary along the south-west: cover on the way from the topiary gap to the terrace.
            foreach (var t in new[] { P(14.8f, -12f), P(17.2f, -12f), P(14.8f, -9.4f), P(17.2f, -9.4f), P(14.8f, -6.8f), P(17.2f, -6.8f), P(15.4f, -3.4f) })
            {
                var top = ArtKit.Group(grounds, "Topiary", t);
                k.Put(top, "Stem", k.Cyl(0.08f, 0.4f, 0.02f, 8), "trunk", Vector3.zero);
                k.Put(top, "Cone", k.Mesh("topiaryCone", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.55f, 0.05f), new(0.45f, 0.7f), new(0.2f, 1.2f), new(0, 1.35f) }, 16)),
                    "hedge", new Vector3(0, 0.3f, 0));
                ArtKit.Solid(top, new Vector3(0, 0.8f, 0), new Vector3(0.9f, 1.6f, 0.9f));
            }
            // Kitchen garden and pond (the frog), watched from the terrace in the morning.
            var kg = ArtKit.Group(grounds, "KitchenGarden", P(26f, -11f));
            k.Put(kg, "Soil", k.Box(8f, 0.06f, 8f, 0.02f, 2), "trunk", new Vector3(0, 0.003f, 0));
            for (int row = 0; row < 4; row++)
            for (int i = 0; i < 7; i++)
            {
                if (row == 1 && i >= 2 && i <= 4) continue;
                k.Put(kg, "Veg", k.Blob(0.22f, 0.18f, 0.22f), (i + row) % 2 == 0 ? "foliage" : "foliageWarm", new Vector3(-3f + i, 0.1f, 2.6f - row * 1.7f - (row >= 2 ? 0.8f : 0f)));
            }
            k.Put(kg, "Pond", k.Cyl(1.5f, 0.04f, 0.02f, 28), "water", new Vector3(0, 0.03f, 1.4f));
            k.Put(kg, "PondRim", k.Ring(1.5f, 0.1f), "stone", new Vector3(0, 0.05f, 1.4f));
            v.FlowerPatch(grounds, P(16.5f, 5.6f), 1.0f, 18);
            v.FlowerPatch(grounds, P(16.5f, -1.0f), 0.8f, 14);
            // The orchard: Crump's, hedged; Pip gets in from the north lane and through to the manor.
            var orchard = ArtKit.Group(world, "Orchard");
            v.Hedge(orchard, P(21f, ManorN), P(21f, RingN), LaneHedge);
            foreach (float x in new[] { 23.4f, 26.2f, 29f })
            foreach (float z in new[] { 12.2f, 15.7f, 19.2f })
                v.Tree(orchard, P(x, z), 0.75f, "foliageWarm");

            // Shrine garden: a lighter lawn with a ring of flowers.
            var sg = ArtKit.Group(world, "ShrineGarden");
            k.Put(sg, "Lawn", k.Cyl(4.1f, 0.03f, 0.01f, 32), "grassLight", P(17f, 18.5f));
            k.Put(sg, "Steps", k.Box(2.4f, 0.12f, 1.0f, 0.04f), "stone", P(14.6f, 15.4f) + Vector3.up * 0.06f, new Vector3(0, 35f, 0));
            v.FlowerPatch(sg, P(15f, 21f), 0.8f, 12);
            v.Tree(sg, P(13.6f, 20.6f), 1.1f);
        }

        static void Cottage(VillageBuilder v, Transform parent, string name, Vector3 pos, float yaw, string wall, string roof)
        {
            v.House(parent, new HouseSpec
            {
                name = name, width = 4.8f, depth = 4.2f, wallHeight = 3.2f, roofRise = 2.1f, wall = wall, roof = roof,
                trim = "timberLight", doorX = 0.9f,
                windows = { new WindowSpec(-1.1f, 1.75f, 0.95f, 0.95f, shutters: true, flowers: true) },
            }, pos, yaw);
        }

        /// <summary>Hills and woods outside the boundary, never inside the village.</summary>
        static void Backdrop(ArtKit k, VillageBuilder v, Transform world)
        {
            var g = ArtKit.Group(world, "Backdrop");
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f + k.Range(-0.1f, 0.1f);
                float r = k.Range(86, 100);
                var s = new Vector3(Mathf.Round(k.Range(26, 38)), Mathf.Round(k.Range(9, 15)), Mathf.Round(k.Range(16, 22)));
                k.Put(g, "Hill", k.Blob(s.x, s.y, s.z, 10, 20), i % 2 == 0 ? "hill" : "hillFar",
                    new Vector3(Mathf.Cos(a) * r, -2.5f, Mathf.Sin(a) * r), new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 70; tries++)
            {
                var p = P(k.Range(-60, 60), k.Range(-50, 52));
                bool outside = p.x < OuterW - 2.5f || p.x > OuterE + 2.5f || p.z > OuterN + 2.5f || p.z < FarS - 2.5f;
                if (!outside) continue;
                v.Tree(g, p, Mathf.Round(k.Range(1.1f, 1.7f) * 5f) / 5f, k.Range(0, 1) < 0.35f ? "foliageWarm" : "foliage");
                placed++;
            }
        }

        // ------------------------------------------------------------------ buildings and props

        /// <summary>Nana Pell's bakery: front door on the green, Pip's back yard behind it.</summary>
        static Transform Bakery(ArtKit k, VillageBuilder v, Transform parent)
        {
            var bakery = v.House(parent, new HouseSpec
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
            }, P(0, 12.8f), 0);
            v.Awning(bakery, 1.35f, 2.75f, -2.7f, 2.7f);
            v.HangingSign(bakery, new Vector3(-3.0f, 3.05f, -2.7f), "cream", "bread");
            v.BreadTable(parent, P(-4.1f, 9.3f), 0);
            v.FlowerPot(parent, P(-2.7f, 9.9f), "flowerPink");
            v.FlowerPot(parent, P(-0.5f, 9.9f), "flowerYellow");
            return bakery;
        }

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
            }, new Vector3(24f, 0, 2.5f), 90f);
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

        static void Noticeboard(ArtKit k, Transform parent, string id, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "PosterSpot_" + id, pos, yaw);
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
            spot.id = id;
            spot.seenWithin = 7.5f;
            // The board faces -Z at yaw 0.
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
            Shot("01_overview", new Vector3(0f, 46f, -50f), new Vector3(0f, 0, 3f), 50f);
            Shot("02_manor", new Vector3(11.6f, 2.6f, 1.2f), new Vector3(24f, 3.2f, 3.0f));
            Shot("03_tea", new Vector3(-9.6f, 2.6f, -3.6f), new Vector3(-16f, 0.8f, 1.6f));
            Shot("04_shrine", new Vector3(9.6f, 3.0f, 10.4f), new Vector3(17f, 1.2f, 18.5f));
            Shot("05_fields", new Vector3(-13.5f, 3.2f, -5.5f), new Vector3(-21f, 0.4f, -12.5f));
            Shot("08_backlane", new Vector3(-12f, 1.3f, 24.2f), new Vector3(8f, 1.0f, 24.2f), 55f);
            Shot("09_from_home", PipHome + new Vector3(-1.4f, 2.4f, 0.8f), new Vector3(22.4f, 6f, 7.1f), 55f);
            Shot("10_terrace", new Vector3(15.6f, 2.4f, -9.5f), new Vector3(23f, 0.8f, -4.5f));
            // The whole map from straight above, to compare with docs/slice-map.svg (no haze).
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            cam.fieldOfView = 34f;
            cam.transform.SetPositionAndRotation(new Vector3(0.5f, 115f, -0.5f), Quaternion.Euler(90f, 0f, 0f));
            File.WriteAllBytes(Path.Combine(dir, "11_plan.png"), LookTestShots.Render(cam, 1600, 1300).EncodeToPNG());
            RenderSettings.fog = fog;

            // The cast in a row.
            var names = new[] { "Pip", "Pell", "Juno", "Hollis", "Wren", "Crump" };
            var saved = new List<(Transform t, Vector3 p, Quaternion r)>();
            for (int i = 0; i < names.Length; i++)
            {
                var t = GameObject.Find(names[i]).transform;
                saved.Add((t, t.position, t.rotation));
                t.position = new Vector3(-3.5f + i * 1.4f, 0, 4.5f);
                t.rotation = Quaternion.Euler(0, 180f, 0);
            }
            Shot("06_cast", new Vector3(0, 1.6f, -1.4f), new Vector3(0, 1.0f, 4.5f), 40f);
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

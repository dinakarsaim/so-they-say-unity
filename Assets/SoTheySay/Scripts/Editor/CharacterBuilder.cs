using System.Collections.Generic;
using SoTheySay.Art;
using SoTheySay.Characters;
using SoTheySay.Game;
using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Blockout versions of Pip and Crump: chunky soft shapes, a drawn face that changes
    /// with mood, and springy procedural animation. Placeholders until the Blender models.
    /// Both are built facing +Z.
    /// </summary>
    public class CharacterBuilder
    {
        readonly ArtKit k;

        public CharacterBuilder(ArtKit kit) => k = kit;

        // ------------------------------------------------------------------ faces

        public static readonly string[] PipMoods = { "cheeky", "innocent", "sneaky", "shocked", "caught" };
        public static readonly string[] CrumpMoods = { "smug", "suspicious", "shocked", "furious" };

        static FaceLook PipLook() => new()
        {
            skin = ArtKit.Hex(ArtKit.Palette["skin"]),
            freckles = true, plaster = true, gapTooth = true,
        };

        static FaceLook CrumpLook() => new()
        {
            skin = ArtKit.Hex(ArtKit.Palette["crumpSkin"]),
            eyeSize = new Vector2(0.042f, 0.05f), eyeSpacing = 0.08f, pupilSize = 0.026f,
            bigNose = true, moustache = true, monocle = true, blushStrength = 0.4f,
            mouthHeight = 0.41f, hairColor = ArtKit.Hex(ArtKit.Palette["crumpHair"]),
        };

        static Mood PipMood(string name) => name switch
        {
            "cheeky" => new Mood(name) { look = new Vector2(0.55f, 0.15f), browTiltLeft = -14f, browTiltRight = 10f, mouth = Mouth.Grin, mouthSide = 0.006f },
            "innocent" => new Mood(name) { look = new Vector2(-0.2f, 0.7f), browLift = 0.014f, browTiltLeft = -10f, browTiltRight = -10f, mouth = Mouth.Smile },
            "sneaky" => new Mood(name) { eyeOpen = 0.5f, look = new Vector2(0.75f, -0.1f), browTiltLeft = 14f, browTiltRight = 14f, mouth = Mouth.Smirk },
            "shocked" => new Mood(name) { eyeScale = 1.15f, pupilScale = 0.6f, browLift = 0.03f, mouth = Mouth.Oh },
            _ => new Mood(name) { look = new Vector2(-0.6f, 0f), browTiltLeft = -16f, browTiltRight = -16f, browLift = 0.01f, mouth = Mouth.Wobble, sweat = true },
        };

        static Mood CrumpMood(string name) => name switch
        {
            "smug" => new Mood(name) { eyeOpen = 0.55f, look = new Vector2(0.2f, 0.1f), browTiltLeft = -6f, browTiltRight = 4f, mouth = Mouth.Smirk },
            "suspicious" => new Mood(name) { eyeOpen = 0.42f, look = new Vector2(0.7f, 0f), browTiltLeft = 16f, browTiltRight = -4f, mouth = Mouth.Flat },
            "shocked" => new Mood(name) { eyeScale = 1.25f, pupilScale = 0.55f, browLift = 0.035f, mouth = Mouth.Oh, sweat = true },
            _ => new Mood(name) { eyeOpen = 0.7f, browTiltLeft = 24f, browTiltRight = 24f, mouth = Mouth.Frown },
        };

        static (Texture2D[] faces, Texture2D[] blinks) PaintFaces(string who, FaceLook look, string[] moods, System.Func<string, Mood> mood)
        {
            var faces = new Texture2D[moods.Length];
            var blinks = new Texture2D[moods.Length];
            for (int i = 0; i < moods.Length; i++)
            {
                Mood m = mood(moods[i]);
                faces[i] = ArtKit.SaveFace($"{who}_{moods[i]}", FacePainter.Paint(look, m, false));
                blinks[i] = ArtKit.SaveFace($"{who}_{moods[i]}_blink", FacePainter.Paint(look, m, true));
            }
            return (faces, blinks);
        }

        (Renderer renderer, FaceSwitcher switcher) AddHead(Transform parent, GameObject owner, string who, float radius,
            Vector3 squash, Vector3 pos, FaceLook look, string[] moods, System.Func<string, Mood> mood, int startMood)
        {
            var (faces, blinks) = PaintFaces(who, look, moods, mood);
            var mat = ArtKit.NewLit(Color.white, 0.3f, true);
            mat.SetTexture("_BaseMap", faces[startMood]);
            mat.name = who + "_face";
            UnityEditor.AssetDatabase.CreateAsset(mat, $"{ArtKit.Root}/Materials/{who}_face.mat");

            var head = new GameObject("Head");
            head.transform.SetParent(parent, false);
            head.transform.localPosition = pos;
            head.AddComponent<MeshFilter>().sharedMesh = k.Mesh($"{who}_head", () => MeshKit.Head(radius, squash));
            var r = head.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;

            var sw = owner.AddComponent<FaceSwitcher>();
            sw.faceRenderer = r;
            sw.expressionNames = moods;
            sw.faces = faces;
            sw.blinks = blinks;
            sw.current = startMood;
            return (r, sw);
        }

        // ------------------------------------------------------------------ Pip

        public GameObject Pip(Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject("Pip");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.08f;
            cc.radius = 0.26f;
            cc.center = new Vector3(0, 0.56f, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.03f;
            cc.minMoveDistance = 0f;

            Transform visual = ArtKit.Group(root.transform, "Visual");

            // Boots
            var feet = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                feet[i] = ArtKit.Group(visual, side < 0 ? "LeftFoot" : "RightFoot", new Vector3(side * 0.085f, 0, 0.02f));
                k.Put(feet[i], "Boot", k.Box(0.13f, 0.22f, 0.2f, 0.055f), "pipTeal", new Vector3(0, 0.11f, 0));
                k.Put(feet[i], "Toe", k.Blob(0.07f, 0.055f, 0.06f), "pipTeal", new Vector3(0, 0.05f, 0.09f));
            }

            // Raincoat: a flared bell, with a seam, toggles and pockets.
            k.Put(visual, "Coat", k.Mesh("pipCoat", () => MeshKit.Lathe(new List<Vector2>
            {
                new(0, 0.15f), new(0.25f, 0.15f), new(0.285f, 0.18f), new(0.28f, 0.24f), new(0.24f, 0.42f),
                new(0.205f, 0.54f), new(0.17f, 0.6f), new(0.11f, 0.64f), new(0, 0.65f),
            }, 28)), "pipYellow", Vector3.zero);
            k.Put(visual, "Hem", k.Ring(0.268f, 0.025f), "pipYellowDark", new Vector3(0, 0.175f, 0));
            k.Put(visual, "Seam", k.Box(0.014f, 0.38f, 0.01f, 0.004f), "pipYellowDark", new Vector3(0, 0.4f, 0.236f), new Vector3(-10, 0, 0));
            for (int i = 0; i < 3; i++)
                k.Put(visual, "Button", k.Blob(0.024f, 0.024f, 0.014f), "pipYellowDark", new Vector3(0.035f, 0.5f - i * 0.1f, 0.222f + i * 0.016f), new Vector3(-12, 0, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(visual, "Pocket", k.Box(0.1f, 0.08f, 0.03f, 0.012f), "pipYellowDark",
                    new Vector3(side * 0.15f, 0.28f, 0.2f), new Vector3(-10, side * 30f, 0));

            // Head, hood, rim and the tuft of hair that escapes it.
            var (_, face) = AddHead(visual, root, "pip", 0.23f, new Vector3(1f, 0.95f, 1f), new Vector3(0, 0.86f, -0.01f),
                PipLook(), PipMoods, PipMood, 0);
            face.numberKeysPickExpression = true;
            // The hood is an open shell facing forward (+Z) with the rolled rim on its opening.
            const float hoodR = 0.29f, opening = 0.175f;
            float hoodReach = Mathf.Sqrt(hoodR * hoodR - opening * opening);
            k.Put(visual, "Hood", k.Mesh("pipHood", () => MeshKit.OpenShell(hoodR, opening)), "pipYellow",
                new Vector3(0, 0.885f, 0.15f - hoodReach), new Vector3(90, 0, 0));
            k.Put(visual, "HoodRim", k.Ring(opening, 0.04f), "pipYellow", new Vector3(0, 0.885f, 0.15f), new Vector3(90, 0, 0));
            k.Put(visual, "HoodPoint", k.Blob(0.07f, 0.09f, 0.07f), "pipYellow", new Vector3(0, 1.165f, -0.13f), new Vector3(-30, 0, 0));
            foreach (var p in new[] { new Vector3(-0.075f, 0.985f, 0.175f), new Vector3(-0.025f, 0.995f, 0.185f), new Vector3(0.025f, 0.995f, 0.185f), new Vector3(0.072f, 0.982f, 0.175f) })
                k.Put(visual, "Fringe", k.Blob(0.042f, 0.026f, 0.03f), "hairBrown", p, new Vector3(-25, 0, p.x * -200f));
            k.Put(visual, "Tuft", k.Blob(0.025f, 0.06f, 0.025f), "hairBrown", new Vector3(0.05f, 1.06f, 0.15f), new Vector3(20, 0, -25));

            // Arms swing from the shoulders.
            var arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                arms[i] = ArtKit.Group(visual, side < 0 ? "LeftArm" : "RightArm", new Vector3(side * 0.17f, 0.57f, 0));
                arms[i].localRotation = Quaternion.Euler(0, 0, side * 14f);
                k.Put(arms[i], "Sleeve", k.Cyl(0.058f, 0.3f, 0.03f, 12), "pipYellow", new Vector3(0, -0.3f, 0));
                k.Put(arms[i], "Cuff", k.Ring(0.055f, 0.018f), "pipYellowDark", new Vector3(0, -0.29f, 0));
                k.Put(arms[i], "Hand", k.Blob(0.052f, 0.056f, 0.05f), "skin", new Vector3(0, -0.33f, 0));
            }

            // Satchel of "evidence" with the red notebook poking out.
            var bag = ArtKit.Group(visual, "Satchel", new Vector3(0.24f, 0.3f, 0.06f), 80f);
            k.Put(bag, "Bag", k.Box(0.2f, 0.17f, 0.075f, 0.03f), "satchel", Vector3.zero);
            k.Put(bag, "Flap", k.Box(0.205f, 0.09f, 0.08f, 0.025f), "satchelDark", new Vector3(0, 0.05f, 0.005f));
            k.Put(bag, "Notebook", k.Box(0.12f, 0.05f, 0.05f, 0.01f), "notebook", new Vector3(-0.04f, 0.1f, 0));

            var controller = root.AddComponent<PipController>();
            var bounce = root.AddComponent<CharacterBounce>();
            bounce.visual = visual;
            bounce.leftFoot = feet[0];
            bounce.rightFoot = feet[1];
            bounce.leftArm = arms[0];
            bounce.rightArm = arms[1];
            bounce.crouchDepth = 0.4f; // a deep kid crouch: 1.2 m → about 0.72 m (docs/METRICS.md)
            root.layer = 2;            // Ignore Raycast: head-room and climb checks mustn't hit Pip
            var driver = root.AddComponent<PipDriver>();
            driver.controller = controller;
            driver.bounce = bounce;
            return root;
        }

        // ------------------------------------------------------------------ Crump

        /// <param name="walks">True in the slice: Crump walks his routine as a VillagerAgent
        /// instead of standing and watching (the look test).</param>
        public GameObject Crump(Transform parent, Vector3 pos, float yaw, Transform pip, bool walks = false)
        {
            var root = new GameObject("Crump");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.95f, 0);
            col.radius = 0.42f;
            col.height = 1.9f;

            Transform visual = ArtKit.Group(root.transform, "Visual");

            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                legs[i] = ArtKit.Group(visual, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(side * 0.12f, 0, 0));
                k.Put(legs[i], "Leg", k.Cyl(0.07f, 0.62f, 0.03f, 12), "crumpGrey", Vector3.zero);
                k.Put(legs[i], "Shoe", k.Blob(0.09f, 0.065f, 0.15f), "black", new Vector3(0, 0.04f, 0.05f));
            }

            // Pear-shaped tailcoat, gold waistcoat, cravat.
            k.Put(visual, "Coat", k.Mesh("crumpCoat", () => MeshKit.Lathe(new List<Vector2>
            {
                new(0, 0.52f), new(0.27f, 0.52f), new(0.34f, 0.6f), new(0.41f, 0.82f), new(0.42f, 0.98f),
                new(0.37f, 1.18f), new(0.29f, 1.34f), new(0.19f, 1.44f), new(0, 1.47f),
            }, 28)), "crumpPurple", Vector3.zero);
            k.Put(visual, "Hem", k.Ring(0.29f, 0.03f), "crumpPurpleDark", new Vector3(0, 0.55f, 0));
            k.Put(visual, "Tails", k.Box(0.42f, 0.42f, 0.07f, 0.03f), "crumpPurpleDark", new Vector3(0, 0.5f, -0.28f), new Vector3(12, 0, 0));
            k.Put(visual, "Waistcoat", k.Blob(0.2f, 0.36f, 0.2f), "crumpGold", new Vector3(0, 1.0f, 0.255f));
            for (int i = 0; i < 3; i++)
                k.Put(visual, "Button", k.Blob(0.025f, 0.025f, 0.015f), "crumpPurpleDark", new Vector3(0, 1.1f - i * 0.11f, 0.44f - Mathf.Abs(i - 1) * 0.008f));
            k.Put(visual, "Cravat", k.Blob(0.11f, 0.08f, 0.07f), "white", new Vector3(0, 1.43f, 0.15f));

            var (_, face) = AddHead(visual, root, "crump", 0.22f, new Vector3(1f, 1.04f, 1f), new Vector3(0, 1.66f, 0.02f),
                CrumpLook(), CrumpMoods, CrumpMood, 0);
            for (int side = -1; side <= 1; side += 2)
                k.Put(visual, "SideHair", k.Blob(0.075f, 0.09f, 0.09f), "crumpHair", new Vector3(side * 0.2f, 1.64f, -0.05f));

            var hat = ArtKit.Group(visual, "TopHat", new Vector3(0, 1.82f, -0.02f));
            hat.localRotation = Quaternion.Euler(-6, 0, 4);
            k.Put(hat, "Hat", k.Mesh("topHat", () => MeshKit.Lathe(new List<Vector2>
            {
                new(0, 0), new(0.3f, 0), new(0.32f, 0.02f), new(0.3f, 0.045f), new(0.2f, 0.045f), new(0.2f, 0.045f),
                new(0.205f, 0.25f), new(0.215f, 0.42f), new(0.215f, 0.42f), new(0, 0.42f),
            }, 28)), "black", Vector3.zero);
            k.Put(hat, "Band", k.Cyl(0.207f, 0.07f, 0.01f, 28), "crumpPurpleDark", new Vector3(0, 0.05f, 0));

            var arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                arms[i] = ArtKit.Group(visual, side < 0 ? "LeftArm" : "RightArm", new Vector3(side * 0.34f, 1.27f, -0.02f));
                arms[i].localRotation = Quaternion.Euler(6, 0, side * 24f);
                k.Put(arms[i], "Sleeve", k.Cyl(0.075f, 0.44f, 0.035f, 12), "crumpPurple", new Vector3(0, -0.44f, 0));
                k.Put(arms[i], "Cuff", k.Ring(0.07f, 0.02f), "crumpPurpleDark", new Vector3(0, -0.43f, 0));
                k.Put(arms[i], "Glove", k.Blob(0.07f, 0.075f, 0.065f), "white", new Vector3(0, -0.49f, 0));
            }

            var bounce = root.AddComponent<CharacterBounce>();
            bounce.visual = visual;
            bounce.leftFoot = legs[0];
            bounce.rightFoot = legs[1];
            bounce.leftArm = arms[0];
            bounce.rightArm = arms[1];
            bounce.breathe = 0.018f;
            bounce.breatheRate = 1.4f;

            if (walks)
            {
                var agent = root.AddComponent<VillagerAgent>();
                agent.id = "crump";
                agent.face = face;
                agent.headTop = 2.3f;
                agent.eyeHeight = 1.66f;
                agent.calmFace = "smug";
                agent.delightedFace = "smug";
                agent.suspiciousFace = "suspicious";
                agent.shockedFace = "shocked";
                return root;
            }
            var idle = root.AddComponent<VillagerIdle>();
            idle.pip = pip;
            idle.face = face;
            return root;
        }

        // ------------------------------------------------------------------ the other villagers

        public static readonly string[] VillagerMoods = { "calm", "suspicious", "shocked", "delighted" };

        static Mood VillagerMood(string name) => name switch
        {
            "calm" => new Mood(name) { look = new Vector2(0.1f, 0.1f), mouth = Mouth.Smile },
            "suspicious" => new Mood(name) { eyeOpen = 0.45f, look = new Vector2(0.7f, 0f), browTiltLeft = 14f, browTiltRight = -6f, mouth = Mouth.Flat },
            "shocked" => new Mood(name) { eyeScale = 1.2f, pupilScale = 0.6f, browLift = 0.03f, mouth = Mouth.Oh },
            _ => new Mood(name) { look = new Vector2(0f, 0.3f), browLift = 0.012f, browTiltLeft = -10f, browTiltRight = -10f, mouth = Mouth.Grin },
        };

        public enum Hair { Bun, StrawHat, Hood, Scarf }

        /// <summary>A villager: who they are is in the colours, the silhouette and the hair or hat.</summary>
        public class VillagerSpec
        {
            public string id;
            public float height = 1.6f;   // to the top of the head
            public float girth = 0.3f;
            public string coat = "cream", coatDark = "timberLight", sleeves, apron;
            public string hair = "crumpHair";
            public Hair style = Hair.Bun;
            public string hatColour = "flowerYellow";
            public FaceLook look;
        }

        public GameObject Villager(Transform parent, VillagerSpec s, Vector3 pos, float yaw)
        {
            var root = new GameObject(char.ToUpper(s.id[0]) + s.id.Substring(1));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            float h = s.height, g = s.girth;
            float headR = 0.2f, headY = h - headR * 1.05f;
            float shoulder = headY - headR * 0.95f;
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, h / 2f, 0);
            col.radius = g + 0.04f;
            col.height = h;

            Transform visual = ArtKit.Group(root.transform, "Visual");
            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                legs[i] = ArtKit.Group(visual, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(side * 0.1f, 0, 0));
                k.Put(legs[i], "Leg", k.Cyl(0.06f, 0.4f, 0.03f, 12), "crumpGrey", Vector3.zero);
                k.Put(legs[i], "Shoe", k.Blob(0.075f, 0.06f, 0.13f), "timber", new Vector3(0, 0.04f, 0.04f));
            }

            // A long coat or dress: a lathe from the hem up to the neck.
            float hem = 0.22f;
            k.Put(visual, "Coat", k.Mesh($"{s.id}Coat", () => MeshKit.Lathe(new List<Vector2>
            {
                new(0, hem), new(g * 0.98f, hem), new(g, hem + 0.05f), new(g * 0.92f, (hem + shoulder) * 0.45f),
                new(g * 0.82f, shoulder - 0.2f), new(g * 0.62f, shoulder - 0.04f), new(g * 0.3f, shoulder + 0.03f), new(0, shoulder + 0.04f),
            }, 26)), s.coat, Vector3.zero);
            k.Put(visual, "Hem", k.Ring(g * 0.985f, 0.025f), s.coatDark, new Vector3(0, hem + 0.02f, 0));
            if (s.apron != null)
                k.Put(visual, "Apron", k.Box(g * 1.15f, (shoulder - hem) * 0.62f, 0.04f, 0.02f), s.apron,
                    new Vector3(0, hem + (shoulder - hem) * 0.36f, g * 0.88f), new Vector3(-5, 0, 0));

            var (_, face) = AddHead(visual, root, s.id, headR, new Vector3(1f, 1.02f, 1f), new Vector3(0, headY, 0.01f),
                s.look, VillagerMoods, VillagerMood, 0);

            switch (s.style)
            {
                case Hair.Bun:
                    k.Put(visual, "Hair", k.Blob(headR * 1.04f, headR * 0.62f, headR * 1.02f), s.hair, new Vector3(0, headY + headR * 0.42f, -0.03f));
                    k.Put(visual, "Bun", k.Blob(0.1f, 0.09f, 0.1f), s.hair, new Vector3(0, headY + headR * 1.0f, -0.08f));
                    break;
                case Hair.StrawHat:
                    k.Put(visual, "Hair", k.Blob(headR * 1.03f, headR * 0.5f, headR * 1.02f), s.hair, new Vector3(0, headY + headR * 0.45f, -0.03f));
                    k.Put(visual, "Brim", k.Cyl(0.34f, 0.03f, 0.012f, 26), s.hatColour, new Vector3(0, headY + headR * 0.62f, 0), new Vector3(-6, 0, 0));
                    k.Put(visual, "Crown", k.Blob(0.15f, 0.11f, 0.15f), s.hatColour, new Vector3(0, headY + headR * 0.8f, -0.01f));
                    k.Put(visual, "Band", k.Ring(0.14f, 0.018f), "awningRed", new Vector3(0, headY + headR * 0.74f, -0.01f));
                    break;
                case Hair.Hood:
                {
                    const float hoodR = 0.25f, opening = 0.17f;
                    float reach = Mathf.Sqrt(hoodR * hoodR - opening * opening);
                    k.Put(visual, "Hood", k.Mesh($"{s.id}Hood", () => MeshKit.OpenShell(hoodR, opening)), s.hatColour,
                        new Vector3(0, headY + 0.02f, 0.13f - reach), new Vector3(90, 0, 0));
                    k.Put(visual, "HoodRim", k.Ring(opening, 0.035f), s.hatColour, new Vector3(0, headY + 0.02f, 0.13f), new Vector3(90, 0, 0));
                    break;
                }
                case Hair.Scarf:
                    k.Put(visual, "Hair", k.Blob(headR * 1.05f, headR * 0.66f, headR * 1.04f), s.hair, new Vector3(0, headY + headR * 0.38f, -0.03f));
                    k.Put(visual, "Headscarf", k.Ring(headR * 0.95f, 0.035f), s.hatColour, new Vector3(0, headY + headR * 0.55f, -0.02f), new Vector3(-20, 0, 0));
                    k.Put(visual, "Knot", k.Blob(0.06f, 0.05f, 0.05f), s.hatColour, new Vector3(0, headY + headR * 0.55f, -headR * 1.0f));
                    break;
            }

            var arms = new Transform[2];
            float armLen = (shoulder - hem) * 0.62f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                arms[i] = ArtKit.Group(visual, side < 0 ? "LeftArm" : "RightArm", new Vector3(side * g * 0.78f, shoulder - 0.06f, 0));
                arms[i].localRotation = Quaternion.Euler(4, 0, side * 16f);
                k.Put(arms[i], "Sleeve", k.Cyl(0.06f, armLen, 0.03f, 12), s.sleeves ?? s.coat, new Vector3(0, -armLen, 0));
                k.Put(arms[i], "Hand", k.Blob(0.055f, 0.06f, 0.055f), "skin", new Vector3(0, -armLen - 0.04f, 0));
            }

            var bounce = root.AddComponent<CharacterBounce>();
            bounce.visual = visual;
            bounce.leftFoot = legs[0];
            bounce.rightFoot = legs[1];
            bounce.leftArm = arms[0];
            bounce.rightArm = arms[1];
            bounce.strideLength = 0.36f;

            var agent = root.AddComponent<VillagerAgent>();
            agent.id = s.id;
            agent.face = face;
            agent.headTop = h + 0.12f;
            agent.eyeHeight = headY + 0.03f;
            return root;
        }

        public static VillagerSpec Nana() => new()
        {
            id = "pell", height = 1.5f, girth = 0.33f, coat = "pink", coatDark = "roofPlum", apron = "white", hair = "white",
            style = Hair.Bun,
            look = new FaceLook { skin = ArtKit.Hex("F2C9AE"), eyeSize = new Vector2(0.044f, 0.05f), blushStrength = 0.7f, hairColor = ArtKit.Hex("FAF7F2") },
        };

        public static VillagerSpec Juno() => new()
        {
            id = "juno", height = 1.66f, girth = 0.27f, coat = "shutterTeal", coatDark = "doorTeal", sleeves = "doorTeal", hair = "awningRed",
            style = Hair.Scarf, hatColour = "flowerYellow",
            look = new FaceLook { skin = ArtKit.Hex("E9B48F"), eyeSize = new Vector2(0.052f, 0.066f), lips = ArtKit.Hex("C45A4C") },
        };

        public static VillagerSpec Hollis() => new()
        {
            id = "hollis", height = 1.78f, girth = 0.31f, coat = "foliageDark", coatDark = "hedge", sleeves = "clothBlue", hair = "trunk",
            style = Hair.StrawHat, hatColour = "flowerYellow",
            look = new FaceLook { skin = ArtKit.Hex("E8B08A"), eyeSize = new Vector2(0.046f, 0.06f), freckles = true, bigNose = true, noseColor = ArtKit.Hex("E59A80") },
        };

        public static VillagerSpec Wren() => new()
        {
            id = "wren", height = 1.58f, girth = 0.26f, coat = "clothBlue", coatDark = "doorBlue", hair = "hairBrown",
            style = Hair.Hood, hatColour = "clothYellow",
            look = new FaceLook { skin = ArtKit.Hex("F6D2B8"), eyeSize = new Vector2(0.05f, 0.068f), pupilSize = 0.034f, blushStrength = 0.65f },
        };
    }
}

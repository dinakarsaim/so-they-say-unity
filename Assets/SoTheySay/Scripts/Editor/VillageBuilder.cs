using System.Collections.Generic;
using SoTheySay.Art;
using UnityEngine;

namespace SoTheySay.EditorTools
{
    /// <summary>A window on a house front: centre x, centre y, width, height and dressing.</summary>
    public struct WindowSpec
    {
        public float x, y, w, h;
        public bool shutters, flowers, round;

        public WindowSpec(float x, float y, float w, float h, bool shutters = false, bool flowers = false, bool round = false)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;
            this.shutters = shutters;
            this.flowers = flowers;
            this.round = round;
        }
    }

    public class HouseSpec
    {
        public string name = "House";
        public float width = 5f, depth = 4.5f, wallHeight = 3.4f, roofRise = 2f, overhang = 0.35f;
        public bool ridgeAlongDepth = true; // true: the gable faces the front
        public string wall = "cream", roof = "roof", trim = "timberLight", door = "doorTeal", shutter = "shutterTeal";
        public float doorX, doorWidth = 1.05f, doorHeight = 1.95f;
        public bool chimney = true, floorBand;
        public List<WindowSpec> windows = new();
    }

    /// <summary>
    /// Builds the look test's village pieces from soft blockout shapes. Each piece is built
    /// in local space facing -Z (its front), then placed and turned by the caller.
    /// </summary>
    public class VillageBuilder
    {
        readonly ArtKit k;
        static readonly string[] FlowerColours = { "flowerPink", "flowerWhite", "flowerYellow", "flowerBlue", "flowerRed" };

        public VillageBuilder(ArtKit kit) => k = kit;

        // ------------------------------------------------------------------ houses

        public Transform House(Transform parent, HouseSpec s, Vector3 pos, float yaw)
        {
            Transform root = ArtKit.Group(parent, s.name, pos, yaw);
            float plinth = 0.45f;
            k.Put(root, "Plinth", k.Box(s.width + 0.18f, plinth, s.depth + 0.18f, 0.06f), "stoneDark", new Vector3(0, plinth / 2, 0));
            k.Put(root, "Walls", k.Box(s.width, s.wallHeight, s.depth, 0.09f), s.wall, new Vector3(0, s.wallHeight / 2, 0));
            if (s.floorBand)
                k.Put(root, "FloorBand", k.Box(s.width + 0.08f, 0.16f, s.depth + 0.08f, 0.05f), s.trim,
                    new Vector3(0, s.wallHeight * 0.52f, 0));

            Transform roofRoot = ArtKit.Group(root, "Roof", new Vector3(0, s.wallHeight, 0), s.ridgeAlongDepth ? 0 : 90);
            float span = s.ridgeAlongDepth ? s.width : s.depth;
            float length = s.ridgeAlongDepth ? s.depth : s.width;
            Roof(roofRoot, span, length, s.roofRise, s.overhang, s.wall, s.roof);

            float front = -s.depth / 2;
            Door(root, new Vector3(s.doorX, plinth, front), s.doorWidth, s.doorHeight, s.door, s.trim);
            foreach (var w in s.windows)
            {
                if (w.round) RoundWindow(root, new Vector3(w.x, w.y, front), w.w * 0.5f, s.trim);
                else Window(root, new Vector3(w.x, w.y, front), w.w, w.h, s.trim, s.shutter, w.shutters, w.flowers);
            }

            if (s.chimney)
            {
                float cx = span * 0.22f;
                float roofY = s.roofRise * (1f - cx / (span / 2f));
                var chim = ArtKit.Group(roofRoot, "Chimney", new Vector3(cx, roofY, length * 0.22f));
                k.Put(chim, "Stack", k.Box(0.55f, 1.5f, 0.55f, 0.06f), "brick", new Vector3(0, 0.45f, 0));
                k.Put(chim, "Cap", k.Box(0.72f, 0.16f, 0.72f, 0.05f), "stoneDark", new Vector3(0, 1.22f, 0));
            }

            ArtKit.Solid(root.gameObject.transform, new Vector3(0, (s.wallHeight + s.roofRise) / 2, 0),
                new Vector3(s.width + 0.2f, s.wallHeight + s.roofRise, s.depth + 0.2f));
            return root;
        }

        void Roof(Transform root, float span, float length, float rise, float overhang, string gableColour, string roofColour)
        {
            float half = span / 2f;
            var tri = new List<Vector2> { new(-half, 0), new(0, rise), new(half, 0) };
            k.Put(root, "Gable", k.Mesh($"gable_{span:0.##}_{rise:0.##}_{length:0.##}", () => MeshKit.Extrude(tri, length - 0.04f)),
                gableColour, Vector3.zero);

            float angle = Mathf.Atan2(rise, half);
            float slope = Mathf.Sqrt(half * half + rise * rise);
            float thick = 0.26f;
            Mesh slab = k.Box(slope + overhang + 0.1f, thick, length + overhang * 2f, 0.1f);
            Vector2 u = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 n = new(-Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 start = new Vector2(-half, 0) - u * overhang;
            Vector2 end = new Vector2(0, rise) + u * 0.1f;
            Vector2 mid = (start + end) * 0.5f + n * (thick * 0.5f - 0.03f);
            k.Put(root, "RoofLeft", slab, roofColour, new Vector3(mid.x, mid.y, 0), new Vector3(0, 0, angle * Mathf.Rad2Deg));
            k.Put(root, "RoofRight", slab, roofColour, new Vector3(-mid.x, mid.y, 0), new Vector3(0, 0, -angle * Mathf.Rad2Deg));
            k.Put(root, "Ridge", k.Cyl(0.13f, length + overhang * 2f + 0.04f, 0.05f, 12), roofColour,
                new Vector3(0, rise + thick * 0.55f, -(length + overhang * 2f + 0.04f) / 2f), new Vector3(90, 0, 0));
        }

        void Door(Transform root, Vector3 baseFront, float w, float h, string colour, string trim)
        {
            var g = ArtKit.Group(root, "Door", baseFront);
            k.Put(g, "Frame", k.Box(w + 0.22f, h - w * 0.5f + 0.06f, 0.14f, 0.04f), trim, new Vector3(0, (h - w * 0.5f) / 2f, -0.02f));
            k.Put(g, "FrameArch", k.Cyl(w * 0.5f + 0.11f, 0.14f, 0.03f, 28), trim,
                new Vector3(0, h - w * 0.5f, 0.05f), new Vector3(-90, 0, 0));
            k.Put(g, "Slab", k.Box(w, h - w * 0.5f, 0.12f, 0.03f), colour, new Vector3(0, (h - w * 0.5f) / 2f, -0.06f));
            k.Put(g, "Arch", k.Cyl(w * 0.5f, 0.12f, 0.025f, 28), colour,
                new Vector3(0, h - w * 0.5f, 0.0f), new Vector3(-90, 0, 0));
            for (int i = -1; i <= 1; i += 2)
                k.Put(g, "Plank", k.Box(0.03f, h - w * 0.5f - 0.2f, 0.02f, 0.01f), "timber",
                    new Vector3(i * w * 0.22f, (h - w * 0.5f) / 2f, -0.125f));
            k.Put(g, "Knob", k.Blob(0.05f, 0.05f, 0.05f), "crumpGold", new Vector3(w * 0.32f, h * 0.45f, -0.15f));
            k.Put(g, "Step", k.Box(w + 0.6f, 0.18f, 0.55f, 0.05f), "stone", new Vector3(0, -0.36f, -0.3f));
        }

        void Window(Transform root, Vector3 c, float w, float h, string trim, string shutter, bool shutters, bool flowers)
        {
            var g = ArtKit.Group(root, "Window", c);
            k.Put(g, "Frame", k.Box(w + 0.2f, h + 0.2f, 0.12f, 0.045f), trim, new Vector3(0, 0, 0f));
            k.Put(g, "Glass", k.Box(w, h, 0.06f, 0.015f), "glass", new Vector3(0, 0, -0.05f));
            k.Put(g, "MullionV", k.Box(0.05f, h, 0.05f, 0.015f), trim, new Vector3(0, 0, -0.095f));
            k.Put(g, "MullionH", k.Box(w, 0.05f, 0.05f, 0.015f), trim, new Vector3(0, h * 0.12f, -0.095f));
            k.Put(g, "Sill", k.Box(w + 0.34f, 0.08f, 0.22f, 0.03f), trim, new Vector3(0, -h / 2f - 0.12f, -0.1f));
            if (shutters)
            {
                float sw = w * 0.52f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var sh = k.Put(g, "Shutter", k.Box(sw, h + 0.1f, 0.06f, 0.025f), shutter,
                        new Vector3(side * (w / 2f + 0.12f + sw / 2f), 0, -0.06f), new Vector3(0, side * -8f, 0));
                    k.Put(sh.transform, "Slat", k.Box(sw * 0.7f, 0.04f, 0.02f, 0.01f), "timber", new Vector3(0, h * 0.22f, -0.04f));
                    k.Put(sh.transform, "Slat", k.Box(sw * 0.7f, 0.04f, 0.02f, 0.01f), "timber", new Vector3(0, -h * 0.22f, -0.04f));
                }
            }
            if (flowers)
            {
                k.Put(g, "Box", k.Box(w + 0.2f, 0.22f, 0.26f, 0.04f), "timber", new Vector3(0, -h / 2f - 0.27f, -0.2f));
                int count = Mathf.RoundToInt(w / 0.13f);
                for (int i = 0; i < count; i++)
                {
                    float x = -w / 2f + (i + 0.5f) * w / count;
                    k.Put(g, "Leaf", k.Blob(0.09f, 0.07f, 0.09f), "hedgeLight", new Vector3(x, -h / 2f - 0.13f, -0.2f));
                    k.Put(g, "Flower", k.Blob(0.055f, 0.055f, 0.055f), k.Pick(FlowerColours),
                        new Vector3(x + k.Range(-0.03f, 0.03f), -h / 2f - 0.06f + k.Range(0, 0.05f), -0.24f + k.Range(-0.04f, 0.04f)));
                }
            }
        }

        void RoundWindow(Transform root, Vector3 c, float r, string trim)
        {
            var g = ArtKit.Group(root, "RoundWindow", c);
            k.Put(g, "Glass", k.Cyl(r, 0.1f, 0.02f, 28), "glass", new Vector3(0, 0, 0.02f), new Vector3(-90, 0, 0));
            k.Put(g, "Frame", k.Ring(r + 0.02f, 0.06f), trim, new Vector3(0, 0, -0.06f), new Vector3(90, 0, 0));
            k.Put(g, "Bar", k.Box(0.04f, r * 2f, 0.05f, 0.015f), trim, new Vector3(0, 0, -0.09f));
            k.Put(g, "Bar", k.Box(r * 2f, 0.04f, 0.05f, 0.015f), trim, new Vector3(0, 0, -0.09f));
        }

        /// <summary>Striped awning over a shop front, sloping down and out from the wall.</summary>
        public void Awning(Transform house, float x, float y, float frontZ, float width, float reach = 0.95f, int stripes = 8)
        {
            var g = ArtKit.Group(house, "Awning", new Vector3(x, y, frontZ));
            float tilt = 24f;
            float sw = width / stripes;
            float dz = Mathf.Cos(tilt * Mathf.Deg2Rad) * reach / 2f, dy = Mathf.Sin(tilt * Mathf.Deg2Rad) * reach / 2f;
            for (int i = 0; i < stripes; i++)
            {
                float sx = -width / 2f + (i + 0.5f) * sw;
                string col = i % 2 == 0 ? "awningRed" : "cream";
                k.Put(g, "Stripe", k.Box(sw + 0.005f, 0.05f, reach, 0.02f), col, new Vector3(sx, -dy, -dz), new Vector3(-tilt, 0, 0));
                k.Put(g, "Scallop", k.Blob(sw * 0.5f, 0.09f, 0.03f), col, new Vector3(sx, -dy * 2f - 0.04f, -dz * 2f));
            }
            k.Put(g, "Bar", k.Box(width + 0.1f, 0.06f, 0.06f, 0.02f), "timber", new Vector3(0, 0.02f, -0.03f));
        }

        /// <summary>A sign hanging from a bracket that sticks out of the wall.</summary>
        public void HangingSign(Transform house, Vector3 wallPoint, string board, string emblem)
        {
            var g = ArtKit.Group(house, "Sign", wallPoint);
            k.Put(g, "Bracket", k.Box(0.07f, 0.07f, 0.95f, 0.02f), "metal", new Vector3(0, 0, -0.47f));
            k.Put(g, "Strut", k.Box(0.04f, 0.04f, 0.6f, 0.015f), "metal", new Vector3(0, -0.2f, -0.25f), new Vector3(-35, 0, 0));
            k.Put(g, "Board", k.Box(0.07f, 0.55f, 0.72f, 0.04f), board, new Vector3(0, -0.36f, -0.6f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Put(g, "Loaf", k.Blob(0.05f, 0.13f, 0.26f), emblem, new Vector3(side * 0.05f, -0.36f, -0.6f));
                k.Put(g, "Score", k.Box(0.02f, 0.02f, 0.14f, 0.008f), "breadDark", new Vector3(side * 0.095f, -0.3f, -0.6f), new Vector3(30, 0, 0));
            }
        }

        // ------------------------------------------------------------------ square furniture

        public Transform Well(Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "Well", pos, yaw);
            int blocks = 10;
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < blocks; i++)
            {
                float a = (i + layer * 0.5f) / blocks * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 0.78f, 0.21f + layer * 0.41f, Mathf.Sin(a) * 0.78f);
                k.Put(g, "Stone", k.Box(0.52f, 0.4f, 0.32f, 0.08f), (i + layer) % 3 == 0 ? "stoneDark" : "stone", p,
                    new Vector3(0, -a * Mathf.Rad2Deg + 90f + k.Range(-4, 4), 0));
            }
            k.Put(g, "Rim", k.Ring(0.78f, 0.13f), "stone", new Vector3(0, 0.86f, 0));
            k.Put(g, "Water", k.Cyl(0.64f, 0.05f, 0.01f, 28), "water", new Vector3(0, 0.55f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "Post", k.Box(0.15f, 2.05f, 0.15f, 0.04f), "timber", new Vector3(side * 0.86f, 1.02f, 0));
            k.Put(g, "Axle", k.Cyl(0.055f, 1.9f, 0.02f, 12), "timber", new Vector3(-0.95f, 1.55f, 0), new Vector3(0, 0, -90));
            k.Put(g, "Rope", k.Cyl(0.02f, 0.75f, 0.005f, 8), "sack", new Vector3(0, 0.8f, 0));
            k.Put(g, "Bucket", k.Mesh("bucket", () => MeshKit.Lathe(new List<Vector2>
                { new(0, 0), new(0.13f, 0), new(0.13f, 0), new(0.16f, 0.24f), new(0.16f, 0.24f), new(0.13f, 0.24f), new(0.12f, 0.05f), new(0, 0.05f) }, 18)),
                "timberLight", new Vector3(0.0f, 0.58f, 0));
            k.Put(g, "BucketBand", k.Ring(0.15f, 0.018f), "metal", new Vector3(0, 0.7f, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "RoofSlab", k.Box(2.3f, 0.1f, 0.95f, 0.04f), "roofDark",
                    new Vector3(0, 2.2f, side * 0.36f), new Vector3(side * 34f, 0, 0));
            k.Put(g, "RoofRidge", k.Cyl(0.07f, 2.34f, 0.03f, 10), "roofDark", new Vector3(-1.17f, 2.5f, 0), new Vector3(0, 0, -90));
            // Only the stone wall is solid (0.9 m): people see over it, and a crouched Pip hides behind it.
            ArtKit.Solid(g, new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.9f, 1.7f));
            return g;
        }

        public Transform Hedge(Transform parent, Vector3 from, Vector3 to, float height = 0.95f, float thickness = 0.85f)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            var g = ArtKit.Group(parent, "Hedge", (from + to) / 2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f);
            k.Put(g, "Body", k.Box(len, height, thickness, Mathf.Min(0.32f, height * 0.4f), 4), "hedge", new Vector3(0, height / 2f, 0));
            int bumps = Mathf.Max(2, Mathf.RoundToInt(len / 0.55f));
            for (int i = 0; i < bumps; i++)
            {
                float x = -len / 2f + (i + 0.5f) * len / bumps + k.Range(-0.08f, 0.08f);
                float r = Mathf.Round(k.Range(0.28f, 0.38f) * 25f) / 25f;
                k.Put(g, "Bump", k.Blob(r, r * 0.8f, r), i % 3 == 0 ? "hedge" : "hedgeLight",
                    new Vector3(x, height - 0.05f + k.Range(-0.04f, 0.06f), k.Range(-0.12f, 0.12f)));
            }
            ArtKit.Solid(g, new Vector3(0, height / 2f, 0), new Vector3(len, height + 0.2f, thickness));
            return g;
        }

        public Transform Fence(Transform parent, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            var g = ArtKit.Group(parent, "Fence", from, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f);
            var outline = new List<Vector2> { new(-0.045f, 0), new(0.045f, 0), new(0.045f, 0.76f), new(0, 0.85f), new(-0.045f, 0.76f) };
            Mesh picket = k.Mesh("picket", () => MeshKit.Extrude(outline, 0.035f));
            int n = Mathf.FloorToInt(len / 0.17f);
            for (int i = 0; i <= n; i++)
                k.Put(g, "Picket", picket, "fence", new Vector3(i * 0.17f, 0, 0), new Vector3(k.Range(-2, 2), 0, k.Range(-2.5f, 2.5f)));
            foreach (float y in new[] { 0.22f, 0.6f })
                k.Put(g, "Rail", k.Box(len + 0.1f, 0.06f, 0.035f, 0.015f), "fence", new Vector3(len / 2f, y, 0.035f));
            ArtKit.Solid(g, new Vector3(len / 2f, 0.45f, 0), new Vector3(len, 0.9f, 0.15f));
            return g;
        }

        public Transform Tree(Transform parent, Vector3 pos, float size, string leaves = "foliage")
        {
            var g = ArtKit.Group(parent, "Tree", pos, k.Range(0, 360));
            float h = 2.3f * size;
            k.Put(g, "Trunk", k.Mesh($"trunk_{size:0.##}", () => MeshKit.Lathe(new List<Vector2>
                { new(0.34f * size, 0), new(0.24f * size, 0.25f * size), new(0.17f * size, h * 0.6f), new(0.14f * size, h), new(0, h + 0.05f) }, 14)),
                "trunk", Vector3.zero);
            k.Put(g, "Branch", k.Cyl(0.08f * size, 0.9f * size, 0.03f, 10), "trunk", new Vector3(0, h * 0.62f, 0), new Vector3(0, 0, -40));
            string alt = leaves == "foliage" ? "foliageDark" : "foliage";
            var lumps = new[]
            {
                (new Vector3(0, 0.9f, 0), 1.45f),
                (new Vector3(0.85f, 0.55f, 0.2f), 1.0f),
                (new Vector3(-0.75f, 0.6f, -0.3f), 1.05f),
                (new Vector3(0.1f, 0.5f, 0.85f), 0.95f),
                (new Vector3(-0.2f, 1.55f, -0.1f), 0.9f),
            };
            for (int i = 0; i < lumps.Length; i++)
            {
                float r = lumps[i].Item2 * size;
                k.Put(g, "Leaves", k.Blob(r, r * 0.88f, r, 12, 18), i % 2 == 0 ? leaves : alt,
                    new Vector3(0, h, 0) + lumps[i].Item1 * size);
            }
            var col = g.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, h / 2f, 0);
            col.radius = 0.3f * size;
            col.height = h;
            return g;
        }

        public Transform Bush(Transform parent, Vector3 pos, float size, bool flowers)
        {
            var g = ArtKit.Group(parent, "Bush", pos, k.Range(0, 360));
            k.Put(g, "Body", k.Blob(0.6f * size, 0.5f * size, 0.55f * size), "hedgeLight", new Vector3(0, 0.3f * size, 0));
            k.Put(g, "Body2", k.Blob(0.42f * size, 0.38f * size, 0.4f * size), "hedge", new Vector3(0.35f * size, 0.25f * size, 0.15f * size));
            if (flowers)
            {
                string c = k.Pick(FlowerColours);
                for (int i = 0; i < 9; i++)
                {
                    float a = k.Range(0, Mathf.PI * 2f), e = k.Range(0.1f, 1.2f);
                    var p = new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * 0.58f * size, 0.3f * size + Mathf.Sin(e) * 0.48f * size,
                        Mathf.Sin(a) * Mathf.Cos(e) * 0.53f * size);
                    k.Put(g, "Flower", k.Blob(0.07f, 0.07f, 0.07f), c, p);
                }
            }
            return g;
        }

        public void FlowerPatch(Transform parent, Vector3 centre, float radius, int count)
        {
            var g = ArtKit.Group(parent, "Flowers", centre);
            for (int i = 0; i < count; i++)
            {
                float a = k.Range(0, Mathf.PI * 2f), r = radius * Mathf.Sqrt(k.Range(0, 1));
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = k.Range(0.18f, 0.34f);
                k.Put(g, "Stem", k.Cyl(0.012f, h, 0.004f, 6), "hedge", p);
                k.Put(g, "Bloom", k.Blob(0.06f, 0.045f, 0.06f), k.Pick(FlowerColours), p + Vector3.up * h);
            }
        }

        public Transform LampPost(Transform parent, Vector3 pos)
        {
            var g = ArtKit.Group(parent, "Lamp", pos);
            k.Put(g, "Base", k.Cyl(0.16f, 0.3f, 0.05f, 16), "metal", Vector3.zero);
            k.Put(g, "Pole", k.Cyl(0.05f, 2.6f, 0.02f, 12), "metal", Vector3.zero);
            k.Put(g, "Lantern", k.Box(0.3f, 0.4f, 0.3f, 0.05f), "lampGlow", new Vector3(0, 2.75f, 0));
            k.Put(g, "Cap", k.Mesh("lampCap", () => MeshKit.Lathe(new List<Vector2> { new(0, 0), new(0.28f, 0), new(0, 0.22f) }, 4)),
                "metal", new Vector3(0, 2.95f, 0), new Vector3(0, 45, 0));
            k.Put(g, "Bottom", k.Box(0.34f, 0.06f, 0.34f, 0.02f), "metal", new Vector3(0, 2.55f, 0));
            var col = g.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.4f, 0);
            col.radius = 0.15f;
            col.height = 2.9f;
            return g;
        }

        public Transform Crate(Transform parent, Vector3 pos, float yaw, float size = 0.6f)
        {
            var g = ArtKit.Group(parent, "Crate", pos, yaw);
            k.Put(g, "Box", k.Box(size, size, size, 0.05f), "timberLight", new Vector3(0, size / 2f, 0));
            foreach (float y in new[] { 0.15f, 0.85f })
                k.Put(g, "Band", k.Box(size + 0.02f, 0.07f, size + 0.02f, 0.02f), "timber", new Vector3(0, size * y, 0));
            ArtKit.Solid(g, new Vector3(0, size / 2f, 0), Vector3.one * size);
            return g;
        }

        public Transform Sack(Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "Sack", pos, yaw);
            k.Put(g, "Body", k.Blob(0.3f, 0.34f, 0.26f), "sack", new Vector3(0, 0.3f, 0));
            k.Put(g, "Neck", k.Blob(0.12f, 0.1f, 0.12f), "sack", new Vector3(0, 0.66f, 0));
            k.Put(g, "Tie", k.Ring(0.1f, 0.025f), "timber", new Vector3(0, 0.6f, 0));
            return g;
        }

        public Transform Barrel(Transform parent, Vector3 pos)
        {
            var g = ArtKit.Group(parent, "Barrel", pos, k.Range(0, 360));
            k.Put(g, "Body", k.Mesh("barrel", () => MeshKit.Lathe(new List<Vector2>
                { new(0, 0), new(0.3f, 0), new(0.36f, 0.25f), new(0.38f, 0.45f), new(0.36f, 0.65f), new(0.3f, 0.9f), new(0, 0.9f) }, 20)),
                "timberLight", Vector3.zero);
            foreach (var (y, r) in new[] { (0.12f, 0.33f), (0.78f, 0.33f) })
                k.Put(g, "Hoop", k.Ring(r, 0.025f), "metal", new Vector3(0, y, 0));
            var col = g.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.45f, 0);
            col.radius = 0.36f;
            col.height = 0.9f;
            return g;
        }

        public Transform Bench(Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "Bench", pos, yaw);
            k.Put(g, "Seat", k.Box(1.7f, 0.09f, 0.45f, 0.03f), "timberLight", new Vector3(0, 0.46f, 0));
            k.Put(g, "Back", k.Box(1.7f, 0.32f, 0.07f, 0.03f), "timberLight", new Vector3(0, 0.78f, 0.22f), new Vector3(-10, 0, 0));
            for (int side = -1; side <= 1; side += 2)
                k.Put(g, "Leg", k.Box(0.09f, 0.46f, 0.42f, 0.02f), "timber", new Vector3(side * 0.7f, 0.23f, 0.02f));
            ArtKit.Solid(g, new Vector3(0, 0.45f, 0.05f), new Vector3(1.7f, 0.9f, 0.55f));
            return g;
        }

        public Transform BreadTable(Transform parent, Vector3 pos, float yaw)
        {
            var g = ArtKit.Group(parent, "BreadTable", pos, yaw);
            k.Put(g, "Top", k.Box(1.5f, 0.08f, 0.7f, 0.03f), "timberLight", new Vector3(0, 0.78f, 0));
            k.Put(g, "Cloth", k.Box(1.3f, 0.02f, 0.72f, 0.01f), "cream", new Vector3(0, 0.83f, 0));
            foreach (var p in new[] { new Vector2(-0.65f, -0.28f), new Vector2(0.65f, -0.28f), new Vector2(-0.65f, 0.28f), new Vector2(0.65f, 0.28f) })
                k.Put(g, "Leg", k.Box(0.07f, 0.76f, 0.07f, 0.02f), "timber", new Vector3(p.x, 0.38f, p.y));
            for (int i = 0; i < 5; i++)
            {
                var lp = new Vector3(-0.5f + i * 0.25f, 0.9f, k.Range(-0.12f, 0.12f));
                bool round = i % 2 == 1;
                k.Put(g, "Loaf", round ? k.Blob(0.12f, 0.08f, 0.12f) : k.Blob(0.09f, 0.08f, 0.19f), i % 3 == 0 ? "breadDark" : "bread",
                    lp, new Vector3(0, k.Range(-25, 25), 0));
            }
            k.Put(g, "Basket", k.Mesh("basket", () => MeshKit.Lathe(new List<Vector2>
                { new(0, 0), new(0.16f, 0), new(0.16f, 0), new(0.22f, 0.16f), new(0.22f, 0.16f), new(0.19f, 0.16f), new(0.14f, 0.03f), new(0, 0.03f) }, 18)),
                "timberLight", new Vector3(0.5f, 0.84f, 0.12f));
            for (int i = 0; i < 3; i++)
                k.Put(g, "Bun", k.Blob(0.07f, 0.055f, 0.07f), "bread", new Vector3(0.45f + i * 0.05f, 1.0f, 0.08f + (i % 2) * 0.07f));
            ArtKit.Solid(g, new Vector3(0, 0.45f, 0), new Vector3(1.5f, 0.9f, 0.7f));
            return g;
        }

        public Transform FlowerPot(Transform parent, Vector3 pos, string flower)
        {
            var g = ArtKit.Group(parent, "Pot", pos);
            k.Put(g, "Pot", k.Mesh("pot", () => MeshKit.Lathe(new List<Vector2>
                { new(0, 0), new(0.16f, 0), new(0.16f, 0), new(0.21f, 0.32f), new(0.24f, 0.33f), new(0.24f, 0.4f), new(0.2f, 0.4f), new(0, 0.38f) }, 18)),
                "brick", Vector3.zero);
            k.Put(g, "Leaves", k.Blob(0.24f, 0.2f, 0.24f), "hedgeLight", new Vector3(0, 0.5f, 0));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                k.Put(g, "Bloom", k.Blob(0.07f, 0.06f, 0.07f), flower, new Vector3(Mathf.Cos(a) * 0.15f, 0.62f + (i % 2) * 0.05f, Mathf.Sin(a) * 0.15f));
            }
            return g;
        }

        public Transform WashingLine(Transform parent, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = new Vector2(d.x, d.z).magnitude;
            var g = ArtKit.Group(parent, "WashingLine", a, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f);
            foreach (float x in new[] { 0f, len })
                k.Put(g, "Post", k.Box(0.1f, 2.1f, 0.1f, 0.03f), "timber", new Vector3(x, 1.05f, 0));
            k.Put(g, "Line", k.Box(len, 0.02f, 0.02f, 0.008f), "white", new Vector3(len / 2f, 1.95f, 0));
            string[] cloths = { "clothBlue", "clothPink", "white", "clothYellow", "clothBlue" };
            float x0 = 0.45f;
            for (int i = 0; i < cloths.Length && x0 < len - 0.4f; i++)
            {
                float w = k.Range(0.4f, 0.7f), h = k.Range(0.45f, 0.75f);
                k.Put(g, "Cloth", k.Box(w, h, 0.03f, 0.012f), cloths[i], new Vector3(x0 + w / 2f, 1.95f - h / 2f, 0), new Vector3(k.Range(-4, 4), 0, k.Range(-3, 3)));
                x0 += w + 0.18f;
            }
            return g;
        }

        // ------------------------------------------------------------------ ground

        /// <summary>A cobbled area: a soft base with scattered, merged cobbles in three tones.</summary>
        public void CobbledArea(Transform parent, string name, Vector3 centre, Vector2 size, float density, float yaw = 0)
        {
            var g = ArtKit.Group(parent, name, centre, yaw);
            k.Put(g, "Base", k.Box(size.x, 0.06f, size.y, 0.03f, 2), "path", Vector3.zero);
            var lists = new Dictionary<string, (List<Mesh>, List<Matrix4x4>)>
            {
                ["cobble"] = (new(), new()), ["cobbleLight"] = (new(), new()), ["cobbleDark"] = (new(), new()),
            };
            Mesh[] stones = { k.Box(0.3f, 0.06f, 0.24f, 0.025f, 2), k.Box(0.36f, 0.06f, 0.28f, 0.028f, 2), k.Box(0.24f, 0.06f, 0.22f, 0.025f, 2) };
            float step = 0.4f;
            for (float x = -size.x / 2f + 0.3f; x < size.x / 2f - 0.3f; x += step)
            for (float z = -size.y / 2f + 0.3f; z < size.y / 2f - 0.3f; z += step)
            {
                float edge = Mathf.Min(size.x / 2f - Mathf.Abs(x), size.y / 2f - Mathf.Abs(z));
                float keep = density * Mathf.Clamp01(edge / 1.2f + 0.25f);
                if (k.Range(0, 1) > keep) continue;
                string tone = k.Range(0, 1) < 0.5f ? "cobble" : k.Range(0, 1) < 0.5f ? "cobbleLight" : "cobbleDark";
                var m = Matrix4x4.TRS(new Vector3(x + k.Range(-0.08f, 0.08f), 0.02f, z + k.Range(-0.08f, 0.08f)),
                    Quaternion.Euler(0, k.Range(-25, 25), 0), Vector3.one * k.Range(0.85f, 1.15f));
                lists[tone].Item1.Add(stones[k.Rng.Next(stones.Length)]);
                lists[tone].Item2.Add(m);
            }
            foreach (var kv in lists)
            {
                if (kv.Value.Item1.Count == 0) continue;
                Mesh merged = k.Mesh($"{name}_{kv.Key}", () => MeshKit.Merge(kv.Value.Item1, kv.Value.Item2, name));
                k.Put(g, "Cobbles_" + kv.Key, merged, kv.Key, Vector3.zero);
            }
        }

        public void Hills(Transform parent)
        {
            var g = ArtKit.Group(parent, "Backdrop");
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f + k.Range(-0.1f, 0.1f);
                float r = k.Range(62, 78);
                var s = new Vector3(Mathf.Round(k.Range(22, 34)), Mathf.Round(k.Range(7, 13)), Mathf.Round(k.Range(14, 20)));
                k.Put(g, "Hill", k.Blob(s.x, s.y, s.z, 10, 20), i % 2 == 0 ? "hill" : "hillFar",
                    new Vector3(Mathf.Cos(a) * r, -2.5f, Mathf.Sin(a) * r), new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            for (int i = 0; i < 34; i++)
            {
                float a = k.Range(0, Mathf.PI * 2f);
                float r = k.Range(26, 42);
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                Tree(g, p, Mathf.Round(k.Range(1.0f, 1.6f) * 5f) / 5f, k.Range(0, 1) < 0.35f ? "foliageWarm" : "foliage");
            }
        }

        public void GroundPatches(Transform parent, int count, float radius)
        {
            var g = ArtKit.Group(parent, "GrassPatches");
            for (int i = 0; i < count; i++)
            {
                float a = k.Range(0, Mathf.PI * 2f), r = k.Range(6, radius);
                var p = new Vector3(Mathf.Cos(a) * r, 0.002f + i * 0.0007f, Mathf.Sin(a) * r);
                k.Put(g, "Patch", k.Blob(Mathf.Round(k.Range(1.5f, 4f) * 2f) / 2f, 0.02f, Mathf.Round(k.Range(1.2f, 3f) * 2f) / 2f, 6, 16), i % 2 == 0 ? "grassLight" : "grassDark",
                    p, new Vector3(0, k.Range(0, 360), 0));
            }
        }
    }
}

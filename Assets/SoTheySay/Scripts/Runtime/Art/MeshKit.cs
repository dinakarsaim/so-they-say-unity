using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.Art
{
    /// <summary>
    /// Builds soft, simple shapes for blockout art: rounded boxes, lathed solids
    /// (cylinders, cones, hats, barrels, spheres), extruded outlines and a head
    /// whose UVs project a drawn face onto its front.
    /// </summary>
    public static class MeshKit
    {
        // ---------------------------------------------------------------- rounded box

        /// <summary>A box with every edge rounded by <paramref name="radius"/>.</summary>
        public static Mesh RoundedBox(Vector3 size, float radius, int segments = 4)
        {
            Vector3 h = size * 0.5f;
            radius = Mathf.Clamp(radius, 0.0005f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) - 0.0001f);
            Vector3 inner = new Vector3(h.x - radius, h.y - radius, h.z - radius);

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();

            float[] Coords(float half)
            {
                var c = new float[2 * (segments + 1)];
                for (int i = 0; i <= segments; i++)
                {
                    c[i] = -half + radius * i / segments;
                    c[segments + 1 + i] = half - radius + radius * i / segments;
                }
                return c;
            }

            void Face(int axis, float sign)
            {
                int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                float[] uc = Coords(h[ua]);
                float[] vc = Coords(h[va]);
                int start = verts.Count;
                for (int j = 0; j < vc.Length; j++)
                for (int i = 0; i < uc.Length; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[axis] = sign * h[axis];
                    p[ua] = uc[i];
                    p[va] = vc[j];
                    Vector3 c = new Vector3(
                        Mathf.Clamp(p.x, -inner.x, inner.x),
                        Mathf.Clamp(p.y, -inner.y, inner.y),
                        Mathf.Clamp(p.z, -inner.z, inner.z));
                    Vector3 n = (p - c).normalized;
                    verts.Add(c + n * radius);
                    normals.Add(n);
                }
                Vector3 faceNormal = Vector3.zero;
                faceNormal[axis] = sign;
                int w = uc.Length;
                for (int j = 0; j < vc.Length - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = start + j * w + i, b = a + 1, c = a + w, d = c + 1;
                    AddQuad(tris, verts, a, b, d, c, faceNormal);
                }
            }

            for (int axis = 0; axis < 3; axis++)
            {
                Face(axis, 1f);
                Face(axis, -1f);
            }
            return Build("RoundedBox", verts, normals, tris);
        }

        // ---------------------------------------------------------------- lathe

        /// <summary>
        /// Spins a profile (x = radius, y = height, listed bottom to top) around the Y axis.
        /// Repeat a point to make a hard edge there. A first or last point with a radius
        /// above zero gets a flat cap.
        /// </summary>
        public static Mesh Lathe(IList<Vector2> profile, int sides = 24, bool caps = true)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            int n = profile.Count;

            for (int i = 0; i < n; i++)
            {
                Vector2 t = ProfileTangent(profile, i);
                Vector2 n2 = new Vector2(t.y, -t.x);
                for (int s = 0; s < sides; s++)
                {
                    float ang = s * Mathf.PI * 2f / sides;
                    float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    verts.Add(new Vector3(profile[i].x * cs, profile[i].y, profile[i].x * sn));
                    normals.Add(new Vector3(n2.x * cs, n2.y, n2.x * sn).normalized);
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                if ((profile[i] - profile[i + 1]).sqrMagnitude < 1e-10f) continue;
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    int a = i * sides + s, b = i * sides + s2, c = (i + 1) * sides + s, d = (i + 1) * sides + s2;
                    Vector3 outward = (normals[a] + normals[d]).normalized;
                    AddQuad(tris, verts, a, b, d, c, outward);
                }
            }
            if (caps && profile[0].x > 1e-4f) Cap(verts, normals, tris, profile[0], sides, -1f);
            if (caps && profile[n - 1].x > 1e-4f) Cap(verts, normals, tris, profile[n - 1], sides, 1f);
            return Build("Lathe", verts, normals, tris);
        }

        static Vector2 ProfileTangent(IList<Vector2> p, int i)
        {
            int n = p.Count;
            bool dupNext = i < n - 1 && (p[i + 1] - p[i]).sqrMagnitude < 1e-10f;
            bool dupPrev = i > 0 && (p[i] - p[i - 1]).sqrMagnitude < 1e-10f;
            Vector2 t;
            if (dupNext) t = i > 0 ? p[i] - p[i - 1] : Vector2.up;
            else if (dupPrev) t = i < n - 1 ? p[i + 1] - p[i] : Vector2.up;
            else if (i == 0) t = p[1] - p[0];
            else if (i == n - 1) t = p[n - 1] - p[n - 2];
            else t = (p[i + 1] - p[i]).normalized + (p[i] - p[i - 1]).normalized;
            if (t.sqrMagnitude < 1e-10f) t = Vector2.up;
            return t.normalized;
        }

        static void Cap(List<Vector3> verts, List<Vector3> normals, List<int> tris, Vector2 ring, int sides, float dir)
        {
            Vector3 nrm = new Vector3(0, dir, 0);
            int centre = verts.Count;
            verts.Add(new Vector3(0, ring.y, 0));
            normals.Add(nrm);
            for (int s = 0; s < sides; s++)
            {
                float ang = s * Mathf.PI * 2f / sides;
                verts.Add(new Vector3(ring.x * Mathf.Cos(ang), ring.y, ring.x * Mathf.Sin(ang)));
                normals.Add(nrm);
            }
            for (int s = 0; s < sides; s++)
                AddTri(tris, verts, centre, centre + 1 + s, centre + 1 + (s + 1) % sides, nrm);
        }

        /// <summary>A sphere-ish solid from a half circle, squashed by <paramref name="scale"/>.</summary>
        public static Mesh Blob(Vector3 scale, int rings = 12, int sides = 20)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * i / rings;
                prof.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            Mesh m = Lathe(prof, sides);
            return Scaled(m, scale);
        }

        /// <summary>
        /// An open spherical shell around +Y, from the bottom pole up to an opening of
        /// radius <paramref name="openingRadius"/>. Used for hoods.
        /// </summary>
        public static Mesh OpenShell(float radius, float openingRadius, int rings = 14, int sides = 28)
        {
            float top = Mathf.Acos(Mathf.Clamp01(openingRadius / radius));
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + (top + Mathf.PI / 2) * i / rings;
                prof.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
            return Lathe(prof, sides, caps: false);
        }

        /// <summary>A cylinder with its bottom at y = 0 and softly rounded rims.</summary>
        public static Mesh RoundedCylinder(float radius, float height, float bevel, int sides = 24)
        {
            bevel = Mathf.Min(bevel, radius * 0.5f, height * 0.5f);
            var p = new List<Vector2> { new Vector2(0, 0) };
            for (int i = 0; i <= 3; i++)
            {
                float a = -Mathf.PI / 2 + (Mathf.PI / 2) * i / 3;
                p.Add(new Vector2(radius - bevel + Mathf.Cos(a) * bevel, bevel + Mathf.Sin(a) * bevel));
            }
            for (int i = 0; i <= 3; i++)
            {
                float a = (Mathf.PI / 2) * i / 3;
                p.Add(new Vector2(radius - bevel + Mathf.Cos(a) * bevel, height - bevel + Mathf.Sin(a) * bevel));
            }
            p.Add(new Vector2(0, height));
            return Lathe(p, sides);
        }

        /// <summary>A ring (torus) lying in the XZ plane.</summary>
        public static Mesh Torus(float major, float minor, int rings = 10, int sides = 24)
        {
            var p = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * 2 * i / rings;
                p.Add(new Vector2(major + Mathf.Cos(a) * minor, Mathf.Sin(a) * minor));
            }
            return Lathe(p, sides);
        }

        // ---------------------------------------------------------------- extrude

        /// <summary>
        /// Extrudes a convex outline drawn in the XY plane (clockwise seen from -Z)
        /// along Z, centred on z = 0. Used for gables, pickets and signs.
        /// </summary>
        public static Mesh Extrude(IList<Vector2> outline, float depth)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            float hz = depth * 0.5f;
            int n = outline.Count;
            Vector2 centre = Vector2.zero;
            foreach (var p in outline) centre += p;
            centre /= n;

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 nrm = new Vector3(0, 0, side);
                int c = verts.Count;
                verts.Add(new Vector3(centre.x, centre.y, side * hz));
                normals.Add(nrm);
                for (int i = 0; i < n; i++)
                {
                    verts.Add(new Vector3(outline[i].x, outline[i].y, side * hz));
                    normals.Add(nrm);
                }
                for (int i = 0; i < n; i++)
                    AddTri(tris, verts, c, c + 1 + i, c + 1 + (i + 1) % n, nrm);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a2 = outline[i], b2 = outline[(i + 1) % n];
                Vector2 e = (b2 - a2).normalized;
                Vector2 out2 = new Vector2(e.y, -e.x);
                if (Vector2.Dot(out2, (a2 + b2) * 0.5f - centre) < 0) out2 = -out2;
                Vector3 nrm = new Vector3(out2.x, out2.y, 0);
                int s = verts.Count;
                verts.Add(new Vector3(a2.x, a2.y, -hz));
                verts.Add(new Vector3(b2.x, b2.y, -hz));
                verts.Add(new Vector3(b2.x, b2.y, hz));
                verts.Add(new Vector3(a2.x, a2.y, hz));
                for (int k = 0; k < 4; k++) normals.Add(nrm);
                AddQuad(tris, verts, s, s + 1, s + 2, s + 3, nrm);
            }
            return Build("Extrude", verts, normals, tris);
        }

        // ---------------------------------------------------------------- head

        /// <summary>
        /// A sphere of radius <paramref name="radius"/> centred on the origin whose UVs
        /// project a face texture onto its front (+Z). The face's features should sit
        /// within 0.3 of the texture centre; the rim of the texture wraps the back.
        /// </summary>
        public static Mesh Head(float radius, Vector3 squash, int rings = 20, int sides = 32)
        {
            Mesh m = Blob(Vector3.one, rings, sides);
            var v = m.vertices;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = v[i];
                Vector2 xy = new Vector2(p.x, p.y);
                float len = xy.magnitude;
                Vector2 dir = len > 1e-5f ? xy / len : Vector2.zero;
                float f = p.z >= 0 ? len * 0.4f : 0.4f + 0.08f * (-p.z);
                // The face looks out along +Z, so mirror X to keep the drawing the right way round.
                uv[i] = new Vector2(0.5f - dir.x * f, 0.5f + dir.y * f);
                v[i] = Vector3.Scale(p * radius, squash);
            }
            m.vertices = v;
            m.uv = uv;
            m.RecalculateBounds();
            m.name = "Head";
            return m;
        }

        // ---------------------------------------------------------------- helpers

        public static Mesh Scaled(Mesh m, Vector3 scale)
        {
            var v = m.vertices;
            var n = m.normals;
            Vector3 inv = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = Vector3.Scale(v[i], scale);
                n[i] = Vector3.Scale(n[i], inv).normalized;
            }
            m.vertices = v;
            m.normals = n;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Bakes several meshes with their transforms into one mesh.</summary>
        public static Mesh Merge(IList<Mesh> meshes, IList<Matrix4x4> transforms, string name)
        {
            var ci = new CombineInstance[meshes.Count];
            for (int i = 0; i < meshes.Count; i++)
                ci[i] = new CombineInstance { mesh = meshes[i], transform = transforms[i] };
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(ci, true, true);
            m.RecalculateBounds();
            return m;
        }

        static void AddQuad(List<int> tris, List<Vector3> v, int a, int b, int c, int d, Vector3 outward)
        {
            AddTri(tris, v, a, b, c, outward);
            AddTri(tris, v, a, c, d, outward);
        }

        /// <summary>Adds a triangle wound so it faces <paramref name="outward"/>.</summary>
        static void AddTri(List<int> tris, List<Vector3> v, int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, outward) < 0) (b, c) = (c, b);
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        static Mesh Build(string name, List<Vector3> verts, List<Vector3> normals, List<int> tris)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.EditorTools
{
    /// <summary>
    /// Draws cartoon faces into textures. Coordinates are UV (0..1, y up) on the
    /// projected head: the face's front is the centre, features stay within ~0.25.
    /// "Left" and "right" are as the viewer sees the face.
    /// </summary>
    public class FaceCanvas
    {
        readonly int size;
        readonly Color[] px;

        public FaceCanvas(int size, Color background)
        {
            this.size = size;
            px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = background;
        }

        public void Ellipse(Vector2 c, Vector2 r, Color col, float rotationDeg = 0)
        {
            float rad = rotationDeg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            float ext = Mathf.Max(r.x, r.y) + 2f / size;
            float minR = Mathf.Min(r.x, r.y);
            Fill(c, ext, p =>
            {
                Vector2 d = p - c;
                Vector2 q = new Vector2((d.x * cs + d.y * sn) / r.x, (-d.x * sn + d.y * cs) / r.y);
                float dist = (q.magnitude - 1f) * minR;
                return Mathf.Clamp01(0.5f - dist * size);
            }, col);
        }

        public void Disc(Vector2 c, float r, Color col) => Ellipse(c, new Vector2(r, r), col);

        /// <summary>A round-capped line through the points.</summary>
        public void Stroke(IList<Vector2> pts, float width, Color col)
        {
            Vector2 min = pts[0], max = pts[0];
            foreach (var p in pts)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 c = (min + max) * 0.5f;
            float ext = Mathf.Max(max.x - min.x, max.y - min.y) * 0.5f + width + 2f / size;
            float half = width * 0.5f;
            Fill(c, ext, p =>
            {
                float best = float.MaxValue;
                for (int i = 0; i < pts.Count - 1; i++) best = Mathf.Min(best, SegmentDistance(p, pts[i], pts[i + 1]));
                if (pts.Count == 1) best = (p - pts[0]).magnitude;
                return Mathf.Clamp01((half - best) * size + 0.5f);
            }, col);
        }

        /// <summary>A quadratic curve from a through control b to c.</summary>
        public void Curve(Vector2 a, Vector2 b, Vector2 c, float width, Color col, int steps = 16)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c);
            }
            Stroke(pts, width, col);
        }

        /// <summary>A filled shape bounded by a quadratic curve and the straight chord a–c.</summary>
        public void CurveFill(Vector2 a, Vector2 b, Vector2 c, Color col, int steps = 24)
        {
            var poly = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                poly.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c);
            }
            Polygon(poly, col);
        }

        public void Polygon(IList<Vector2> poly, Color col)
        {
            Vector2 min = poly[0], max = poly[0];
            foreach (var p in poly)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 c = (min + max) * 0.5f;
            float ext = Mathf.Max(max.x - min.x, max.y - min.y) * 0.5f + 2f / size;
            Fill(c, ext, p =>
            {
                bool inside = false;
                float best = float.MaxValue;
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                {
                    if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                        p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                        inside = !inside;
                    best = Mathf.Min(best, SegmentDistance(p, poly[j], poly[i]));
                }
                float signed = inside ? -best : best;
                return Mathf.Clamp01(0.5f - signed * size);
            }, col);
        }

        void Fill(Vector2 c, float ext, System.Func<Vector2, float> coverage, Color col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((c.x - ext) * size));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt((c.x + ext) * size));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((c.y - ext) * size));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt((c.y + ext) * size));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float a = coverage(new Vector2((x + 0.5f) / size, (y + 0.5f) / size)) * col.a;
                if (a <= 0) continue;
                int i = y * size + x;
                Color under = px[i];
                // Over a transparent background the colour is taken as-is; alpha builds up.
                float t = under.a > 0f ? a : 1f;
                px[i] = new Color(
                    Mathf.Lerp(under.r, col.r, t), Mathf.Lerp(under.g, col.g, t), Mathf.Lerp(under.b, col.b, t),
                    under.a + a * (1f - under.a));
            }
        }

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
            return (p - (a + ab * t)).magnitude;
        }

        public byte[] EncodePng()
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }
    }

    /// <summary>Who someone is: colours and the things that don't change with mood.</summary>
    public class FaceLook
    {
        public Color skin, ink = new Color32(0x3A, 0x2A, 0x22, 255), eyeWhite = Color.white;
        public Color iris = new Color32(0x4B, 0x34, 0x26, 255), blush = new Color32(0xF4, 0x9A, 0x94, 255);
        public Color lips = new Color32(0x9C, 0x3B, 0x3B, 255);
        public float eyeSpacing = 0.085f, eyeHeight = 0.545f;
        public Vector2 eyeSize = new Vector2(0.05f, 0.064f);
        public float pupilSize = 0.03f;
        public float mouthHeight = 0.425f, mouthWidth = 0.075f;
        public float blushStrength = 0.55f;
        public bool freckles, plaster, gapTooth, moustache, monocle, bigNose;
        public Color noseColor = new Color32(0xE8, 0x9A, 0x86, 255);
        public Color hairColor = new Color32(0x8A, 0x86, 0x80, 255);
    }

    public enum Mouth { Smile, Grin, Smirk, Oh, Flat, Frown, Wobble }

    /// <summary>How someone feels right now. Any mood works on any face.</summary>
    public class Mood
    {
        public string name;
        public float eyeOpen = 1f;            // 1 = wide, 0.5 = half lidded
        public float eyeScale = 1f;
        public Vector2 look = Vector2.zero;   // pupil offset, in eye radii
        public float pupilScale = 1f;
        public float browLift = 0f;           // in UV
        public float browTiltLeft, browTiltRight; // degrees, + = inner end down (cross)
        public Mouth mouth = Mouth.Smile;
        public float mouthSide = 0f;          // shifts the mouth sideways
        public bool sweat;

        public Mood(string name) => this.name = name;
    }

    public static class FacePainter
    {
        public static byte[] Paint(FaceLook f, Mood m, bool blink, int size = 512)
        {
            var c = new FaceCanvas(size, f.skin);
            float lw = 0.012f;

            if (f.blushStrength > 0)
            {
                Color b = f.blush;
                b.a = f.blushStrength;
                c.Ellipse(new Vector2(0.5f - f.eyeSpacing - 0.035f, f.eyeHeight - 0.09f), new Vector2(0.038f, 0.026f), b);
                c.Ellipse(new Vector2(0.5f + f.eyeSpacing + 0.035f, f.eyeHeight - 0.09f), new Vector2(0.038f, 0.026f), b);
            }
            if (f.freckles)
            {
                Color fr = new Color32(0xC9, 0x7B, 0x55, 200);
                foreach (var o in new[] { new Vector2(-0.02f, 0.006f), new Vector2(0.004f, -0.01f), new Vector2(0.024f, 0.004f) })
                {
                    c.Disc(new Vector2(0.5f - f.eyeSpacing - 0.03f, f.eyeHeight - 0.085f) + o, 0.0055f, fr);
                    c.Disc(new Vector2(0.5f + f.eyeSpacing + 0.03f, f.eyeHeight - 0.085f) + new Vector2(-o.x, o.y), 0.0055f, fr);
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 e = new Vector2(0.5f + side * f.eyeSpacing, f.eyeHeight);
                Vector2 er = f.eyeSize * m.eyeScale;
                float open = blink ? 0f : m.eyeOpen;
                if (open <= 0.08f)
                {
                    c.Curve(e + new Vector2(-er.x, 0.004f), e + new Vector2(0, -er.y * 0.55f), e + new Vector2(er.x, 0.004f), lw * 1.1f, f.ink);
                    continue;
                }
                c.Ellipse(e, er + Vector2.one * lw * 0.9f, f.ink);
                c.Ellipse(e, er, f.eyeWhite);
                Vector2 pupil = e + Vector2.Scale(m.look, er * 0.45f) - new Vector2(0, er.y * 0.08f);
                float ps = f.pupilSize * m.pupilScale * m.eyeScale;
                c.Disc(pupil, ps, f.iris);
                c.Disc(pupil, ps * 0.62f, f.ink);
                c.Disc(pupil + new Vector2(ps * 0.35f, ps * 0.4f), ps * 0.28f, Color.white);
                if (open < 0.98f)
                {
                    // Upper lid: skin that comes down over the eye, with a firm lash line.
                    float lidY = e.y + er.y * (2f * open - 1f);
                    c.Ellipse(new Vector2(e.x, lidY + er.y * 1.02f), new Vector2(er.x * 1.25f, er.y * 1.02f), f.skin);
                    c.Curve(new Vector2(e.x - er.x * 1.05f, lidY + er.y * 0.12f), new Vector2(e.x, lidY - er.y * 0.08f),
                        new Vector2(e.x + er.x * 1.05f, lidY + er.y * 0.12f), lw * 1.15f, f.ink);
                }
                if (f.monocle && side < 0)
                {
                    Color gold = new Color32(0xE2, 0xAE, 0x3C, 255);
                    var ring = new List<Vector2>();
                    for (int i = 0; i <= 40; i++)
                    {
                        float a = i / 40f * Mathf.PI * 2f;
                        ring.Add(e + new Vector2(Mathf.Cos(a) * er.x * 1.38f, Mathf.Sin(a) * er.y * 1.38f));
                    }
                    c.Stroke(ring, 0.011f, gold);
                    c.Curve(e + new Vector2(-er.x * 1.2f, -er.y * 1.1f), e + new Vector2(-er.x * 1.9f, -er.y * 3f),
                        e + new Vector2(-er.x * 1.3f, -er.y * 4.6f), 0.004f, gold);
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                float tilt = side < 0 ? m.browTiltLeft : m.browTiltRight;
                Vector2 bc = new Vector2(0.5f + side * f.eyeSpacing, f.eyeHeight + f.eyeSize.y * m.eyeScale + 0.03f + m.browLift);
                float half = f.eyeSize.x * 1.05f;
                float rad = tilt * Mathf.Deg2Rad;
                Vector2 inner = bc + new Vector2(-side * half, -Mathf.Tan(rad) * half);
                Vector2 outer = bc + new Vector2(side * half, Mathf.Tan(rad) * half);
                c.Curve(inner, bc + new Vector2(0, 0.012f), outer, 0.016f, f.moustache ? f.hairColor : f.ink);
            }

            if (f.bigNose)
                c.Ellipse(new Vector2(0.5f, f.eyeHeight - 0.075f), new Vector2(0.034f, 0.03f), f.noseColor);
            else
                c.Curve(new Vector2(0.493f, f.eyeHeight - 0.068f), new Vector2(0.5f, f.eyeHeight - 0.082f),
                    new Vector2(0.508f, f.eyeHeight - 0.07f), 0.008f, new Color(f.ink.r, f.ink.g, f.ink.b, 0.55f));

            PaintMouth(c, f, m);

            if (f.moustache)
            {
                float y = f.mouthHeight + 0.032f;
                foreach (float side in new[] { -1f, 1f })
                {
                    c.Ellipse(new Vector2(0.5f + side * 0.034f, y), new Vector2(0.04f, 0.017f), f.hairColor, side * -12f);
                    c.Curve(new Vector2(0.5f + side * 0.068f, y - 0.004f), new Vector2(0.5f + side * 0.095f, y - 0.01f),
                        new Vector2(0.5f + side * 0.09f, y + 0.018f), 0.011f, f.hairColor);
                }
            }
            if (f.plaster)
            {
                Vector2 pc = new Vector2(0.5f + f.eyeSpacing + 0.05f, f.eyeHeight - 0.115f);
                c.Ellipse(pc, new Vector2(0.034f, 0.013f), new Color32(0xE9, 0xC9, 0x9E, 255), 28f);
                c.Ellipse(pc, new Vector2(0.012f, 0.009f), new Color32(0xD8, 0xB0, 0x82, 255), 28f);
            }
            if (m.sweat)
            {
                Vector2 s = new Vector2(0.5f - f.eyeSpacing - 0.07f, f.eyeHeight + 0.06f);
                c.Ellipse(s, new Vector2(0.014f, 0.022f), new Color32(0x9F, 0xD6, 0xF2, 255));
                c.Disc(s + new Vector2(0.004f, 0.006f), 0.004f, Color.white);
            }
            return c.EncodePng();
        }

        static void PaintMouth(FaceCanvas c, FaceLook f, Mood m)
        {
            float w = f.mouthWidth;
            Vector2 mc = new Vector2(0.5f + m.mouthSide, f.mouthHeight);
            float lw = 0.012f;
            switch (m.mouth)
            {
                case Mouth.Smile:
                    c.Curve(mc + new Vector2(-w * 0.7f, 0.012f), mc + new Vector2(0, -0.03f), mc + new Vector2(w * 0.7f, 0.012f), lw, f.ink);
                    break;
                case Mouth.Grin:
                {
                    Vector2 a = mc + new Vector2(-w, 0.016f), b = mc + new Vector2(0, -0.075f), d = mc + new Vector2(w, 0.016f);
                    c.CurveFill(a, b, d, f.ink);
                    c.CurveFill(a + new Vector2(0.008f, -0.004f), b + new Vector2(0, 0.012f), d + new Vector2(-0.008f, -0.004f), f.lips);
                    c.Ellipse(mc + new Vector2(0, -0.03f), new Vector2(w * 0.5f, 0.012f), new Color32(0xE9, 0x7A, 0x7E, 255));
                    c.Polygon(new[] { a + new Vector2(0.012f, -0.006f), d + new Vector2(-0.012f, -0.006f), d + new Vector2(-0.02f, -0.024f), a + new Vector2(0.02f, -0.024f) }, Color.white);
                    if (f.gapTooth) c.Stroke(new[] { mc + new Vector2(0, 0.012f), mc + new Vector2(0, -0.016f) }, 0.006f, f.lips);
                    break;
                }
                case Mouth.Smirk:
                    c.Curve(mc + new Vector2(-w * 0.55f, -0.004f), mc + new Vector2(w * 0.1f, -0.014f), mc + new Vector2(w * 0.75f, 0.022f), lw, f.ink);
                    break;
                case Mouth.Oh:
                    c.Ellipse(mc + new Vector2(0, -0.012f), new Vector2(0.026f, 0.036f), f.ink);
                    c.Ellipse(mc + new Vector2(0, -0.014f), new Vector2(0.017f, 0.026f), f.lips);
                    break;
                case Mouth.Flat:
                    c.Stroke(new[] { mc + new Vector2(-w * 0.5f, 0), mc + new Vector2(w * 0.5f, -0.002f) }, lw, f.ink);
                    break;
                case Mouth.Frown:
                    c.Curve(mc + new Vector2(-w * 0.6f, -0.014f), mc + new Vector2(0, 0.022f), mc + new Vector2(w * 0.6f, -0.014f), lw, f.ink);
                    break;
                case Mouth.Wobble:
                {
                    var pts = new List<Vector2>();
                    for (int i = 0; i <= 20; i++)
                    {
                        float t = i / 20f;
                        pts.Add(mc + new Vector2((t - 0.5f) * w * 1.3f, Mathf.Sin(t * Mathf.PI * 4f) * 0.008f));
                    }
                    c.Stroke(pts, lw, f.ink);
                    break;
                }
            }
        }
    }
}

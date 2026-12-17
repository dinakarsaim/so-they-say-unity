using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoTheySay.StyleTest
{
    /// <summary>
    /// Plays the style test's one-minute loop: midday (Pip whispers, Juno colours in),
    /// evening (the paper warms, shade spreads), night (the page goes biro blue, torchlight on
    /// Pip) and dawn (the lie is coloured into the manor and comes true).
    /// Everything is a pure function of time, so any moment can be rendered.
    /// Keys: Space pause, 1-4 jump to a part, Left/Right turn the view, R restart,
    /// C drawn cards / 3D figures, V the camera behind Pip.
    /// </summary>
    [ExecuteAlways]
    public class StyleTestDirector : MonoBehaviour
    {
        public const float LoopLength = 64f;

        [Header("Time")]
        public float time;
        public bool playing = true;
        [Tooltip("Moment shown in the editor when not playing.")]
        public float previewTime = 14f;

        [Header("View")]
        public Camera cam;
        public Vector3 lookAt = new(0.1f, 2.4f, 2.0f);
        public float yaw;
        public float pitch = 7f;
        public float distance = 16.8f;
        public bool sway = true;

        [Header("Cast and props")]
        public Light sun;
        public NotebookCard pip, juno, crump, doodle, ghostSketch, ghostInk, sunCard, moonCard, skyPage;
        public NotebookCard capDay, capNight, capDawn;
        public Belief manor;
        public PenLine whisperArc, gaze;
        public Vector3 pipDay = new(-2.4f, 0, 2.2f);
        public Vector3 pipNight = new(-0.7f, 0, 3.0f);

        [Header("Cast style: drawn cards or simple 3D figures")]
        public bool figures;
        public GameObject cardCast, figureCast;
        public Transform pipFigure, junoFigure, crumpFigure;
        public Belief pipFigureBelief, junoFigureBelief, crumpFigureBelief;

        [Header("Camera behind Pip (the game's own view)")]
        public bool behindPip;
        public float behindYaw;
        public float behindDistance = 7.2f;

        [Header("Posed (for stills): fixed places and facings")]
        public bool posed;
        public Vector3 posedPip;
        public float posedPipFacing = 180, posedJunoFacing = 180, posedCrumpFacing = 180;

        [Header("Everything drawn (filled in by the builder)")]
        public NotebookCard[] allCards;
        public Belief[] allBeliefs;

        readonly List<Vector3> _arc = new();

        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Update()
        {
            if (!Application.isPlaying)
            {
                Evaluate(previewTime);
                return;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) playing = !playing;
                if (kb.rKey.wasPressedThisFrame) time = 0;
                if (kb.digit1Key.wasPressedThisFrame) time = 0;
                if (kb.digit2Key.wasPressedThisFrame) time = 17;
                if (kb.digit3Key.wasPressedThisFrame) time = 29;
                if (kb.digit4Key.wasPressedThisFrame) time = 44;
                if (kb.cKey.wasPressedThisFrame) figures = !figures;
                if (kb.vKey.wasPressedThisFrame) behindPip = !behindPip;
                float turn = (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
                if (behindPip) behindYaw = Mathf.Repeat(behindYaw + turn * 90f * Time.deltaTime + 180f, 360f) - 180f;
                else yaw = Mathf.Clamp(yaw + turn * 40f * Time.deltaTime, -50f, 50f);
            }
            if (playing) time = Mathf.Repeat(time + Time.deltaTime, LoopLength);
            Evaluate(time);
        }

        /// <summary>Puts the whole scene at moment <paramref name="t"/> of the loop.</summary>
        public void Evaluate(float t)
        {
            if (cam == null) return;
            if (cardCast != null && cardCast.activeSelf == figures) cardCast.SetActive(!figures);
            if (figureCast != null && figureCast.activeSelf != figures) figureCast.SetActive(figures);

            // Where Pip is, and which way everyone faces.
            Vector3 move = pipNight - pipDay;
            Vector3 pipPos = posed ? posedPip : Vector3.Lerp(pipDay, pipNight, S(30, 40, t) * (1 - S(43, 46, t)));
            Vector3 junoPos = juno != null ? juno.transform.position : Vector3.zero;
            Vector3 crumpPos = crump != null ? crump.transform.position : Vector3.zero;
            Vector3 look = CrumpLooksAt(t);
            float pipFacing = 165f;
            pipFacing = Mathf.LerpAngle(pipFacing, Yaw(junoPos - pipPos), S(1.5f, 2.2f, t) * (1 - S(5.5f, 6.5f, t)));
            pipFacing = Mathf.LerpAngle(pipFacing, Yaw(move), S(29.5f, 30.5f, t) * (1 - S(39.5f, 40.5f, t)));
            pipFacing = Mathf.LerpAngle(pipFacing, Yaw(crumpPos - pipNight), S(39.5f, 40.5f, t) * (1 - S(42.5f, 43.2f, t)));
            pipFacing = Mathf.LerpAngle(pipFacing, Yaw(-move), S(42.5f, 43.2f, t) * (1 - S(45.8f, 46.5f, t)));
            float junoFacing = Mathf.LerpAngle(180f, Yaw(pipPos - junoPos), S(2.5f, 3.2f, t) * (1 - S(8.5f, 9.5f, t)));
            float crumpFacing = Yaw(look - crumpPos);
            if (posed) { pipFacing = posedPipFacing; junoFacing = posedJunoFacing; crumpFacing = posedCrumpFacing; }
            if (pip != null) pip.facing = pipFacing;
            if (juno != null) juno.facing = junoFacing;
            if (crump != null) crump.facing = crumpFacing;
            if (pipFigure != null) pipFigure.SetPositionAndRotation(pipPos, Quaternion.Euler(0, pipFacing, 0));
            if (junoFigure != null) junoFigure.rotation = Quaternion.Euler(0, junoFacing, 0);
            if (crumpFigure != null) crumpFigure.rotation = Quaternion.Euler(0, crumpFacing, 0);

            if (behindPip)
            {
                Vector3 fwd = Quaternion.Euler(0, pipFacing, 0) * Vector3.forward;
                Vector3 at = pipPos + Vector3.up * 1.2f + fwd * 2f;
                cam.transform.position = at + Quaternion.Euler(13f, pipFacing + behindYaw, 0) * new Vector3(0, 0, -behindDistance);
                cam.transform.LookAt(at);
            }
            else
            {
                float sw = sway && Application.isPlaying ? Mathf.Sin(t * 0.22f) * 2.5f : 0f;
                cam.transform.position = lookAt + Quaternion.Euler(pitch, yaw + sw, 0) * new Vector3(0, 0, -distance);
                cam.transform.LookAt(lookAt);
            }

            float night = S(26, 29, t) - S(42, 45, t);
            float warm = S(17, 26, t) * (1 - S(42, 45, t));

            // The sun: high at midday, low and long by evening; a fresh low sun from the other side at dawn.
            if (sun != null)
            {
                float elev, az;
                if (t < 42) { float k = S(0, 26, t); elev = Mathf.Lerp(56, 16, k); az = Mathf.Lerp(28, 62, k); }
                else { float k = S(44, 60, t); elev = Mathf.Lerp(12, 34, k); az = Mathf.Lerp(-62, -36, k); }
                sun.transform.rotation = Quaternion.Euler(elev, az, 0);
            }

            // Pip sneaks out under cover of night, and is back behind the hedge by dawn.
            if (pip != null) { pip.transform.position = pipPos; pip.fill = 1; }

            Vector3 pipHead = pipPos + Vector3.up * 1.6f;
            Vector3 junoHead = juno != null ? juno.transform.position + Vector3.up * 1.95f : Vector3.zero;

            // Midday: the whisper hops from Pip's head to Juno's, and Juno colours in.
            float hop = S(2, 5, t);
            if (doodle != null)
            {
                Vector3 p = Arc(pipHead, junoHead, hop);
                if (hop >= 1) p = junoHead + Vector3.up * (0.06f * Mathf.Sin(t * 2.4f));
                doodle.transform.position = p;
                doodle.alpha = S(1.6f, 2.2f, t) * (1 - S(62.5f, 63.8f, t));
                doodle.transform.localScale = Vector3.one * (1 + 0.25f * Mathf.Sin(Mathf.PI * S(4.6f, 5.6f, t)));
            }
            if (whisperArc != null)
            {
                _arc.Clear();
                int n = Mathf.Max(2, Mathf.CeilToInt(24 * hop));
                for (int i = 0; i < n; i++) _arc.Add(Arc(pipHead, junoHead, hop * i / (n - 1f)));
                whisperArc.alpha = S(2, 2.3f, t) * (1 - S(9, 12, t));
                whisperArc.SetPoints(_arc);
            }
            if (juno != null) juno.fill = 0.86f * S(5, 11, t) * (1 - S(62.5f, 63.8f, t));
            if (crump != null) crump.fill = 0.13f * S(9, 15, t) * (1 - S(62.5f, 63.8f, t));
            SetLevel(pipFigureBelief, 1);
            SetLevel(junoFigureBelief, juno != null ? juno.fill : 0);
            SetLevel(crumpFigureBelief, crump != null ? crump.fill : 0);

            // The lie's subject starts colouring in; at dawn it is coloured in fully and comes true.
            if (manor != null)
            {
                manor.level = (0.3f * S(9, 15, t) + 0.7f * S(46, 52, t)) * (1 - S(62.5f, 63.8f, t));
                manor.Apply();
            }
            if (ghostSketch != null) ghostSketch.alpha = S(11, 14, t) * (1 - S(47, 49.5f, t));
            if (ghostInk != null)
            {
                ghostInk.alpha = S(46.5f, 49.5f, t) * (1 - S(62.5f, 63.8f, t));
                ghostInk.transform.localScale = Vector3.one * (1 + 0.14f * Mathf.Sin(Mathf.PI * S(49, 51, t)));
            }

            // A grown-up's look: dashed red pen, sweeping.
            if (gaze != null && crump != null)
            {
                Vector3 eye = crumpPos + Vector3.up * 1.82f + Quaternion.Euler(0, crumpFacing, 0) * Vector3.forward * 0.3f;
                Vector3 at = posed ? eye + Quaternion.Euler(0, crumpFacing, 0) * new Vector3(0, -1.0f, 3.5f) : look;
                gaze.SetPoints(new[] { eye, Vector3.Lerp(eye, at, 0.92f) });
            }

            // Sky: a page that stays behind the village whichever way you look. The sun sinks, the moon comes out.
            Vector3 f = cam.transform.forward; f.y = 0; f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            Vector3 skyBase = new Vector3(cam.transform.position.x, 0, cam.transform.position.z) + f * 48f;
            Quaternion skyRot = Quaternion.LookRotation(f);
            if (skyPage != null) { skyPage.transform.SetPositionAndRotation(skyBase + Vector3.down * 6f, skyRot); }
            if (sunCard != null)
            {
                sunCard.alpha = (1 - S(25, 28, t)) + S(43, 46, t);
                // Drawn on the side the light really comes from: front-left by day, right at dawn.
                float y = t < 42 ? Mathf.Lerp(5.4f, 1.6f, S(0, 26, t)) : Mathf.Lerp(1.6f, 5.0f, S(44, 60, t));
                float x = t < 42 ? Mathf.Lerp(-16f, -19.5f, S(0, 26, t)) : Mathf.Lerp(3.0f, 6.5f, S(44, 60, t));
                sunCard.transform.SetPositionAndRotation(skyBase + r * x + Vector3.up * y - f * 0.5f, skyRot);
            }
            if (moonCard != null)
            {
                moonCard.alpha = S(26, 29, t) - S(42, 45, t);
                moonCard.transform.SetPositionAndRotation(skyBase + r * 4.5f + Vector3.up * 4.6f - f * 0.5f, skyRot);
            }

            // Captions: Pip's notebook headings.
            PlaceCaption(capDay, (1 - S(25, 27, t)) * S(-1, 0.3f, t));
            PlaceCaption(capNight, S(27, 29, t) - S(42, 44, t));
            PlaceCaption(capDawn, S(47, 49, t) * (1 - S(62.5f, 63.8f, t)));

            float step = Mathf.Floor(t * 8f) / 8f;
            foreach (var c in new[] { pip, juno, crump, doodle, ghostSketch, ghostInk, sunCard, moonCard, skyPage, capDay, capNight, capDawn })
                if (c != null) c.Apply(t, cam);
            if (allCards != null) foreach (var c in allCards) if (c != null) c.Apply(t, cam);
            if (allBeliefs != null) foreach (var b in allBeliefs) if (b != null && b != manor) b.Apply();
            gaze?.Apply();

            // The torch: about 1.65 m around Pip from afar, a little tighter up close.
            Vector3 pipMid = pipPos + Vector3.up * 0.75f;
            Vector3 vp = cam.WorldToViewportPoint(pipMid);
            float camDist = Vector3.Distance(cam.transform.position, pipMid);
            float worldR = Mathf.Lerp(1.15f, 1.65f, Mathf.InverseLerp(6f, 16f, camDist));
            float radius = Mathf.Clamp(worldR / (2f * camDist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)), 0.08f, 0.3f);
            NotebookGlobals.Set(night, warm, new Vector2(vp.x, vp.y), radius, cam.aspect, step);
        }

        /// <summary>
        /// Where Crump is looking. By day he keeps an eye on the lane; at night he turns to stare at
        /// his manor (Pip's chance to sneak), then looks back over the lane just as Pip arrives.
        /// </summary>
        Vector3 CrumpLooksAt(float t)
        {
            float sweep = 0.5f + 0.5f * Mathf.Sin(t * 0.55f);
            Vector3 lane = new(Mathf.Lerp(-1.0f, 1.0f, sweep), 0.8f, Mathf.Lerp(0.4f, 1.0f, sweep));
            Vector3 manorDoor = new(5.0f, 1.4f, 1.2f);
            return Vector3.Lerp(lane, manorDoor, S(29, 31, t) * (1 - S(37, 38.5f, t)));
        }

        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        static void SetLevel(Belief b, float level)
        {
            if (b == null) return;
            b.level = level;
            b.Apply();
        }

        static Vector3 Arc(Vector3 a, Vector3 b, float k)
        {
            Vector3 p = Vector3.Lerp(a, b, k);
            p.y += Mathf.Sin(Mathf.PI * k) * 1.1f;
            return p;
        }

        void PlaceCaption(NotebookCard card, float a)
        {
            if (card == null) return;
            card.alpha = Mathf.Clamp01(a);
            const float d = 3f, h = 0.075f;
            float halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfW = halfH * cam.aspect;
            float height = h * 2 * halfH;
            float width = height * (1300f / 120f);
            var t = card.transform;
            t.SetParent(cam.transform, false);
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(width, height, 1);
            t.localPosition = new Vector3(-halfW + 0.05f * halfH + width * 0.5f, halfH - 0.06f * halfH - height, d);
        }

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            GUI.Label(new Rect(12, Screen.height - 28, 1200, 24),
                "Space pause   1 midday   2 evening   3 night   4 dawn   ←/→ turn the view   R restart   C cards / 3D figures   V camera behind Pip");
        }
    }
}

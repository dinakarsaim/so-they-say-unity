using UnityEngine;

namespace SoTheySay.StyleTest
{
    /// <summary>
    /// A flat drawn card standing in the 3D village (a character, a doodle, the sun).
    /// The root sits at the card's feet; a child quad carries the drawing. It turns to face
    /// the camera, cycles a few hand-traced frames for line boil, and can be coloured in.
    /// </summary>
    [ExecuteAlways]
    public class NotebookCard : MonoBehaviour
    {
        public Texture2D[] frames;
        public Texture2D mask;
        public Color fillColor = new(0.91f, 0.27f, 0.49f);
        [Range(0, 1)] public float fill;
        [Range(0, 1)] public float alpha = 1;
        [Range(0, 1)] public float nightAffected = 1;
        public bool billboard = true;
        public float boilFps = 8;
        public MeshRenderer quad;

        [Header("Turning (characters)")]
        [Tooltip("Pick the front, side or back drawing from where the camera is.")]
        public bool directional;
        [Tooltip("World yaw the character looks toward. 180 = towards the default camera.")]
        public float facing = 180;
        public Texture2D[] sideFrames, backFrames;
        public Texture2D sideMask, backMask;

        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int MaskTex = Shader.PropertyToID("_MaskTex");
        static readonly int FillColor = Shader.PropertyToID("_FillColor");
        static readonly int Fill = Shader.PropertyToID("_Fill");
        static readonly int Alpha = Shader.PropertyToID("_Alpha");
        static readonly int Night = Shader.PropertyToID("_Night");
        MaterialPropertyBlock _mpb;

        /// <summary>Faces the camera and pushes this card's look to its quad.</summary>
        public void Apply(float time, Camera cam)
        {
            if (quad == null) return;
            if (billboard && cam != null)
            {
                Vector3 d = transform.position - cam.transform.position;
                d.y = 0;
                if (d.sqrMagnitude > 1e-4) transform.rotation = Quaternion.LookRotation(d);
            }
            // Which drawing: front, back, or the side view (drawn facing right, mirrored for left).
            Texture2D[] set = frames;
            Texture2D m = mask;
            float flip = 1;
            if (directional && cam != null)
            {
                Vector3 toCam = cam.transform.position - transform.position;
                toCam.y = 0;
                Vector3 fwd = Quaternion.Euler(0, facing, 0) * Vector3.forward;
                float a = Vector3.SignedAngle(fwd, toCam, Vector3.up);
                float abs = Mathf.Abs(a);
                if (abs > 130 && backFrames != null && backFrames.Length > 0) { set = backFrames; m = backMask; }
                else if (abs > 50 && sideFrames != null && sideFrames.Length > 0) { set = sideFrames; m = sideMask; flip = a > 0 ? 1 : -1; }
            }
            var sc = quad.transform.localScale;
            if (Mathf.Sign(sc.x) != flip) { sc.x = Mathf.Abs(sc.x) * flip; quad.transform.localScale = sc; }

            _mpb ??= new MaterialPropertyBlock();
            quad.GetPropertyBlock(_mpb);
            if (set != null && set.Length > 0)
            {
                int f = Mathf.Abs(Mathf.FloorToInt(time * boilFps)) % set.Length;
                if (set[f] != null) _mpb.SetTexture(MainTex, set[f]);
            }
            _mpb.SetTexture(MaskTex, m != null ? m : Texture2D.blackTexture);
            _mpb.SetColor(FillColor, fillColor);
            _mpb.SetFloat(Fill, fill);
            _mpb.SetFloat(Alpha, alpha);
            _mpb.SetFloat(Night, nightAffected);
            quad.SetPropertyBlock(_mpb);
            quad.enabled = alpha > 0.002f;
        }

        void OnValidate() => Apply(0, Camera.main);
        void OnEnable() => Apply(0, Camera.main);
    }
}

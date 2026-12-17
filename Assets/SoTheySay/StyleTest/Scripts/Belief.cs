using UnityEngine;

namespace SoTheySay.StyleTest
{
    /// <summary>
    /// Colours a 3D thing (a house, a door) in crayon from the ground up. 0 = plain ink,
    /// 1 = fully coloured in. Covers every renderer under this object as one shape.
    /// </summary>
    [ExecuteAlways]
    public class Belief : MonoBehaviour
    {
        public Color crayon = new(0.91f, 0.27f, 0.49f);
        [Range(0, 1)] public float level;

        static readonly int FillColor = Shader.PropertyToID("_FillColor");
        static readonly int Fill = Shader.PropertyToID("_Fill");
        static readonly int FillBottom = Shader.PropertyToID("_FillBottom");
        static readonly int FillTop = Shader.PropertyToID("_FillTop");
        MaterialPropertyBlock _mpb;
        MeshRenderer[] _renderers;

        public void Apply()
        {
            if (_renderers == null || _renderers.Length == 0) _renderers = GetComponentsInChildren<MeshRenderer>();
            if (_renderers.Length == 0) return;
            Bounds b = _renderers[0].bounds;
            foreach (var r in _renderers) b.Encapsulate(r.bounds);
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in _renderers)
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(FillColor, crayon);
                _mpb.SetFloat(Fill, level);
                _mpb.SetFloat(FillBottom, b.min.y);
                _mpb.SetFloat(FillTop, b.max.y);
                r.SetPropertyBlock(_mpb);
            }
        }

        void OnEnable() { _renderers = null; Apply(); }
        void OnValidate() => Apply();
    }
}

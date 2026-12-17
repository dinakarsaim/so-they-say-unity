using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.StyleTest
{
    /// <summary>A pen stroke drawn into the world (LineRenderer), optionally dashed and fading.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class PenLine : MonoBehaviour
    {
        public float dashLength; // metres per dash+gap; 0 = solid
        [Range(0, 1)] public float alpha = 1;

        static readonly int Dashes = Shader.PropertyToID("_Dashes");
        static readonly int Alpha = Shader.PropertyToID("_Alpha");
        LineRenderer _line;
        MaterialPropertyBlock _mpb;

        public LineRenderer Line => _line != null ? _line : (_line = GetComponent<LineRenderer>());

        public void SetPoints(IList<Vector3> points)
        {
            Line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) Line.SetPosition(i, points[i]);
            Apply();
        }

        public void Apply()
        {
            float len = 0;
            for (int i = 1; i < Line.positionCount; i++) len += Vector3.Distance(Line.GetPosition(i - 1), Line.GetPosition(i));
            _mpb ??= new MaterialPropertyBlock();
            Line.GetPropertyBlock(_mpb);
            _mpb.SetFloat(Dashes, dashLength > 0 ? Mathf.Max(1, Mathf.Round(len / dashLength)) : 0);
            _mpb.SetFloat(Alpha, alpha);
            Line.SetPropertyBlock(_mpb);
            Line.enabled = alpha > 0.002f && Line.positionCount > 1;
        }
    }
}

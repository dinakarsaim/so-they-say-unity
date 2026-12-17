using UnityEngine;

namespace SoTheySay.StyleTest
{
    /// <summary>The page-wide values every notebook shader reads: night, warmth, Pip's torchlight.</summary>
    public static class NotebookGlobals
    {
        public static readonly Color NightPaper = new Color32(0x24, 0x34, 0x6E, 0xFF);
        public static readonly Color NightInk = new Color32(0xB4, 0xC5, 0xF0, 0xFF);
        public static readonly Color WarmPaper = new Color32(0xFF, 0xE6, 0xC2, 0xFF);

        static readonly int Night = Shader.PropertyToID("_NB_Night");
        static readonly int Torch = Shader.PropertyToID("_NB_Torch");
        static readonly int Warm = Shader.PropertyToID("_NB_Warm");
        static readonly int Time = Shader.PropertyToID("_NB_Time");
        static readonly int NightPaperId = Shader.PropertyToID("_NB_NightPaper");
        static readonly int NightInkId = Shader.PropertyToID("_NB_NightInk");
        static readonly int WarmPaperId = Shader.PropertyToID("_NB_WarmPaper");

        public static void Set(float night, float warm, Vector2 torchScreen, float torchRadius, float aspect, float steppedTime)
        {
            Shader.SetGlobalFloat(Night, night);
            Shader.SetGlobalFloat(Warm, warm);
            Shader.SetGlobalVector(Torch, new Vector4(torchScreen.x, torchScreen.y, torchRadius, aspect));
            Shader.SetGlobalFloat(Time, steppedTime);
            // Global colours are not converted to linear for us (checked in a capture), so convert here.
            Shader.SetGlobalColor(NightPaperId, NightPaper.linear);
            Shader.SetGlobalColor(NightInkId, NightInk.linear);
            // Warm paper as a linear multiplier relative to the day paper (F7F1E3).
            Color paper = new Color32(0xF7, 0xF1, 0xE3, 0xFF);
            Color w = WarmPaper.linear, p = paper.linear;
            Shader.SetGlobalVector(WarmPaperId, new Vector4(w.r / p.r, w.g / p.g, w.b / p.b, 1));
        }
    }
}

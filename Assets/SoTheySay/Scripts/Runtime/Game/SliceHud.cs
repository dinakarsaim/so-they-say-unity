using System.Collections.Generic;
using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// The blockout HUD, drawn with IMGUI: the time of day, Pip's notebook of unlocked lies,
    /// the interact prompt, the whisper / plant menu, pop-up toasts, the night fade and the dawn
    /// cards. Wordless apart from button glyphs. To be replaced by the real UI in the art pass.
    /// </summary>
    public class SliceHud : MonoBehaviour
    {
        public GossipDirector director;
        public PipInteractor interactor;

        struct ToastItem { public string icon, key; public float born; }
        readonly List<ToastItem> toasts = new();
        GUIStyle glyph, big;
        Texture2D white;

        void OnEnable()
        {
            if (director != null) director.Toast += OnToast;
        }

        void OnDisable()
        {
            if (director != null) director.Toast -= OnToast;
        }

        void OnToast(string icon, string key)
        {
            toasts.Add(new ToastItem { icon = icon, key = key, born = Time.unscaledTime });
            if (toasts.Count > 3) toasts.RemoveAt(0);
        }

        DoodleLibrary D => director != null ? director.doodles : null;

        void OnGUI()
        {
            if (director == null || D == null) return;
            float s = Screen.height / 900f;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            glyph ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            glyph.fontSize = Mathf.RoundToInt(20 * s);
            big.fontSize = Mathf.RoundToInt(44 * s);

            if (!director.InDawn)
            {
                DrawClock(s);
                DrawNotebook(s);
                DrawPrompt(s);
                DrawMenu(s);
            }
            DrawToasts(s);
            DrawDawn(s);
        }

        // ------------------------------------------------------------------ pieces

        void DrawClock(float s)
        {
            var r = new Rect(24 * s, 20 * s, 84 * s, 84 * s);
            Tex(r, D.Icon("clock" + Mathf.Clamp(director.Block, 0, 3)));
            float t = Mathf.Clamp01(director.DayTime / director.dayLength);
            var bar = new Rect(r.xMax + 10 * s, r.center.y - 7 * s, 220 * s, 14 * s);
            Fill(bar, new Color(0.23f, 0.16f, 0.13f, 0.55f));
            Fill(new Rect(bar.x, bar.y, bar.width * t, bar.height), new Color(0.98f, 0.82f, 0.36f));
            for (int i = 1; i < 4; i++) Fill(new Rect(bar.x + bar.width * i / 4f - 1, bar.y, 2 * s, bar.height), new Color(0.23f, 0.16f, 0.13f, 0.8f));
            GUI.Label(new Rect(bar.x, bar.yMax + 2 * s, 220 * s, 26 * s), "Day " + director.Day, glyph);
            if (director.TimeFlying) Tex(new Rect(bar.xMax + 8 * s, r.center.y - 20 * s, 40 * s, 40 * s), D.Icon("wait"));
            else Tex(new Rect(bar.xMax + 8 * s, r.center.y - 14 * s, 28 * s, 28 * s), D.Icon("wait"), 0.45f, PipInput.UsingGamepad ? "Y" : "T");
        }

        void DrawNotebook(float s)
        {
            var list = director.Unlocked;
            float size = 70 * s, gap = 8 * s;
            float x = Screen.width - 24 * s - size;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var (p, b) = director.Pictures(list[i]);
                Card(new Rect(x, 20 * s, size, size), p, b, director.Sim.IsTrue(list[i]) ? 0.45f : 1f);
                x -= size + gap;
            }
        }

        void DrawPrompt(float s)
        {
            if (interactor == null || interactor.MenuMode != PipInteractor.Mode.None || interactor.PromptIcon == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(interactor.PromptPosition + Vector3.up * 0.4f);
            if (sp.z < 0) return;
            float size = 58 * s;
            var r = new Rect(sp.x - size / 2, Screen.height - sp.y - size, size, size);
            Fill(Pad(r, 6 * s), new Color(1f, 0.97f, 0.9f, 0.9f));
            Tex(r, D.Icon(interactor.PromptIcon));
            Key(new Rect(r.xMax - 10 * s, r.yMax - 18 * s, 28 * s, 28 * s), PipInput.UsingGamepad ? "X" : "E");
        }

        void DrawMenu(float s)
        {
            if (interactor == null || interactor.MenuMode == PipInteractor.Mode.None) return;
            var list = interactor.Choices;
            float size = 120 * s, gap = 18 * s;
            float total = list.Count * size + (list.Count - 1) * gap;
            float x = (Screen.width - total) / 2f, y = Screen.height - size - 70 * s;
            Fill(new Rect(x - 30 * s, y - 30 * s, total + 60 * s, size + 80 * s), new Color(0.23f, 0.16f, 0.13f, 0.55f));
            Tex(new Rect(x - 28 * s, y - 64 * s, 56 * s, 56 * s), D.Icon(interactor.MenuMode == PipInteractor.Mode.Whisper ? "whisper" : "plant"));
            for (int i = 0; i < list.Count; i++)
            {
                bool sel = i == interactor.Selected;
                var r = new Rect(x + i * (size + gap), y - (sel ? 14 * s : 0), size, size);
                if (sel) Fill(Pad(r, 7 * s), new Color(1f, 0.85f, 0.3f));
                var (p, b) = director.Pictures(list[i]);
                Card(r, p, b, director.Sim.IsTrue(list[i]) ? 0.45f : 1f);
            }
            bool pad = PipInput.UsingGamepad;
            var hint = new Rect(x, y + size + 12 * s, total, 30 * s);
            string act = interactor.MenuMode == PipInteractor.Mode.Whisper ? (pad ? "A" : "E") : (pad ? "hold X" : "hold E");
            GUI.Label(hint, (pad ? "◀ ▶" : "A / D") + "      " + act + "      " + (pad ? "B" : "Q") + " ✕", glyph);
            if (interactor.MenuMode == PipInteractor.Mode.Plant && interactor.PlantProgress > 0f)
            {
                var bar = new Rect(x, y - 44 * s, total, 12 * s);
                Fill(bar, new Color(0.23f, 0.16f, 0.13f, 0.7f));
                Fill(new Rect(bar.x, bar.y, bar.width * interactor.PlantProgress, bar.height), new Color(0.85f, 0.27f, 0.23f));
            }
        }

        void DrawToasts(float s)
        {
            float y = 130 * s;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - toasts[i].born;
                if (age > 2.6f) { toasts.RemoveAt(i); continue; }
            }
            foreach (var t in toasts)
            {
                float age = Time.unscaledTime - t.born;
                float a = Mathf.Clamp01(Mathf.Min(age * 6f, (2.6f - age) * 3f));
                float pop = 1f + Mathf.Max(0f, 0.25f - age) * 1.6f;
                float size = 76 * s * pop;
                float shake = t.icon == "refuse" || t.icon == "caught" ? Mathf.Sin(age * 50f) * Mathf.Max(0f, 0.5f - age) * 16f * s : 0f;
                float x = Screen.width / 2f - size + shake;
                Tex(new Rect(x, y, size, size), D.Icon(t.icon), a);
                if (t.key != null)
                {
                    var (p, b) = director.Pictures(t.key);
                    Card(new Rect(x + size + 8 * s, y, size, size), p, b, a);
                }
                y += 90 * s;
            }
        }

        void DrawDawn(float s)
        {
            if (director.Fade > 0f) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.09f, 0.08f, 0.16f, director.Fade));
            string show = director.Showcase;
            if (!string.IsNullOrEmpty(show) && director.Fade < 0.5f)
            {
                float size = 190 * s;
                var r = new Rect(Screen.width / 2f - size / 2f, 40 * s, size, size);
                Tex(new Rect(r.x - 90 * s, r.y + 40 * s, 80 * s, 80 * s), D.Icon("dawn"));
                if (show.StartsWith("left:"))
                {
                    Tex(r, D.Icon("left"));
                    Tex(new Rect(r.xMax - 70 * s, r.yMax - 70 * s, 90 * s, 90 * s), D.Subject(show.Substring(5)));
                }
                else
                {
                    var (p, b) = director.Pictures(show);
                    Card(r, p, b, 1f);
                }
            }
            if (director.Won && !director.InDawn)
            {
                float size = 220 * s;
                var r = new Rect(Screen.width / 2f - size / 2f, Screen.height / 2f - size / 2f - 40 * s, size, size);
                Fill(Pad(r, 30 * s), new Color(1f, 0.97f, 0.9f, 0.92f));
                Tex(r, D.Icon("saved"));
                GUI.Label(new Rect(0, r.yMax + 20 * s, Screen.width, 60 * s), "★ ★ ★", big);
            }
        }

        // ------------------------------------------------------------------ drawing

        void Card(Rect r, Texture2D picture, Texture2D badge, float alpha)
        {
            Tex(r, picture, alpha);
            if (badge != null) Tex(new Rect(r.xMax - r.width * 0.42f, r.yMax - r.height * 0.42f, r.width * 0.46f, r.height * 0.46f), badge, alpha);
        }

        void Tex(Rect r, Texture2D tex, float alpha = 1f, string label = null)
        {
            if (tex == null) return;
            Color c = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
            GUI.color = c;
            if (label != null) Key(new Rect(r.xMax - 4, r.yMax - 14, 26, 26), label);
        }

        void Key(Rect r, string label)
        {
            Fill(r, new Color(0.23f, 0.16f, 0.13f, 0.9f));
            Color c = GUI.contentColor;
            GUI.contentColor = Color.white;
            GUI.Label(r, label, glyph);
            GUI.contentColor = c;
        }

        void Fill(Rect r, Color col)
        {
            Color c = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, white);
            GUI.color = c;
        }

        static Rect Pad(Rect r, float by) => new(r.x - by, r.y - by, r.width + by * 2, r.height + by * 2);
    }
}

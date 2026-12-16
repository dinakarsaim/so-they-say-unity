using System.Collections.Generic;
using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// The blockout HUD, drawn with IMGUI: the time of day, Crump's reasons to stay, Pip's
    /// notebook of unlocked lies, the interact prompt, the whisper / plant menu, pop-up toasts,
    /// first-time captions, the night fade and the dawn cards. Mostly wordless: a lie carries a
    /// word label until it has been used twice, and each new thing gets one line in Pip's voice
    /// the first time (docs/MAP-SLICE.md section 10). To be replaced by the real UI in the art pass.
    /// </summary>
    public class SliceHud : MonoBehaviour
    {
        public GossipDirector director;
        public PipInteractor interactor;

        struct ToastItem { public string icon, key; public float born; }
        readonly List<ToastItem> toasts = new();
        readonly Queue<string> captions = new();
        string caption;
        float captionBorn;
        GUIStyle glyph, big, words, handwriting;

        /// <summary>What Pip thinks the first time each thing turns up.</summary>
        public static readonly Dictionary<string, string> CaptionText = new()
        {
            ["start"] = "Crump wants Nana's bakery. Not if I can help it!",
            ["listen"] = "If I hide close by, I can hear what they say...",
            ["eye"] = "If I watch Crump for a bit, I might learn something.",
            ["pickup"] = "Ooh, that could be useful.",
            ["whisper"] = "I could tell them something... if I knew anything juicy.",
            ["plant"] = "I could pin a poster up here... when nobody's looking.",
            ["private"] = "Crump's garden! Mustn't let him see me.",
            ["goal"] = "Crump stays for his rent, his posh name and his manor. Spoil two, and he's gone!",
            ["caught"] = "Oops. Nana's going to hear about this...",
            ["shoo"] = "Yikes! Better find another way in.",
        };

        /// <summary>The word under a lie's doodle, until Pip has used it twice.</summary>
        public static readonly Dictionary<string, string> ClaimWords = new()
        {
            ["haunted"] = "HAUNTED", ["sinking"] = "SINKING", ["blessed"] = "BLESSED", ["cursed"] = "CURSED",
            ["hat_cursed"] = "CURSED HAT", ["moustache_wig"] = "FAKE MOUSTACHE", ["fairy_gold"] = "FAIRY GOLD",
            ["lucky"] = "LUCKY", ["in_love"] = "IN LOVE", ["fibber"] = "FIBBER",
        };
        Texture2D white;

        void OnEnable()
        {
            if (director != null)
            {
                director.Toast += OnToast;
                director.Caption += OnCaption;
            }
        }

        void OnDisable()
        {
            if (director != null)
            {
                director.Toast -= OnToast;
                director.Caption -= OnCaption;
            }
        }

        void OnCaption(string id)
        {
            if (CaptionText.ContainsKey(id)) captions.Enqueue(id);
        }

        void OnToast(string icon, string key)
        {
            toasts.Add(new ToastItem { icon = icon, key = key, born = Time.unscaledTime });
            if (toasts.Count > 3) toasts.RemoveAt(0);
            if ((icon == "caught" || icon == "shoo") && director != null) director.FirstTime(icon);
        }

        DoodleLibrary D => director != null ? director.doodles : null;

        void OnGUI()
        {
            if (director == null || D == null) return;
            float s = Screen.height / 900f;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            glyph ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            words ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            handwriting ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, wordWrap = true };
            glyph.fontSize = Mathf.RoundToInt(20 * s);
            big.fontSize = Mathf.RoundToInt(44 * s);
            words.fontSize = Mathf.RoundToInt(13 * s);
            handwriting.fontSize = Mathf.RoundToInt(24 * s);

            if (!director.InDawn)
            {
                DrawClock(s);
                DrawReasons(s);
                DrawNotebook(s);
                DrawPrompt(s);
                DrawMenu(s);
            }
            DrawToasts(s);
            DrawCaption(s);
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
                var r = new Rect(x, 20 * s, size, size);
                Card(r, p, b, director.Sim.IsTrue(list[i]) ? 0.45f : 1f);
                Label(r, list[i], s);
                x -= size + gap;
            }
        }

        /// <summary>Crump's three reasons to stay (coins, top hat, house), each with the lies that
        /// break it underneath: found ones in full, the rest as grey shapes. A tick when broken.</summary>
        void DrawReasons(float s)
        {
            if (!director.GoalKnown || !director.Sim.Village.Reasons.TryGetValue("crump", out var defs)) return;
            var states = director.Sim.ReasonsOf("crump");
            float size = 62 * s, small = 30 * s, gap = 22 * s;
            float x = 24 * s, y = 132 * s;
            Fill(new Rect(x - 10 * s, y - 10 * s, defs.Count * (size + gap) - gap + 20 * s, size + small + 34 * s), new Color(1f, 0.97f, 0.9f, 0.8f));
            for (int i = 0; i < defs.Count; i++)
            {
                var r = new Rect(x + i * (size + gap), y, size, size);
                bool broken = states.Exists(st => st.Id == defs[i].Id && st.Broken);
                Tex(r, D.Icon("reason_" + defs[i].Id), broken ? 0.4f : 1f);
                if (broken) Tex(new Rect(r.xMax - 30 * s, r.y - 6 * s, 36 * s, 36 * s), D.Icon("already"));
                var keys = defs[i].BrokenBy;
                float sx = r.center.x - (keys.Length * (small + 3 * s)) / 2f;
                for (int k = 0; k < keys.Length; k++)
                {
                    var (p, b) = director.Pictures(keys[k]);
                    bool found = director.Unlocked.Contains(keys[k]) || director.Sim.IsTrue(keys[k]);
                    Card(new Rect(sx + k * (small + 3 * s), r.yMax + 6 * s, small, small), p, null, found ? 1f : 0.18f);
                }
            }
        }

        /// <summary>The lie's name in words under its card, until it's been used twice.</summary>
        void Label(Rect card, string key, float s)
        {
            director.Uses.TryGetValue(key, out int used);
            if (used >= 2) return;
            string claim = key.Substring(key.IndexOf(':') + 1);
            if (!ClaimWords.TryGetValue(claim, out string w)) return;
            var r = new Rect(card.x - 20 * s, card.yMax + 1 * s, card.width + 40 * s, 18 * s);
            Fill(new Rect(r.center.x - w.Length * 4.4f * s - 4 * s, r.y, w.Length * 8.8f * s + 8 * s, r.height), new Color(0.23f, 0.16f, 0.13f, 0.75f));
            Color c = GUI.contentColor;
            GUI.contentColor = Color.white;
            GUI.Label(r, w, words);
            GUI.contentColor = c;
        }

        void DrawCaption(float s)
        {
            if (caption == null && captions.Count > 0)
            {
                caption = captions.Dequeue();
                captionBorn = Time.unscaledTime;
            }
            if (caption == null) return;
            float age = Time.unscaledTime - captionBorn;
            const float life = 4.5f;
            if (age > life) { caption = null; return; }
            float a = Mathf.Clamp01(Mathf.Min(age * 4f, (life - age) * 2f));
            var r = new Rect(Screen.width / 2f - 360 * s, Screen.height - 190 * s, 720 * s, 64 * s);
            Fill(r, new Color(0.99f, 0.96f, 0.88f, 0.92f * a));
            Tex(new Rect(r.x + 10 * s, r.y + 8 * s, 48 * s, 48 * s), D.Subject("pip"), a);
            Color c = GUI.contentColor;
            GUI.contentColor = new Color(0.23f, 0.16f, 0.13f, a);
            GUI.Label(new Rect(r.x + 64 * s, r.y, r.width - 74 * s, r.height), CaptionText[caption], handwriting);
            GUI.contentColor = c;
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
                Label(r, list[i], s);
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

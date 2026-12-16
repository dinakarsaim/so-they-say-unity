using System.Collections.Generic;
using SoTheySay.Characters;
using SoTheySay.Gossip;
using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// Pip's hands and mouth: the one interact button does whatever's in reach. Next to a
    /// villager it opens the whisper menu (Pip's notebook of unlocked lies); at a noticeboard it
    /// opens the same menu to plant a poster (hold to pin it up, unseen); next to a found thing it
    /// picks it up.
    /// </summary>
    public class PipInteractor : MonoBehaviour
    {
        public GossipDirector director;
        public PipController controller;
        public FaceSwitcher face;
        public float whisperReach = 1.5f;
        public float spotReach = 1.6f;
        public float pickupReach = 1.4f;
        public float plantSeconds = 1.4f;

        public enum Mode { None, Whisper, Plant }

        /// <summary>What the interact button would do now (for the HUD prompt).</summary>
        public string PromptIcon { get; private set; }
        public Vector3 PromptPosition { get; private set; }
        public Mode MenuMode { get; private set; }
        public int Selected { get; private set; }
        public float PlantProgress { get; private set; }
        public VillagerAgent Listener { get; private set; }
        public EvidenceSpot Spot { get; private set; }
        public List<string> Choices => director.Unlocked;

        int openedFrame;
        bool plantArmed;
        float faceUntil;

        void Update()
        {
            if (director == null) return;
            if (director.InDawn || director.PipEscorted)
            {
                Close();
                PromptIcon = null;
                return;
            }
            if (MenuMode != Mode.None) { UpdateMenu(); return; }

            FindTarget(out VillagerAgent villager, out EvidenceSpot spot, out ClueSource pickup);
            if (villager != null)
            {
                PromptIcon = "whisper";
                PromptPosition = villager.HeadPoint;
                director.FirstTime("whisper");
            }
            else if (pickup != null)
            {
                PromptIcon = "pickup";
                PromptPosition = pickup.transform.position + Vector3.up * 1.2f;
            }
            else if (spot != null)
            {
                PromptIcon = "plant";
                PromptPosition = spot.PosterPosition + Vector3.up * 0.7f;
            }
            else PromptIcon = null;

            if (faceUntil > 0f && Time.time > faceUntil)
            {
                faceUntil = 0f;
                if (face != null) face.Set("cheeky");
            }

            if (!PipInput.InteractPressed || controller == null || controller.Climbing) return;
            if (villager != null) Open(Mode.Whisper, villager, null);
            else if (pickup != null)
            {
                director.FindClue(pickup, pickup.transform.position + Vector3.up);
                Pull("cheeky", 1.5f);
            }
            else if (spot != null) Open(Mode.Plant, null, spot);
        }

        void FindTarget(out VillagerAgent villager, out EvidenceSpot spot, out ClueSource pickup)
        {
            villager = null;
            spot = null;
            pickup = null;
            Vector3 p = transform.position;
            float best = whisperReach;
            foreach (var a in director.Agents.Values)
            {
                if (a.Gone) continue;
                float d = Flat(a.transform.position - p);
                if (d < best) { best = d; villager = a; }
            }
            best = pickupReach;
            foreach (var c in director.Clues)
            {
                if (c.kind != ClueSource.ClueKind.Pickup || c.Found) continue;
                float d = Flat(c.transform.position - p);
                if (d < best) { best = d; pickup = c; }
            }
            best = spotReach;
            foreach (var s in FindObjectsByType<EvidenceSpot>(FindObjectsInactive.Exclude))
            {
                float d = Flat(s.transform.position - p);
                if (d < best) { best = d; spot = s; }
            }
        }

        void Open(Mode mode, VillagerAgent villager, EvidenceSpot spot)
        {
            if (Choices.Count == 0)
            {
                // Nothing to tell yet: Pip shrugs. The HUD shakes the empty notebook.
                Pull("innocent", 1.2f);
                director.RaiseToast("refuse", null);
                return;
            }
            MenuMode = mode;
            Listener = villager;
            Spot = spot;
            Selected = Mathf.Clamp(Selected, 0, Choices.Count - 1);
            PlantProgress = 0f;
            plantArmed = false;
            openedFrame = Time.frameCount;
            if (controller != null) controller.Frozen = true;
            if (villager != null)
            {
                villager.LookAtTarget(transform, 8f);
                Face(villager.transform.position);
            }
            if (spot != null) Face(spot.transform.position);
            Pull("sneaky", 0f);
        }

        public void Close()
        {
            if (MenuMode == Mode.None) return;
            MenuMode = Mode.None;
            Listener = null;
            Spot = null;
            PlantProgress = 0f;
            if (controller != null) controller.Frozen = false;
        }

        void UpdateMenu()
        {
            if (Listener != null && (Listener.Gone || Flat(Listener.transform.position - transform.position) > whisperReach + 1.2f))
            {
                Close();
                return;
            }
            if (PipInput.CancelPressed) { Close(); return; }
            if (PipInput.MenuLeftPressed) Selected = (Selected + Choices.Count - 1) % Choices.Count;
            if (PipInput.MenuRightPressed) Selected = (Selected + 1) % Choices.Count;
            if (Time.frameCount == openedFrame) return;

            if (MenuMode == Mode.Whisper && PipInput.ConfirmPressed)
            {
                DoWhisper(Listener, Choices[Selected]);
                Close();
            }
            else if (MenuMode == Mode.Plant)
            {
                // A fresh press after choosing arms it; then hold to pin the poster up.
                if (PipInput.InteractPressed) plantArmed = true;
                if (plantArmed && PipInput.InteractHeld)
                    PlantProgress += Time.deltaTime / plantSeconds;
                else if (PlantProgress > 0f)
                    PlantProgress = Mathf.Max(0f, PlantProgress - Time.deltaTime);
                if (PlantProgress > 0f)
                {
                    var seer = director.WhoSeesPip();
                    if (seer != null)
                    {
                        Close();
                        director.PipCaughtBy(seer);
                        Pull("caught", 2.5f);
                        return;
                    }
                }
                if (PlantProgress >= 1f)
                {
                    director.PlantEvidence(Spot, Choices[Selected]);
                    Pull("cheeky", 1.5f);
                    Close();
                }
            }
        }

        /// <summary>
        /// Whisper a lie to a villager. If the villager it's about sees Pip doing it, Pip is caught.
        /// </summary>
        public WhisperResult DoWhisper(VillagerAgent listener, string key)
        {
            string subject = key.Substring(0, key.IndexOf(':'));
            var result = director.Whisper(listener, key);
            if (result == WhisperResult.Contradiction) { Pull("caught", 2.5f); return result; }
            if (result != WhisperResult.Ok) { Pull("innocent", 1.2f); return result; }
            Pull("cheeky", 1.5f);
            var them = director.Agent(subject);
            bool sneaking = controller != null && controller.Sneaking;
            if (them != null && them != listener && !them.Gone &&
                Awareness.Sees(them.transform, them.eyeHeight, transform.position + Vector3.up * 1f, sneaking))
            {
                director.PipCaughtBy(them);
                Pull("caught", 2.5f);
            }
            return result;
        }

        void Pull(string mood, float seconds)
        {
            if (face == null) return;
            face.Set(mood);
            faceUntil = seconds > 0f ? Time.time + seconds : 0f;
        }

        void Face(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}

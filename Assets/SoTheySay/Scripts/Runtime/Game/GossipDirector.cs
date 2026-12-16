using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SoTheySay.Gossip;
using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// Runs the village: the day clock (4 blocks), villagers walking their routines, chats that
    /// spread rumours (shown as doodles hopping between heads), Pip's whispers, clues, evidence,
    /// getting caught, and dawn, when what the village believes becomes real.
    /// It owns the <see cref="GossipSim"/>, the village's mind, and turns its hops into things
    /// the player sees.
    /// </summary>
    public class GossipDirector : MonoBehaviour
    {
        [Header("Links")]
        public DoodleLibrary doodles;
        public Transform pip;
        public PipController pipController;
        public VillagePaths paths;
        public Transformations transformations;
        /// <summary>Where Pip wakes up each morning (Nana's door).</summary>
        public Transform pipHome;
        /// <summary>Where villagers who leave walk to.</summary>
        public Transform exit;

        [Header("Pace")]
        public float dayLength = 600f;
        /// <summary>How fast time runs normally (tests turn it up).</summary>
        public float normalSpeed = 1f;
        public float waitSpeed = 8f;
        public float chatSeconds = 3.5f;
        public float pipHeadHeight = 1.3f;

        public GossipSim Sim { get; private set; }
        public int Day => Sim.Day;
        public int Block { get; private set; }
        public float DayTime { get; private set; }
        public float BlockLength => dayLength / DayRunner.Blocks;
        public bool TimeFlying { get; private set; }
        public bool InDawn { get; private set; }
        /// <summary>0 = clear, 1 = black (night).</summary>
        public float Fade { get; private set; }
        /// <summary>The lie being shown off during the dawn sequence (null otherwise).</summary>
        public string Showcase { get; private set; }
        public DawnReport LastReport { get; private set; }
        public bool Won { get; private set; }
        public readonly List<string> Unlocked = new();
        /// <summary>True once Pip knows what to do: Crump's reasons to stay are on the HUD.</summary>
        public bool GoalKnown { get; private set; }
        /// <summary>How often Pip has used each lie (whispered or posted); the HUD labels a lie in
        /// words until it's been used twice.</summary>
        public readonly Dictionary<string, int> Uses = new();
        /// <summary>True while Pip is being walked home or shooed out (input is frozen).</summary>
        public bool PipEscorted { get; private set; }
        public IReadOnlyDictionary<string, VillagerAgent> Agents => agents;
        public IReadOnlyList<ClueSource> Clues => clues;

        /// <summary>Something for the HUD to pop up: an icon, and optionally a lie's doodle.</summary>
        public event Action<string, string> Toast;
        /// <summary>A first-time moment: the HUD shows one line in Pip's handwriting.</summary>
        public event Action<string> Caption;

        public void RaiseToast(string icon, string key) => Toast?.Invoke(icon, key);

        readonly HashSet<string> captioned = new();

        /// <summary>Shows a first-time caption once per playthrough.</summary>
        public void FirstTime(string id)
        {
            if (captioned.Add(id)) Caption?.Invoke(id);
        }

        public bool HasSeen(string id) => captioned.Contains(id);

        readonly Dictionary<string, VillagerAgent> agents = new();
        readonly Dictionary<string, Place> places = new();
        readonly List<ClueSource> clues = new();
        readonly List<EvidenceSpot> spots = new();
        readonly HashSet<string> chatted = new();
        readonly Dictionary<ClueSource, DoodleCard> clueSigns = new();
        readonly Dictionary<EvidenceSpot, DoodleCard> spotSigns = new();
        readonly List<PrivateGround> grounds = new();
        float evidenceTimer, trespassTimer;

        void Awake()
        {
            Sim = new GossipSim(SliceVillage.Create());
            foreach (var a in FindObjectsByType<VillagerAgent>(FindObjectsInactive.Exclude)) agents[a.id] = a;
            foreach (var p in FindObjectsByType<Place>(FindObjectsInactive.Exclude)) places[p.id] = p;
            clues.AddRange(FindObjectsByType<ClueSource>(FindObjectsInactive.Exclude));
            spots.AddRange(FindObjectsByType<EvidenceSpot>(FindObjectsInactive.Exclude));
            grounds.AddRange(FindObjectsByType<PrivateGround>(FindObjectsInactive.Exclude));
            if (pipController == null && pip != null) pipController = pip.GetComponent<PipController>();
        }

        void Start()
        {
            BeginBlock(0, true);
            RefreshAll();
            FirstTime("start");
        }

        void Update()
        {
            if (InDawn) return;
            bool wait = PipInput.WaitHeld && pipController != null && !pipController.Frozen;
            TimeFlying = wait;
            Time.timeScale = wait ? Mathf.Max(waitSpeed, normalSpeed) : normalSpeed;

            DayTime += Time.deltaTime;
            int b = Mathf.FloorToInt(DayTime / BlockLength);
            if (b >= DayRunner.Blocks)
            {
                StartCoroutine(DawnSequence());
                return;
            }
            if (b != Block) BeginBlock(b, false);

            StartChats();
            UpdateClues(Time.deltaTime);
            UpdateSpotSigns();
            trespassTimer -= Time.deltaTime;
            if (trespassTimer <= 0f)
            {
                trespassTimer = 0.2f;
                CheckTrespass();
            }
            // Pip learns the goal by eavesdropping at the bakery door; if that's missed, by midday.
            if (!GoalKnown && Block >= 1) RevealGoal();
            evidenceTimer -= Time.deltaTime;
            if (evidenceTimer <= 0f)
            {
                evidenceTimer = 0.4f;
                CheckEvidence();
            }
        }

        // ------------------------------------------------------------------ the day

        void BeginBlock(int block, bool teleport)
        {
            Block = block;
            chatted.Clear();
            var at = DayRunner.WhereEveryoneIs(Sim, block);
            foreach (var kv in at)
            {
                if (!places.TryGetValue(kv.Key, out Place place)) continue;
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    if (!agents.TryGetValue(kv.Value[i], out var agent) || agent.Gone) continue;
                    if (teleport) agent.PlaceAt(place, i, block);
                    else agent.GoTo(place, i, paths, block: block);
                }
                // A meeting is announced by its sound, so the player learns the clock by ear.
                if (kv.Value.Count >= 2 && place.tells != null && block < place.tells.Length && !string.IsNullOrEmpty(place.tells[block]))
                    StartCoroutine(TellWhenMet(place, block));
            }
        }

        /// <summary>Plays a place's tell once the first two villagers have arrived (or after a while).</summary>
        IEnumerator TellWhenMet(Place place, int block)
        {
            float end = Time.time + BlockLength * 0.5f;
            while (Time.time < end && Block == block &&
                   agents.Values.Count(a => !a.Gone && a.Destination == place && a.Arrived) < 2)
                yield return null;
            if (Block == block) Tells.Play(place.tells[block], place.transform.position);
        }

        void StartChats()
        {
            foreach (Place place in places.Values)
            {
                var here = agents.Values
                    .Where(a => !a.Gone && a.Destination == place && a.Arrived && !a.Chatting)
                    .OrderBy(a => a.id, StringComparer.Ordinal).ToList();
                for (int i = 0; i < here.Count; i++)
                for (int j = i + 1; j < here.Count; j++)
                {
                    string pair = here[i].id + "|" + here[j].id;
                    if (here[i].Chatting || here[j].Chatting || !chatted.Add(pair)) continue;
                    StartCoroutine(Chat(here[i], here[j]));
                }
            }
        }

        IEnumerator Chat(VillagerAgent a, VillagerAgent b)
        {
            Texture2D bubble = doodles != null ? doodles.Icon("chat") : null;
            Material mat = doodles != null ? doodles.cardMaterial : null;
            a.StartChat(b, chatSeconds, mat, bubble);
            b.StartChat(a, chatSeconds, mat, bubble);
            yield return new WaitForSeconds(chatSeconds * 0.5f);
            foreach (Hop hop in Sim.Converse(a.id, b.id))
            {
                ShowHop(hop);
                yield return new WaitForSeconds(0.45f);
            }
        }

        // ------------------------------------------------------------------ showing hops

        void ShowHop(Hop hop)
        {
            if (!agents.TryGetValue(hop.Listener, out var listener)) return;
            Vector3 from = hop.Kind == HopKind.Whisper && pip != null ? pip.position + Vector3.up * pipHeadHeight
                : hop.Teller != null && agents.TryGetValue(hop.Teller, out var teller) ? teller.HeadPoint
                : listener.HeadPoint + Vector3.up;
            if (hop.Teller != null && agents.TryGetValue(hop.Teller, out var t2)) t2.React(t2.delightedFace, 1.4f);
            FlyCard(hop.Heard, from, () => listener.HeadPoint + Vector3.up * 0.4f, () =>
            {
                RefreshBeliefs(listener);
                if (hop.Heard == Sim.PipRumourKey) listener.React(listener.suspiciousFace, 2f);
                else if (hop.Convinced) listener.React(listener.shockedFace, 1.2f);
                else listener.React(listener.delightedFace, 1f);
            });
        }

        void FlyCard(string key, Vector3 from, Func<Vector3> to, Action arrived, float size = 0.4f)
        {
            if (doodles == null) { arrived?.Invoke(); return; }
            var (picture, badge) = Pictures(key);
            var card = DoodleCard.Create(doodles.cardMaterial, picture, badge, size);
            card.transform.position = from;
            card.FlyTo(to, 0.8f, () =>
            {
                arrived?.Invoke();
                Destroy(card.gameObject, 0.05f);
            });
        }

        /// <summary>The doodle for a rumour: the lie's card, with a badge for who or what it's about.</summary>
        public (Texture2D picture, Texture2D badge) Pictures(string key)
        {
            if (doodles == null) return (null, null);
            int colon = key.IndexOf(':');
            string subject = colon > 0 ? key.Substring(0, colon) : key;
            string claim = colon > 0 ? key.Substring(colon + 1) : key;
            Texture2D badge = claim == Sim.Village.CaughtClaim ? null : doodles.Subject(subject);
            return (doodles.Claim(claim), badge);
        }

        public void RefreshBeliefs(VillagerAgent agent)
        {
            if (agent == null || doodles == null) return;
            Villager v = Sim.Get(agent.id);
            if (v == null) return;
            var shown = v.KnownRumours
                .Where(k => !Sim.IsTrue(k) && v.Belief(k) >= 0.25f)
                .OrderByDescending(k => v.Belief(k)).ThenBy(k => k, StringComparer.Ordinal)
                .Take(3)
                .Select(k => { var (p, b) = Pictures(k); return (p, b, v.Belief(k)); })
                .ToList();
            agent.ShowBeliefs(shown, doodles.cardMaterial);
        }

        void RefreshAll()
        {
            foreach (var a in agents.Values) RefreshBeliefs(a);
        }

        // ------------------------------------------------------------------ Pip's actions

        /// <summary>Pip whispers a lie ("subject:claim") to a villager in person.</summary>
        public WhisperResult Whisper(VillagerAgent agent, string key)
        {
            int colon = key.IndexOf(':');
            var result = Sim.Whisper(agent.id, key.Substring(0, colon), key.Substring(colon + 1));
            agent.LookAtTarget(pip, 3f);
            switch (result)
            {
                case WhisperResult.Ok:
                    ShowHop(Sim.Hops[Sim.Hops.Count - 1]);
                    Used(key);
                    break;
                case WhisperResult.Contradiction:
                    PipCaughtBy(agent);
                    break;
                case WhisperResult.DistrustsPip:
                    agent.React(agent.suspiciousFace, 2f);
                    Toast?.Invoke("refuse", null);
                    break;
                case WhisperResult.AlreadyTold:
                case WhisperResult.AlreadyTrue:
                    Toast?.Invoke("already", key);
                    break;
                default:
                    Toast?.Invoke("refuse", key);
                    break;
            }
            return result;
        }

        /// <summary>The first villager who can see Pip right now, or null.</summary>
        public VillagerAgent WhoSeesPip()
        {
            if (pip == null) return null;
            bool sneaking = pipController != null && pipController.Sneaking;
            Vector3 head = pip.position + Vector3.up * (sneaking ? 0.6f : 1.0f);
            foreach (var a in agents.Values.OrderBy(a => a.id, StringComparer.Ordinal))
                if (!a.Gone && Awareness.Sees(a.transform, a.eyeHeight, head, sneaking)) return a;
            return null;
        }

        void Used(string key) => Uses[key] = (Uses.TryGetValue(key, out int n) ? n : 0) + 1;

        /// <summary>
        /// Pip was caught at mischief: the villager now thinks Pip's up to something (and will say
        /// so), and walks Pip home to the back yard. The day carries on: no restart.
        /// </summary>
        public void PipCaughtBy(VillagerAgent agent)
        {
            Sim.CatchPip(agent.id);
            agent.LookAtTarget(pip, 4f);
            agent.React(agent.suspiciousFace, 3f);
            if (doodles != null)
            {
                var bang = DoodleCard.Create(doodles.cardMaterial, doodles.Icon("caught"), null, 0.6f);
                bang.Follow(agent.transform, Vector3.up * (agent.headTop + 0.4f));
                Destroy(bang.gameObject, 2f);
            }
            foreach (var other in agents.Values)
                if (other != agent && !other.Gone && Vector3.Distance(other.transform.position, agent.transform.position) < 6f)
                    other.LookAtTarget(pip, 3f);
            Toast?.Invoke("caught", Sim.PipRumourKey);
            RefreshBeliefs(agent);
            if (pipHome != null) StartCoroutine(Escort(pipHome, 1.6f));
        }

        /// <summary>Freezes Pip, fades out, puts Pip somewhere, fades back in.</summary>
        IEnumerator Escort(Transform to, float pause)
        {
            if (PipEscorted || pip == null) yield break;
            PipEscorted = true;
            if (pipController != null) pipController.Frozen = true;
            yield return new WaitForSeconds(pause);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.4f) { Fade = Mathf.Max(Fade, t); yield return null; }
            Fade = 1f;
            MovePip(to);
            yield return new WaitForSeconds(0.25f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 0.4f) { Fade = t; yield return null; }
            Fade = 0f;
            if (pipController != null && !InDawn) pipController.Frozen = false;
            PipEscorted = false;
        }

        void MovePip(Transform to)
        {
            var cc = pip.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pip.position = to.position;
            pip.rotation = to.rotation;
            if (cc != null) cc.enabled = true;
        }

        // ------------------------------------------------------------------ private grounds

        void CheckTrespass()
        {
            if (pip == null || PipEscorted) return;
            bool sneaking = pipController != null && pipController.Sneaking;
            Vector3 head = pip.position + Vector3.up * (sneaking ? 0.6f : 1.0f);
            foreach (PrivateGround g in grounds)
            {
                if (!g.Contains(pip.position)) continue;
                FirstTime("private");
                if (!agents.TryGetValue(g.owner, out var owner) || owner.Gone) continue;
                if (!Awareness.Sees(owner.transform, owner.eyeHeight, head, sneaking)) continue;
                ShooedOut(g, owner);
                return;
            }
        }

        /// <summary>The owner spots Pip in their grounds: a shout, out of the gate, and they guard it.</summary>
        void ShooedOut(PrivateGround g, VillagerAgent owner)
        {
            owner.LookAtTarget(pip, 2f);
            owner.React(owner.suspiciousFace, 3f);
            if (doodles != null)
            {
                var bang = DoodleCard.Create(doodles.cardMaterial, doodles.Icon("caught"), null, 0.6f);
                bang.Follow(owner.transform, Vector3.up * (owner.headTop + 0.4f));
                Destroy(bang.gameObject, 2f);
            }
            Toast?.Invoke("shoo", null);
            if (g.throwOut != null) StartCoroutine(Escort(g.throwOut, 1.0f));
            if (g.gateWatch != null && owner.Destination != null)
                owner.GoToPoint(owner.Destination, g.gateWatch.position, g.gateWatch.rotation, paths, hurry: true);
        }

        // ------------------------------------------------------------------ the goal

        /// <summary>Pip learns why Crump won't leave: his three reasons to stay appear on the HUD.</summary>
        public void RevealGoal()
        {
            if (GoalKnown) return;
            GoalKnown = true;
            Toast?.Invoke("goal", null);
            FirstTime("goal");
        }

        public void PlantEvidence(EvidenceSpot spot, string key)
        {
            Used(key);
            if (spot.Poster != null) Destroy(spot.Poster.gameObject);
            spot.Planted = key;
            if (doodles != null)
            {
                var (picture, badge) = Pictures(key);
                spot.Poster = DoodleCard.Create(doodles.cardMaterial, picture, badge, 0.8f);
                spot.Poster.transform.position = spot.PosterPosition;
                spot.Poster.Follow(spot.transform, spot.PosterPosition - spot.transform.position);
            }
            evidenceTimer = 0f;
        }

        void CheckEvidence()
        {
            foreach (EvidenceSpot spot in spots)
            {
                if (string.IsNullOrEmpty(spot.Planted)) continue;
                int colon = spot.Planted.IndexOf(':');
                string subject = spot.Planted.Substring(0, colon), claim = spot.Planted.Substring(colon + 1);
                foreach (var a in agents.Values)
                {
                    if (a.Gone || Vector3.Distance(a.transform.position, spot.PosterPosition) > spot.seenWithin) continue;
                    if (!Awareness.Sees(a.transform, a.eyeHeight, spot.PosterPosition, false)) continue;
                    Hop hop = Sim.SeeEvidence(a.id, subject, claim);
                    if (hop == null) continue;
                    var agent = a;
                    FlyCard(spot.Planted, spot.PosterPosition, () => agent.HeadPoint + Vector3.up * 0.4f, () =>
                    {
                        RefreshBeliefs(agent);
                        agent.React(hop.Convinced ? agent.shockedFace : agent.suspiciousFace, 1.2f);
                    }, 0.3f);
                }
            }
        }

        // ------------------------------------------------------------------ clues

        /// <summary>Where a clue is right now (it may follow a villager).</summary>
        public Vector3 CluePosition(ClueSource clue)
        {
            if (string.IsNullOrEmpty(clue.place) && clue.needs.Length > 0 && agents.TryGetValue(clue.needs[0], out var a))
                return a.transform.position;
            return clue.transform.position;
        }

        /// <summary>Whether a listen/watch clue can be picked up now (its villagers are where they should be).</summary>
        public bool ClueActive(ClueSource clue)
        {
            if (clue.Found || clue.kind == ClueSource.ClueKind.Pickup) return false;
            if (clue.block >= 0 && clue.block != Block) return false;
            foreach (string id in clue.needs)
            {
                if (!agents.TryGetValue(id, out var a) || a.Gone) return false;
                if (!string.IsNullOrEmpty(clue.place) && (a.Destination == null || a.Destination.id != clue.place || !a.Arrived)) return false;
                // They have to actually be here (not, say, guarding the gate across the garden).
                if (!string.IsNullOrEmpty(clue.place) && Flat(a.transform.position - clue.transform.position) > clue.radius + 2.5f) return false;
            }
            return true;
        }

        void UpdateClues(float dt)
        {
            if (pip == null) return;
            bool sneaking = pipController != null && pipController.Sneaking;
            foreach (ClueSource clue in clues)
            {
                Vector3 at = CluePosition(clue);
                float dist = Flat(pip.position - at);
                if (clue.kind == ClueSource.ClueKind.Pickup)
                {
                    Signpost(clue, !clue.Found && dist < 15f);
                    if (!clue.Found && dist < 6f) FirstTime("pickup");
                    continue;
                }
                bool active = ClueActive(clue);
                Signpost(clue, active && dist < 15f);
                if (!active) { clue.Progress = 0f; continue; }

                if (dist < 9f) FirstTime(clue.kind == ClueSource.ClueKind.Eavesdrop ? "listen" : "eye");
                bool listening = dist <= clue.radius;
                if (listening && clue.kind == ClueSource.ClueKind.Eavesdrop)
                {
                    // They clam up if they spot Pip standing there listening.
                    Vector3 head = pip.position + Vector3.up * (sneaking ? 0.6f : 1.0f);
                    foreach (string id in clue.needs)
                        if (agents.TryGetValue(id, out var a) && Awareness.Sees(a.transform, a.eyeHeight, head, sneaking))
                            listening = false;
                }
                clue.Progress = listening ? clue.Progress + dt : Mathf.Max(0f, clue.Progress - dt * 0.5f);
                if (clue.Progress >= clue.secondsNeeded) FindClue(clue, at + Vector3.up * 1.8f);
            }
        }

        public void FindClue(ClueSource clue, Vector3 from)
        {
            clue.Found = true;
            clue.Progress = clue.secondsNeeded;
            Signpost(clue, false);
            if (clue.item != null) clue.item.SetActive(false);
            if (clue.reveals == "goal") RevealGoal();
            Unlock(clue.unlocks, from);
        }

        /// <summary>A red pin over each empty poster spot nearby, so the player knows where posters go.</summary>
        void UpdateSpotSigns()
        {
            if (pip == null || doodles == null) return;
            foreach (EvidenceSpot spot in spots)
            {
                float dist = Flat(pip.position - spot.transform.position);
                bool show = string.IsNullOrEmpty(spot.Planted) && dist < 14f;
                spotSigns.TryGetValue(spot, out var sign);
                if (show && sign == null)
                {
                    sign = DoodleCard.Create(doodles.cardMaterial, doodles.Icon("plant"), null, 0.45f);
                    sign.transform.position = spot.PosterPosition + Vector3.up * 1.2f;
                    spotSigns[spot] = sign;
                }
                else if (!show && sign != null)
                {
                    Destroy(sign.gameObject);
                    spotSigns.Remove(spot);
                }
                if (show && dist < 7f) FirstTime("plant");
            }
        }

        void Signpost(ClueSource clue, bool show)
        {
            clueSigns.TryGetValue(clue, out var sign);
            if (show && sign == null && doodles != null)
            {
                string icon = clue.kind switch
                {
                    ClueSource.ClueKind.Eavesdrop => "listen",
                    ClueSource.ClueKind.Observe => "eye",
                    _ => "pickup",
                };
                sign = DoodleCard.Create(doodles.cardMaterial, doodles.Icon(icon), null, 0.5f);
                clueSigns[clue] = sign;
            }
            else if (!show && sign != null)
            {
                Destroy(sign.gameObject);
                clueSigns.Remove(clue);
                return;
            }
            if (sign != null)
                sign.transform.position = CluePosition(clue) + Vector3.up * (clue.kind == ClueSource.ClueKind.Pickup ? 1.9f : 2.9f);
        }

        /// <summary>Pip found grounds for a lie: it's now in the whisper menu.</summary>
        public void Unlock(string key, Vector3 from)
        {
            if (string.IsNullOrEmpty(key) || Unlocked.Contains(key)) return;
            Unlocked.Add(key);
            if (pip != null) FlyCard(key, from, () => pip.position + Vector3.up * pipHeadHeight, null, 0.5f);
            Toast?.Invoke("unlock", key);
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ------------------------------------------------------------------ dawn

        IEnumerator DawnSequence()
        {
            InDawn = true;
            Time.timeScale = normalSpeed;
            TimeFlying = false;
            if (pipController != null) pipController.Frozen = true;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f) { Fade = t; yield return null; }
            Fade = 1f;

            LastReport = Sim.Dawn();
            foreach (EvidenceSpot spot in spots)
            {
                if (spot.Poster != null) Destroy(spot.Poster.gameObject);
                spot.Poster = null;
                spot.Planted = null;
            }
            DayTime = 0f;
            if (pip != null && pipHome != null)
            {
                var cc = pip.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                pip.position = pipHome.position;
                pip.rotation = pipHome.rotation;
                if (cc != null) cc.enabled = true;
            }
            BeginBlock(0, true);
            if (transformations != null)
                foreach (string key in LastReport.BecameTrue) transformations.Apply(this, key);
            RefreshAll();
            yield return new WaitForSeconds(0.4f);
            for (float t = 1f; t > 0f; t -= Time.deltaTime / 1.2f) { Fade = t; yield return null; }
            Fade = 0f;

            // Show off each lie that came true: the moment the game is built around.
            Camera cam = Camera.main;
            var follow = cam != null ? cam.GetComponent<FollowCamera>() : null;
            foreach (string key in LastReport.BecameTrue)
            {
                if (transformations == null || cam == null) break;
                var (camPos, look) = transformations.Viewpoint(this, key);
                if (follow != null) follow.enabled = false;
                cam.transform.position = camPos;
                cam.transform.LookAt(look);
                Showcase = key;
                yield return new WaitForSeconds(3.2f);
            }
            Showcase = null;

            foreach (string id in LastReport.Left)
            {
                if (!agents.TryGetValue(id, out var leaver) || cam == null) continue;
                if (follow != null) follow.enabled = false;
                cam.transform.position = leaver.HeadPoint + leaver.transform.forward * 4f + Vector3.up * 0.5f;
                cam.transform.LookAt(leaver.HeadPoint);
                Showcase = "left:" + id;
                if (exit != null) leaver.Leave(exit.position, paths);
                yield return new WaitForSeconds(3.5f);
                if (id == "crump") Won = true;
            }
            Showcase = null;
            if (follow != null) follow.enabled = true;
            if (pipController != null) pipController.Frozen = false;
            InDawn = false;
        }

        // ------------------------------------------------------------------ for tests and debugging

        /// <summary>Jump the clock to the start of a block (villagers walk there as usual).</summary>
        public void SkipToBlock(int block) => DayTime = Mathf.Clamp(block, 0, DayRunner.Blocks) * BlockLength + 0.01f;

        public IReadOnlyList<EvidenceSpot> Spots => spots;
        public IReadOnlyList<PrivateGround> Grounds => grounds;

        public VillagerAgent Agent(string id) => agents.TryGetValue(id, out var a) ? a : null;
        public Place PlaceById(string id) => places.TryGetValue(id, out var p) ? p : null;
        public EvidenceSpot Spot(string id) => spots.FirstOrDefault(s => s.id == id);
    }
}

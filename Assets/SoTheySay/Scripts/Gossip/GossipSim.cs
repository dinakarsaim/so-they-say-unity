using System;
using System.Collections.Generic;

namespace SoTheySay.Gossip
{
    /// <summary>
    /// The village's mind: who believes what, how stories spread and twist, and what dawn makes
    /// real. Event-driven and fully deterministic: the 3D world tells it what happened (Pip
    /// whispered, two villagers chatted, someone saw evidence, Pip got caught, dawn came) and
    /// reads back beliefs, hops and dawn reports. It never knows the presentation exists.
    /// </summary>
    public sealed class GossipSim
    {
        public readonly VillageDef Village;
        /// <summary>The current day, starting at 1. Each <see cref="Dawn"/> ends one.</summary>
        public int Day { get; private set; } = 1;

        readonly Dictionary<string, Villager> villagers = new();
        readonly List<Villager> order = new();
        readonly Dictionary<string, Rumour> rumours = new();
        readonly List<string> rumourOrder = new();
        readonly List<Hop> hops = new();

        public IReadOnlyList<Villager> Villagers => order;
        public IReadOnlyList<Hop> Hops => hops;

        public GossipSim(VillageDef village)
        {
            Village = village;
            foreach (VillagerDef d in village.Villagers)
            {
                var v = new Villager(d);
                villagers[d.Id] = v;
                order.Add(v);
            }
            foreach (RelationDef rel in village.Relations)
            {
                if (!villagers.TryGetValue(rel.A, out var a) || !villagers.TryGetValue(rel.B, out var b)) continue;
                switch (rel.Kind)
                {
                    case Relation.Crush:
                        a.Relations[b.Id] = Relation.Crush;
                        a.Trust[b.Id] = Tuning.CrushTrust;
                        break;
                    default:
                        float t = rel.Kind switch
                        {
                            Relation.Family => Tuning.FamilyTrust,
                            Relation.Friend => Tuning.FriendTrust,
                            _ => Tuning.RivalTrust,
                        };
                        a.Relations[b.Id] = rel.Kind; a.Trust[b.Id] = t;
                        b.Relations[a.Id] = rel.Kind; b.Trust[a.Id] = t;
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ queries

        public Villager Get(string id) => villagers.TryGetValue(id, out var v) ? v : null;
        public bool IsPresent(string id) => villagers.TryGetValue(id, out var v) && !v.Gone;
        public float Belief(string villagerId, string key) => Get(villagerId)?.Belief(key) ?? 0f;
        public Rumour Rumour(string key) => rumours.TryGetValue(key, out var r) ? r : null;
        public bool IsTrue(string key) => rumours.TryGetValue(key, out var r) && r.IsTrue;

        /// <summary>All rumours in the order they first appeared.</summary>
        public IEnumerable<Rumour> Rumours
        {
            get { foreach (string k in rumourOrder) yield return rumours[k]; }
        }

        /// <summary>The key of the rumour about Pip.</summary>
        public string PipRumourKey => Gossip.Rumour.MakeKey(VillageDef.PipId, Village.CaughtClaim);

        /// <summary>This villager believes Pip's up to something and won't take Pip's whispers.</summary>
        public bool DistrustsPip(string villagerId) => Get(villagerId)?.Believes(PipRumourKey) ?? false;

        public SubjectKind? KindOf(string subject)
        {
            if (subject == VillageDef.PipId) return SubjectKind.Pip;
            if (villagers.ContainsKey(subject)) return SubjectKind.Person;
            if (Village.Places.Contains(subject)) return SubjectKind.Place;
            return null;
        }

        /// <summary>Share of present villagers (not counting the subject) who believe the rumour.</summary>
        public float Share(string key)
        {
            var r = Rumour(key);
            if (r == null) return 0f;
            Recount(r);
            return r.Share;
        }

        public List<ReasonState> ReasonsOf(string villagerId) => Reasons.Evaluate(villagerId, Village, IsTrue);

        // ------------------------------------------------------------------ Pip's actions

        /// <summary>Pip whispers "subject claim" to a villager in person.</summary>
        public WhisperResult Whisper(string listenerId, string subject, string claim)
        {
            var listener = Get(listenerId);
            if (listener == null) return WhisperResult.UnknownVillager;
            if (listener.Gone) return WhisperResult.Gone;
            SubjectKind? kind = KindOf(subject);
            if (kind == null) return WhisperResult.UnknownSubject;
            if (!Village.Claims.TryGetValue(claim, out ClaimDef cd)) return WhisperResult.UnknownClaim;
            if (kind == SubjectKind.Pip || !cd.AppliesTo(kind.Value)) return WhisperResult.DoesNotApply;
            if (subject == listenerId) return WhisperResult.AboutThemselves;
            string key = Gossip.Rumour.MakeKey(subject, claim);
            if (IsTrue(key)) return WhisperResult.AlreadyTrue;
            if (listener.HeardFromPip.Contains(key)) return WhisperResult.AlreadyTold;
            if (DistrustsPip(listenerId)) return WhisperResult.DistrustsPip;
            foreach (string opposite in cd.Opposites)
            {
                if (!listener.HeardFromPip.Contains(Gossip.Rumour.MakeKey(subject, opposite))) continue;
                CatchPip(listenerId);
                return WhisperResult.Contradiction;
            }

            Rumour r = Ensure(subject, claim, null, null);
            float before = listener.Belief(key);
            Believe(listener, r, Tuning.WhisperBelief);
            listener.HeardFromPip.Add(key);
            listener.Eager[key] = Math.Max(listener.EagerFor(key), Tuning.WhisperEagerChats);
            hops.Add(new Hop { Kind = HopKind.Whisper, Day = Day, Listener = listenerId, Heard = key, Meant = key,
                BeliefBefore = before, BeliefAfter = listener.Belief(key) });
            return WhisperResult.Ok;
        }

        /// <summary>
        /// A villager sees evidence Pip planted for a rumour. Counts once per villager per rumour
        /// per day. Returns the hop, or null if nothing happened.
        /// </summary>
        public Hop SeeEvidence(string viewerId, string subject, string claim)
        {
            var viewer = Get(viewerId);
            if (viewer == null || viewer.Gone || KindOf(subject) == null || !Village.Claims.ContainsKey(claim)) return null;
            string key = Gossip.Rumour.MakeKey(subject, claim);
            if (IsTrue(key) || !viewer.EvidenceSeenToday.Add(key)) return null;
            Rumour r = Ensure(subject, claim, null, null);
            float before = viewer.Belief(key);
            Believe(viewer, r, BeliefRules.EvidenceStrength(viewer, r, Village.Claims[claim]));
            var hop = new Hop { Kind = HopKind.Evidence, Day = Day, Listener = viewerId, Heard = key, Meant = key,
                BeliefBefore = before, BeliefAfter = viewer.Belief(key) };
            hops.Add(hop);
            return hop;
        }

        /// <summary>
        /// A villager caught Pip planting evidence or in a contradiction. They become sure Pip's
        /// up to something and are eager to tell people; it spreads by the same rules as Pip's lies.
        /// </summary>
        public void CatchPip(string catcherId)
        {
            var catcher = Get(catcherId);
            if (catcher == null || catcher.Gone) return;
            Rumour r = Ensure(VillageDef.PipId, Village.CaughtClaim, null, null);
            float before = catcher.Belief(r.Key);
            Believe(catcher, r, Tuning.CaughtBelief);
            catcher.Eager[r.Key] = Math.Max(catcher.EagerFor(r.Key), Tuning.CaughtEagerChats);
            hops.Add(new Hop { Kind = HopKind.Caught, Day = Day, Teller = catcherId, Listener = catcherId, Heard = r.Key,
                Meant = r.Key, BeliefBefore = before, BeliefAfter = catcher.Belief(r.Key) });
        }

        /// <summary>
        /// Something shakes a villager's belief (Nana vouches for Pip, they see Pip do a good turn):
        /// belief drops by <paramref name="amount"/> of what it is.
        /// </summary>
        public void Doubt(string villagerId, string key, float amount)
        {
            var v = Get(villagerId);
            if (v == null || !v.Beliefs.TryGetValue(key, out float b)) return;
            v.Beliefs[key] = b * (1f - BeliefRules.Clamp01(amount));
        }

        // ------------------------------------------------------------------ the village's own actions

        /// <summary>
        /// Two villagers chat. Each tells the other what they most want to share (two stories for a
        /// Gossip, none for the Secretive). Returns the hops, in order.
        /// </summary>
        public List<Hop> Converse(string aId, string bId)
        {
            var result = new List<Hop>();
            var a = Get(aId);
            var b = Get(bId);
            if (a == null || b == null || a.Gone || b.Gone || a == b) return result;
            Tell(a, b, result);
            Tell(b, a, result);
            return result;
        }

        void Tell(Villager teller, Villager listener, List<Hop> result)
        {
            int count = BeliefRules.StoriesPerChat(teller.Voice);
            if (count == 0) return;
            var candidates = new List<(float w, Rumour r)>();
            foreach (string key in rumourOrder)
            {
                Rumour r = rumours[key];
                float w = BeliefRules.PickWeight(teller, listener, r, Village.Claims[r.Claim]);
                if (w > 0f) candidates.Add((w, r));
            }
            candidates.Sort((x, y) =>
            {
                int c = y.w.CompareTo(x.w);
                return c != 0 ? c : string.CompareOrdinal(x.r.Key, y.r.Key);
            });
            for (int i = 0; i < candidates.Count && i < count; i++)
                result.Add(Pass(teller, listener, candidates[i].r));
        }

        Hop Pass(Villager teller, Villager listener, Rumour meant)
        {
            float tellerBelief = teller.Belief(meant.Key);
            teller.Told.Add(listener.Id + "|" + meant.Key);
            if (teller.Eager.TryGetValue(meant.Key, out int left))
            {
                if (left <= 1) teller.Eager.Remove(meant.Key);
                else teller.Eager[meant.Key] = left - 1;
            }

            Rumour heard = meant;
            var twist = TwistRules.Twist(teller, meant, Village, IsPresent);
            if (twist.HasValue) heard = Ensure(twist.Value.subject, twist.Value.claim, meant.Story, teller.Id);

            float before = listener.Belief(heard.Key);
            float strength = BeliefRules.HearStrength(listener, teller, heard, Village.Claims[heard.Claim], tellerBelief);
            Believe(listener, heard, strength);
            var hop = new Hop { Kind = HopKind.Chat, Day = Day, Teller = teller.Id, Listener = listener.Id,
                Heard = heard.Key, Meant = meant.Key, BeliefBefore = before, BeliefAfter = listener.Belief(heard.Key) };
            hops.Add(hop);
            return hop;
        }

        // ------------------------------------------------------------------ dawn

        /// <summary>
        /// Ends the day. Rumours most of the village believes become true (and stay true); reasons
        /// to stay are checked and villagers with too few leave; then beliefs fade overnight.
        /// </summary>
        public DawnReport Dawn()
        {
            var report = new DawnReport { Day = Day };
            foreach (string key in rumourOrder)
            {
                Rumour r = rumours[key];
                Recount(r);
                ClaimDef cd = Village.Claims[r.Claim];
                if (BeliefRules.ComesTrue(r, cd))
                {
                    r.IsTrue = true;
                    r.TrueSinceDay = Day;
                    report.BecameTrue.Add(key);
                }
                else if (!r.IsTrue && r.Share < Tuning.FadeAt)
                {
                    report.Fading.Add(key);
                }
            }

            foreach (Villager v in order)
            {
                if (v.Gone) continue;
                List<ReasonState> reasons = ReasonsOf(v.Id);
                foreach (ReasonState s in reasons)
                    if (s.Broken && v.BrokenReasons.Add(s.Id))
                        report.ReasonsBroken.Add((v.Id, s.Id, s.BrokenBy));
                if (Reasons.ShouldLeave(reasons))
                {
                    v.Gone = true;
                    report.Left.Add(v.Id);
                }
            }

            var fading = new HashSet<string>(report.Fading);
            foreach (Villager v in order)
            {
                var keys = new List<string>(v.Beliefs.Keys);
                foreach (string key in keys)
                {
                    if (IsTrue(key)) continue;
                    float b = v.Beliefs[key] * (fading.Contains(key) ? Tuning.FadingNightFade : Tuning.NightFade);
                    if (b < Tuning.ForgetBelow) v.Beliefs.Remove(key);
                    else v.Beliefs[key] = b;
                }
                v.Eager.Clear();
                v.EvidenceSeenToday.Clear();
            }
            foreach (string key in rumourOrder) Recount(rumours[key]);
            Day++;
            return report;
        }

        // ------------------------------------------------------------------ internals

        Rumour Ensure(string subject, string claim, string story, string twistedBy)
        {
            string key = Gossip.Rumour.MakeKey(subject, claim);
            if (rumours.TryGetValue(key, out var existing)) return existing;
            var r = new Rumour
            {
                Key = key, Subject = subject, Claim = claim, SubjectKind = KindOf(subject) ?? SubjectKind.Place,
                Story = story ?? key, IsVariant = story != null && story != key, TwistedBy = twistedBy,
            };
            rumours[key] = r;
            rumourOrder.Add(key);
            return r;
        }

        void Believe(Villager v, Rumour r, float strength)
        {
            v.Beliefs[r.Key] = BeliefRules.Combine(v.Belief(r.Key), strength);
            foreach (string opposite in Village.Claims[r.Claim].Opposites)
            {
                string ok = Gossip.Rumour.MakeKey(r.Subject, opposite);
                if (v.Beliefs.TryGetValue(ok, out float b))
                    v.Beliefs[ok] = b * (1f - strength * Tuning.OppositeErosion);
            }
        }

        void Recount(Rumour r)
        {
            int pop = 0, yes = 0;
            foreach (Villager v in order)
            {
                if (v.Gone || v.Id == r.Subject) continue;
                pop++;
                if (v.Believes(r.Key)) yes++;
            }
            r.Population = pop;
            r.Believers = yes;
            r.Share = pop == 0 ? 0f : (float)yes / pop;
        }
    }
}

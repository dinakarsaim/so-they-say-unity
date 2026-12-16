using System;
using System.Collections.Generic;

namespace SoTheySay.Gossip
{
    /// <summary>
    /// How stories are chosen, believed and judged. Pure functions with no randomness and no
    /// side effects, so every rule is unit-tested directly.
    /// </summary>
    public static class BeliefRules
    {
        /// <summary>How many stories this teller passes on in one conversation.</summary>
        public static int StoriesPerChat(Voice voice) => voice switch
        {
            Voice.Secretive => 0,
            Voice.Gossip => Tuning.GossipStoriesPerChat,
            _ => Tuning.StoriesPerChat,
        };

        /// <summary>How much the teller wants to bring this rumour up with this listener (0 = never).</summary>
        public static float PickWeight(Villager teller, Villager listener, Rumour r, ClaimDef claim)
        {
            if (r.IsTrue || r.Subject == listener.Id) return 0f;
            if (teller.Told.Contains(listener.Id + "|" + r.Key)) return 0f;
            float belief = teller.Belief(r.Key);
            bool eager = teller.EagerFor(r.Key) > 0;
            if (belief < Tuning.ShareAt && !eager) return 0f;
            float w = claim.Juicy * Math.Max(belief, 0.01f);
            if (eager) w *= Tuning.EagerWeight;
            if (r.SubjectKind == SubjectKind.Person && claim.Valence < 0 && listener.Likes(r.Subject))
                w *= Tuning.BadNewsAboutListenersFriendWeight;
            return w;
        }

        /// <summary>
        /// Belief the listener gains from hearing the rumour once (0..HearMax).
        /// <paramref name="tellerBelief"/> is how sure the teller is of what they meant to say.
        /// </summary>
        public static float HearStrength(Villager listener, Villager teller, Rumour r, ClaimDef claim, float tellerBelief)
        {
            float trust = listener.TrustIn(teller.Id);
            if (teller.Voice == Voice.Faithful) trust = Math.Max(trust, Tuning.FaithfulTrust);
            float s = Tuning.HearBase + Tuning.HearTrust * trust;
            s *= Lerp(Tuning.DoubterConviction, 1f, Clamp01(tellerBelief));
            s *= EarMultiplier(listener.Ear, claim, evidence: false);
            s *= SubjectMultiplier(listener, r, claim);
            return Math.Min(Math.Max(s, 0f), Tuning.HearMax);
        }

        /// <summary>Belief gained from seeing planted evidence for the rumour.</summary>
        public static float EvidenceStrength(Villager viewer, Rumour r, ClaimDef claim)
        {
            float s = Tuning.EvidenceStrength * EarMultiplier(viewer.Ear, claim, evidence: true);
            if (r.SubjectKind == SubjectKind.Person && r.Subject == viewer.Id) s *= Tuning.AboutSelfMultiplier;
            return Math.Min(s, Tuning.HearMax);
        }

        /// <summary>How the listener's Ear scales belief. Sceptics doubt talk but trust their eyes.</summary>
        public static float EarMultiplier(Ear ear, ClaimDef claim, bool evidence)
        {
            float m = ear switch
            {
                Ear.Gullible => Tuning.GullibleMultiplier,
                Ear.Sceptic => evidence ? 1f : Tuning.ScepticMultiplier,
                _ => 1f,
            };
            if (ear == Ear.Pious && claim.Supernatural) m *= Tuning.PiousSupernaturalMultiplier;
            return m;
        }

        /// <summary>Gossip about yourself barely lands; bad news about a friend is hard to believe, about a rival easy.</summary>
        public static float SubjectMultiplier(Villager listener, Rumour r, ClaimDef claim)
        {
            if (r.SubjectKind != SubjectKind.Person) return 1f;
            if (r.Subject == listener.Id) return Tuning.AboutSelfMultiplier;
            return AttitudeMultiplier(listener.TrustIn(r.Subject), claim.Valence);
        }

        public static float AttitudeMultiplier(float trustInSubject, int valence)
        {
            if (valence < 0) return Lerp(Tuning.BadNewsDisliked, Tuning.BadNewsLiked, trustInSubject);
            if (valence > 0) return Lerp(Tuning.GoodNewsDisliked, Tuning.GoodNewsLiked, trustInSubject);
            return 1f;
        }

        /// <summary>New belief after hearing something with the given strength.</summary>
        public static float Combine(float oldBelief, float strength) => oldBelief + (1f - oldBelief) * strength;

        /// <summary>A rumour becomes true at dawn when enough of the village believes it.</summary>
        public static bool ComesTrue(Rumour r, ClaimDef claim) =>
            !r.IsTrue && claim.CanComeTrue && r.Share >= Tuning.TrueAt;

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// How a villager's voice twists a story. Twisting voices always twist, the same way every
    /// time, so the player can use them on purpose. Only an original story can be twisted, so a
    /// story is at most the player's words plus a few clearly credited variants.
    /// </summary>
    public static class TwistRules
    {
        /// <summary>
        /// The (subject, claim) this teller turns the rumour into, or null if their voice leaves
        /// it alone. <paramref name="isPresent"/> says which villagers are still in the village.
        /// </summary>
        public static (string subject, string claim)? Twist(Villager teller, Rumour r, VillageDef village, Func<string, bool> isPresent)
        {
            if (r.IsVariant || r.SubjectKind == SubjectKind.Pip) return null;
            ClaimDef claim = village.Claims[r.Claim];
            string subject = r.Subject;
            string newClaim = r.Claim;
            switch (teller.Voice)
            {
                case Voice.Exaggerator:
                    newClaim = claim.Exaggerate;
                    break;
                case Voice.Pessimist:
                    newClaim = claim.Darker;
                    break;
                case Voice.Romantic:
                    if (r.SubjectKind == SubjectKind.Person && r.Claim != village.LoveClaim) newClaim = village.LoveClaim;
                    break;
                case Voice.Jealous:
                    if (r.SubjectKind == SubjectKind.Person && claim.Valence < 0)
                        foreach (string rival in teller.Rivals())
                            if (rival != subject && isPresent(rival)) { subject = rival; break; }
                    break;
                default:
                    return null;
            }
            if (string.IsNullOrEmpty(newClaim) || !village.Claims.TryGetValue(newClaim, out ClaimDef nc)) return null;
            if (!nc.AppliesTo(r.SubjectKind)) return null;
            if (subject == r.Subject && newClaim == r.Claim) return null;
            if (subject == teller.Id) return null;
            return (subject, newClaim);
        }
    }

    /// <summary>
    /// Reasons to stay. Nobody can be told to leave: each villager has a few reasons to stay,
    /// each broken by certain lies coming true, and they pack up when most are broken. Being in
    /// love adds one more reason, so a love story can backfire.
    /// </summary>
    public static class Reasons
    {
        public static List<ReasonState> Evaluate(string villagerId, VillageDef village, Func<string, bool> isTrue)
        {
            var list = new List<ReasonState>();
            if (!village.Reasons.TryGetValue(villagerId, out var defs)) return list;
            foreach (ReasonDef d in defs)
            {
                var s = new ReasonState { Id = d.Id };
                foreach (string key in d.BrokenBy)
                    if (isTrue(key)) { s.Broken = true; s.BrokenBy = key; break; }
                list.Add(s);
            }
            if (isTrue(Rumour.MakeKey(villagerId, village.LoveClaim)))
                list.Add(new ReasonState { Id = "love", IsLove = true });
            return list;
        }

        /// <summary>True when enough reasons are broken and they outnumber the intact ones.</summary>
        public static bool ShouldLeave(List<ReasonState> reasons)
        {
            int broken = 0;
            foreach (var r in reasons) if (r.Broken) broken++;
            return broken >= Tuning.LeaveAfterBroken && broken > reasons.Count - broken;
        }
    }
}

using System.Collections.Generic;

namespace SoTheySay.Gossip
{
    /// <summary>
    /// One claim about one subject, e.g. "manor:haunted". Every rumour belongs to a story
    /// (the whisper it came from) and is either that story's original wording or a variant
    /// produced by one twist.
    /// </summary>
    public sealed class Rumour
    {
        public string Key;
        public string Subject;
        public string Claim;
        public SubjectKind SubjectKind;
        /// <summary>Key of the original rumour of the story this belongs to (its own key for originals).</summary>
        public string Story;
        public bool IsVariant;
        /// <summary>Who twisted the story into this variant (null for originals).</summary>
        public string TwistedBy;
        public bool IsTrue;
        /// <summary>The dawn it came true (0 while it isn't).</summary>
        public int TrueSinceDay;
        /// <summary>Share of the village (not counting the subject) that believes it, as of the last count.</summary>
        public float Share;
        public int Believers;
        public int Population;

        public static string MakeKey(string subject, string claim) => subject + ":" + claim;
    }

    /// <summary>A villager's beliefs, trust and relationships while the game runs.</summary>
    public sealed class Villager
    {
        public readonly VillagerDef Def;
        public string Id => Def.Id;
        public Voice Voice => Def.Voice;
        public Ear Ear => Def.Ear;
        public bool Gone;

        /// <summary>Rumour key → belief from 0 to 1.</summary>
        internal readonly Dictionary<string, float> Beliefs = new();
        /// <summary>Rumour key → conversations in which they'll still lead with it.</summary>
        internal readonly Dictionary<string, int> Eager = new();
        /// <summary>"listener|rumour key" for stories already told to someone.</summary>
        internal readonly HashSet<string> Told = new();
        /// <summary>Rumour keys Pip has whispered to this villager.</summary>
        internal readonly HashSet<string> HeardFromPip = new();
        /// <summary>Rumour keys whose evidence this villager has seen today.</summary>
        internal readonly HashSet<string> EvidenceSeenToday = new();
        /// <summary>Other villager id → trust from 0 to 1.</summary>
        internal readonly Dictionary<string, float> Trust = new();
        internal readonly Dictionary<string, Relation> Relations = new();
        /// <summary>Reason ids already announced as broken.</summary>
        internal readonly HashSet<string> BrokenReasons = new();

        public Villager(VillagerDef def) { Def = def; }

        public float Belief(string key) => Beliefs.TryGetValue(key, out float b) ? b : 0f;
        public bool Believes(string key) => Belief(key) >= Tuning.BelieverAt;
        public int EagerFor(string key) => Eager.TryGetValue(key, out int n) ? n : 0;
        public float TrustIn(string otherId) => Trust.TryGetValue(otherId, out float t) ? t : Tuning.DefaultTrust;
        public bool Likes(string otherId) => TrustIn(otherId) > Tuning.LikesAbove;

        /// <summary>Rivals, sorted by id so "who gets blamed" is always the same.</summary>
        public List<string> Rivals()
        {
            var list = new List<string>();
            foreach (var kv in Relations)
                if (kv.Value == Relation.Rival) list.Add(kv.Key);
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }

        /// <summary>Every rumour key this villager has any belief in.</summary>
        public IEnumerable<string> KnownRumours => Beliefs.Keys;
    }

    public enum HopKind
    {
        /// <summary>Pip whispered to a villager.</summary>
        Whisper,
        /// <summary>One villager told another in a conversation.</summary>
        Chat,
        /// <summary>A villager saw planted evidence.</summary>
        Evidence,
        /// <summary>A villager caught Pip and started the rumour about Pip.</summary>
        Caught,
    }

    /// <summary>
    /// One step of a rumour reaching someone. The presentation turns each hop into the
    /// rumour's doodle hopping onto a villager's head.
    /// </summary>
    public sealed class Hop
    {
        public HopKind Kind;
        public int Day;
        /// <summary>Who told it (null for Pip's whispers and for evidence).</summary>
        public string Teller;
        public string Listener;
        /// <summary>What the listener heard.</summary>
        public string Heard;
        /// <summary>What the teller meant to say (differs from <see cref="Heard"/> when twisted).</summary>
        public string Meant;
        public float BeliefBefore;
        public float BeliefAfter;
        public bool IsTwist => Heard != Meant;
        /// <summary>The listener crossed into believing it with this hop.</summary>
        public bool Convinced => BeliefBefore < Tuning.BelieverAt && BeliefAfter >= Tuning.BelieverAt;

        public override string ToString() =>
            $"d{Day} {Kind} {Teller ?? "Pip"}→{Listener}: {Heard}{(IsTwist ? " (twisted from " + Meant + ")" : "")} {BeliefBefore:0.00}→{BeliefAfter:0.00}";
    }

    /// <summary>The state of one reason to stay.</summary>
    public sealed class ReasonState
    {
        public string Id;
        public bool Broken;
        /// <summary>The true rumour that broke it (null while intact).</summary>
        public string BrokenBy;
        /// <summary>True for the extra reason love adds; it can't be broken.</summary>
        public bool IsLove;
    }

    /// <summary>What happened at one dawn.</summary>
    public sealed class DawnReport
    {
        /// <summary>The day that just ended.</summary>
        public int Day;
        /// <summary>Rumours that came true this dawn: the transformations to show.</summary>
        public readonly List<string> BecameTrue = new();
        /// <summary>Rumours fading: under the fade share, forgotten fast.</summary>
        public readonly List<string> Fading = new();
        /// <summary>(villager, reason id, rumour key) for each reason that broke this dawn.</summary>
        public readonly List<(string villager, string reason, string brokenBy)> ReasonsBroken = new();
        /// <summary>Villagers who packed up and left this dawn.</summary>
        public readonly List<string> Left = new();
    }

    public enum WhisperResult
    {
        /// <summary>The villager took it in.</summary>
        Ok,
        UnknownVillager,
        /// <summary>The villager has left the village.</summary>
        Gone,
        UnknownSubject,
        UnknownClaim,
        /// <summary>The claim can't be made about that subject.</summary>
        DoesNotApply,
        /// <summary>Nobody believes a rumour about themselves; Pip doesn't try.</summary>
        AboutThemselves,
        /// <summary>Pip already told them this.</summary>
        AlreadyTold,
        /// <summary>They believe Pip's up to something and won't listen.</summary>
        DistrustsPip,
        /// <summary>Pip told them the opposite before: caught! They start the rumour about Pip.</summary>
        Contradiction,
        /// <summary>It's already true; there's nothing to whisper.</summary>
        AlreadyTrue,
    }
}

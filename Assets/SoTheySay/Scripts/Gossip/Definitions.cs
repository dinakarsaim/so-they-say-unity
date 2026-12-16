using System.Collections.Generic;

namespace SoTheySay.Gossip
{
    /// <summary>How a villager passes stories on. Each is a rule the player can learn.</summary>
    public enum Voice
    {
        /// <summary>Tells everyone, word for word, two stories a chat.</summary>
        Gossip,
        /// <summary>Never passes anything on.</summary>
        Secretive,
        /// <summary>Repeats exactly, and everyone trusts them for it.</summary>
        Faithful,
        /// <summary>Always makes a story bigger, if it can be.</summary>
        Exaggerator,
        /// <summary>Always makes a story darker, if it can be.</summary>
        Pessimist,
        /// <summary>Always turns a story about someone into a love story.</summary>
        Romantic,
        /// <summary>Always pins bad news on their rival instead.</summary>
        Jealous,
    }

    /// <summary>How a villager believes what they hear.</summary>
    public enum Ear
    {
        LevelHeaded,
        /// <summary>Believes almost anything.</summary>
        Gullible,
        /// <summary>Hard to convince by talk; convinced by evidence.</summary>
        Sceptic,
        /// <summary>Quick to believe in curses, blessings and ghosts.</summary>
        Pious,
    }

    public enum Relation { Family, Friend, Rival, Crush }

    /// <summary>What a rumour is about.</summary>
    public enum SubjectKind { Person, Place, Pip }

    /// <summary>What kind of subject a claim can be made about.</summary>
    public enum ClaimTarget { Person, Place, Both, Pip }

    /// <summary>
    /// A kind of lie, e.g. "is haunted" or "has a cursed hat". A rumour is a claim about one
    /// subject. Twists map one claim to another, so each twist is predictable.
    /// </summary>
    public sealed class ClaimDef
    {
        public string Id;
        public ClaimTarget Target;
        /// <summary>-1 bad news, 0 neutral, 1 good news.</summary>
        public int Valence;
        /// <summary>How eagerly it's repeated (0..1).</summary>
        public float Juicy = 0.5f;
        public bool Supernatural;
        /// <summary>What an Exaggerator turns it into (null = nothing).</summary>
        public string Exaggerate;
        /// <summary>What a Pessimist turns it into (null = nothing).</summary>
        public string Darker;
        /// <summary>Claims that hearing this one weakens, and that Pip can't also tell the same person.</summary>
        public string[] Opposites = new string[0];
        /// <summary>False for rumours that never come true at dawn (the rumour about Pip).</summary>
        public bool CanComeTrue = true;

        public bool AppliesTo(SubjectKind kind) => Target switch
        {
            ClaimTarget.Both => kind == SubjectKind.Person || kind == SubjectKind.Place,
            ClaimTarget.Person => kind == SubjectKind.Person,
            ClaimTarget.Place => kind == SubjectKind.Place,
            ClaimTarget.Pip => kind == SubjectKind.Pip,
            _ => false,
        };
    }

    /// <summary>A villager's identity and daily routine.</summary>
    public sealed class VillagerDef
    {
        public string Id;
        public string Name;
        public Voice Voice;
        public Ear Ear;
        /// <summary>Where they are in each block of the day (see <see cref="DayRunner.Blocks"/>).</summary>
        public string[] Routine = new string[0];
    }

    /// <summary>One reason a villager stays; broken when any of its lies is true.</summary>
    public sealed class ReasonDef
    {
        public string Id;
        /// <summary>Rumour keys ("subject:claim"); any one being true breaks the reason.</summary>
        public string[] BrokenBy = new string[0];
    }

    public sealed class RelationDef
    {
        public string A, B;
        public Relation Kind;
        public RelationDef(string a, string b, Relation kind) { A = a; B = b; Kind = kind; }
    }

    /// <summary>
    /// Everything authored about a village: claims, villagers, places, relationships and
    /// reasons to stay. Pure data; <see cref="GossipSim"/> runs it.
    /// </summary>
    public sealed class VillageDef
    {
        public readonly Dictionary<string, ClaimDef> Claims = new();
        public readonly List<VillagerDef> Villagers = new();
        /// <summary>Places rumours can be about and villagers can be at.</summary>
        public readonly List<string> Places = new();
        public readonly List<RelationDef> Relations = new();
        /// <summary>Villager id → reasons to stay. Villagers without an entry never leave.</summary>
        public readonly Dictionary<string, List<ReasonDef>> Reasons = new();
        /// <summary>The claim that, when true about someone, gives them one more reason to stay.</summary>
        public string LoveClaim = "in_love";
        /// <summary>The claim the village makes about Pip when Pip gets caught.</summary>
        public string CaughtClaim = "fibber";

        public const string PipId = "pip";

        public void AddClaim(ClaimDef c) => Claims[c.Id] = c;
    }
}

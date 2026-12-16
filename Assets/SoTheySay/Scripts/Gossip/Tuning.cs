namespace SoTheySay.Gossip
{
    /// <summary>
    /// Every tunable number in the gossip rules, so balance changes never mean hunting through
    /// logic. The strategy tests (Tests/EditMode/StrategyTests.cs) guard how the game feels:
    /// change a number, then run the tests.
    /// </summary>
    public static class Tuning
    {
        // ------------------------------------------------------------------ Pip's whispers
        /// <summary>A whisper is only overheard: the listener half-believes it, and only a
        /// second source (another villager or evidence) convinces them.</summary>
        public const float WhisperBelief = 0.3f;
        /// <summary>The whispered villager leads with the story in this many conversations.</summary>
        public const int WhisperEagerChats = 3;

        // ------------------------------------------------------------------ sharing
        /// <summary>Villagers repeat stories they believe at least this much (or are eager to tell).</summary>
        public const float ShareAt = 0.45f;
        /// <summary>Stories a teller passes on per conversation, by voice. Secretive never tells.</summary>
        public const int StoriesPerChat = 1;
        public const int GossipStoriesPerChat = 2;
        /// <summary>Weighting when a teller picks what to bring up.</summary>
        public const float EagerWeight = 4f;
        public const float BadNewsAboutListenersFriendWeight = 0.4f;

        // ------------------------------------------------------------------ believing
        /// <summary>Belief gained from one hearing = (HearBase + HearTrust * trust) * modifiers.</summary>
        public const float HearBase = 0.10f;
        public const float HearTrust = 0.32f;
        public const float HearMax = 0.9f;
        /// <summary>People are only as convincing as they are convinced: a teller who barely
        /// believes the story is this persuasive, rising to 1 for a teller who is certain.</summary>
        public const float DoubterConviction = 0.75f;
        public const float GullibleMultiplier = 1.3f;
        public const float ScepticMultiplier = 0.6f;
        public const float PiousSupernaturalMultiplier = 1.4f;
        /// <summary>Bad news about someone the listener likes lands softly; about a rival, hard.</summary>
        public const float BadNewsLiked = 0.4f;
        public const float BadNewsDisliked = 1.35f;
        public const float GoodNewsLiked = 1.3f;
        public const float GoodNewsDisliked = 0.7f;
        /// <summary>People hardly believe gossip about themselves.</summary>
        public const float AboutSelfMultiplier = 0.1f;
        /// <summary>Hearing X weakens belief in its opposites by up to this share of the strength.</summary>
        public const float OppositeErosion = 0.7f;

        // ------------------------------------------------------------------ evidence
        /// <summary>Belief gained from seeing planted evidence. Sceptics count it fully:
        /// seeing is believing, which makes evidence the way to reach them. Lowered from 0.4 (and
        /// HearBase from 0.18) for the v0.10 map, where a meeting every block (and the evening
        /// gathering of four) means more conversations: no single action may land a lie alone.</summary>
        public const float EvidenceStrength = 0.3f;

        // ------------------------------------------------------------------ trust
        public const float DefaultTrust = 0.5f;
        /// <summary>Everyone trusts a Faithful villager at least this much.</summary>
        public const float FaithfulTrust = 0.75f;
        public const float FamilyTrust = 0.9f;
        public const float FriendTrust = 0.8f;
        public const float RivalTrust = 0.15f;
        public const float CrushTrust = 0.85f;
        /// <summary>Trust above this means "likes".</summary>
        public const float LikesAbove = 0.75f;

        // ------------------------------------------------------------------ getting caught
        /// <summary>How sure the villager who catches Pip is that "Pip's up to something".</summary>
        public const float CaughtBelief = 0.9f;
        public const int CaughtEagerChats = 3;

        // ------------------------------------------------------------------ dawn
        /// <summary>Personal belief needed to count as a believer.</summary>
        public const float BelieverAt = 0.5f;
        /// <summary>Share of the village (not counting the subject) believing at dawn that makes it real.</summary>
        public const float TrueAt = 0.6f;
        /// <summary>Below this share at dawn a story is fading and is forgotten fast.</summary>
        public const float FadeAt = 0.3f;
        /// <summary>Each night beliefs in stories that aren't true are multiplied by this...</summary>
        public const float NightFade = 0.85f;
        /// <summary>...or by this when the story is fading.</summary>
        public const float FadingNightFade = 0.6f;
        public const float ForgetBelow = 0.05f;

        // ------------------------------------------------------------------ reasons to stay
        /// <summary>A villager leaves when at least this many reasons are broken and broken
        /// reasons outnumber intact ones.</summary>
        public const int LeaveAfterBroken = 2;
    }
}

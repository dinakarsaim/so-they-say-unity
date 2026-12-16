namespace SoTheySay.Gossip
{
    /// <summary>
    /// The vertical slice's village as data: five villagers, their routines and relationships,
    /// the comic lie library and Crump's reasons to stay. A first draft in code; it moves to data
    /// files when the content formats are designed (roadmap step 4).
    /// </summary>
    public static class SliceVillage
    {
        public static VillageDef Create()
        {
            var v = new VillageDef();
            v.Places.AddRange(new[] { "bakery", "tea", "well", "manor", "shrine", "fields" });

            // Lies: absurd, physical, harmless. Each one needs a transformation for when it comes true.
            v.AddClaim(new ClaimDef { Id = "haunted", Target = ClaimTarget.Place, Valence = -1, Juicy = 0.85f, Supernatural = true,
                Exaggerate = "cursed", Darker = "cursed", Opposites = new[] { "blessed" } });
            v.AddClaim(new ClaimDef { Id = "sinking", Target = ClaimTarget.Place, Valence = -1, Juicy = 0.7f });
            v.AddClaim(new ClaimDef { Id = "blessed", Target = ClaimTarget.Place, Valence = 1, Juicy = 0.5f, Supernatural = true,
                Darker = "haunted", Opposites = new[] { "haunted", "cursed" } });
            v.AddClaim(new ClaimDef { Id = "cursed", Target = ClaimTarget.Both, Valence = -1, Juicy = 0.9f, Supernatural = true,
                Opposites = new[] { "blessed", "lucky" } });
            v.AddClaim(new ClaimDef { Id = "hat_cursed", Target = ClaimTarget.Person, Valence = -1, Juicy = 0.8f, Supernatural = true,
                Exaggerate = "cursed", Darker = "cursed", Opposites = new[] { "lucky" } });
            v.AddClaim(new ClaimDef { Id = "moustache_wig", Target = ClaimTarget.Person, Valence = -1, Juicy = 0.75f });
            v.AddClaim(new ClaimDef { Id = "fairy_gold", Target = ClaimTarget.Person, Valence = -1, Juicy = 0.8f, Supernatural = true,
                Darker = "cursed" });
            v.AddClaim(new ClaimDef { Id = "lucky", Target = ClaimTarget.Person, Valence = 1, Juicy = 0.5f, Supernatural = true,
                Darker = "hat_cursed", Opposites = new[] { "cursed", "hat_cursed" } });
            v.AddClaim(new ClaimDef { Id = "in_love", Target = ClaimTarget.Person, Valence = 1, Juicy = 0.95f });
            v.AddClaim(new ClaimDef { Id = "fibber", Target = ClaimTarget.Pip, Valence = -1, Juicy = 1f, CanComeTrue = false });

            // Routines: morning, midday, afternoon, evening (docs/MAP-SLICE.md section 5). One meeting
            // every block: the bakery door in the morning, tea and the well at midday, the shrine in
            // the afternoon, and everyone but Crump on the green in the evening.
            v.Villagers.Add(new VillagerDef { Id = "pell", Name = "Nana Pell", Voice = Voice.Exaggerator, Ear = Ear.LevelHeaded,
                Routine = new[] { "bakery", "bakery", "shrine", "well" } });
            v.Villagers.Add(new VillagerDef { Id = "crump", Name = "Crump", Voice = Voice.Jealous, Ear = Ear.Sceptic,
                Routine = new[] { "manor", "tea", "well", "manor" } });
            v.Villagers.Add(new VillagerDef { Id = "juno", Name = "Juno", Voice = Voice.Gossip, Ear = Ear.LevelHeaded,
                Routine = new[] { "bakery", "tea", "tea", "well" } });
            v.Villagers.Add(new VillagerDef { Id = "hollis", Name = "Hollis", Voice = Voice.Exaggerator, Ear = Ear.Gullible,
                Routine = new[] { "fields", "well", "shrine", "well" } });
            v.Villagers.Add(new VillagerDef { Id = "wren", Name = "Wren", Voice = Voice.Faithful, Ear = Ear.Pious,
                Routine = new[] { "shrine", "well", "shrine", "well" } });

            v.Relations.Add(new RelationDef("pell", "juno", Relation.Friend));
            v.Relations.Add(new RelationDef("pell", "wren", Relation.Friend));
            v.Relations.Add(new RelationDef("pell", "crump", Relation.Rival));
            v.Relations.Add(new RelationDef("hollis", "crump", Relation.Rival));

            // Crump stays for his rent, his standing and his manor. Break two and he leaves.
            // Each reason has its own lies, so one story (even twisted) can't break two.
            v.Reasons["crump"] = new System.Collections.Generic.List<ReasonDef>
            {
                new() { Id = "rent", BrokenBy = new[] { "crump:fairy_gold" } },
                new() { Id = "standing", BrokenBy = new[] { "crump:hat_cursed", "crump:moustache_wig", "crump:cursed" } },
                new() { Id = "manor", BrokenBy = new[] { "manor:haunted", "manor:sinking", "manor:cursed" } },
            };
            return v;
        }
    }
}

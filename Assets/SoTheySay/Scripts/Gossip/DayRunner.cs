using System.Collections.Generic;

namespace SoTheySay.Gossip
{
    /// <summary>Something Pip does during a block of the day, for headless runs.</summary>
    public sealed class PipAction
    {
        public enum ActionKind { Whisper, PlantEvidence }

        public ActionKind Kind;
        /// <summary>Block of the day (0 = morning … <see cref="DayRunner.Blocks"/> - 1 = evening).</summary>
        public int Block;
        /// <summary>The villager whispered to, or the place where evidence is planted.</summary>
        public string Target;
        public string Subject;
        public string Claim;

        public static PipAction Whisper(int block, string villager, string subject, string claim) =>
            new() { Kind = ActionKind.Whisper, Block = block, Target = villager, Subject = subject, Claim = claim };

        /// <summary>Evidence planted at a place stays for the rest of the day; everyone there sees it.</summary>
        public static PipAction Evidence(int block, string place, string subject, string claim) =>
            new() { Kind = ActionKind.PlantEvidence, Block = block, Target = place, Subject = subject, Claim = claim };
    }

    /// <summary>
    /// Plays whole days without the 3D world, from villagers' routines: the day is split into
    /// blocks; in each block Pip's actions happen, then everyone at the same place chats with
    /// everyone else there once, in a fixed order. Used by the strategy tests, and as the
    /// reference for what the real village does.
    /// </summary>
    public static class DayRunner
    {
        /// <summary>Morning, midday, afternoon, evening.</summary>
        public const int Blocks = 4;

        /// <summary>Plays the current day with Pip's actions, then dawn.</summary>
        public static DawnReport RunDay(GossipSim sim, IEnumerable<PipAction> actions = null)
        {
            var byBlock = new List<PipAction>[Blocks];
            for (int i = 0; i < Blocks; i++) byBlock[i] = new List<PipAction>();
            if (actions != null)
                foreach (PipAction a in actions)
                    if (a.Block >= 0 && a.Block < Blocks) byBlock[a.Block].Add(a);

            var evidence = new List<PipAction>();
            for (int block = 0; block < Blocks; block++)
            {
                foreach (PipAction a in byBlock[block])
                {
                    if (a.Kind == PipAction.ActionKind.Whisper) sim.Whisper(a.Target, a.Subject, a.Claim);
                    else evidence.Add(a);
                }

                var at = WhereEveryoneIs(sim, block);
                foreach (PipAction e in evidence)
                    if (at.TryGetValue(e.Target, out var viewers))
                        foreach (string v in viewers) sim.SeeEvidence(v, e.Subject, e.Claim);

                foreach (var kv in at)
                {
                    List<string> group = kv.Value;
                    for (int i = 0; i < group.Count; i++)
                        for (int j = i + 1; j < group.Count; j++)
                            sim.Converse(group[i], group[j]);
                }
            }
            return sim.Dawn();
        }

        /// <summary>Place → present villagers there in this block, places and villagers in a fixed order.</summary>
        public static SortedDictionary<string, List<string>> WhereEveryoneIs(GossipSim sim, int block)
        {
            var at = new SortedDictionary<string, List<string>>(System.StringComparer.Ordinal);
            foreach (Villager v in sim.Villagers)
            {
                if (v.Gone || v.Def.Routine.Length == 0) continue;
                string place = v.Def.Routine[block % v.Def.Routine.Length];
                if (!at.TryGetValue(place, out var list)) at[place] = list = new List<string>();
                list.Add(v.Id);
            }
            foreach (var list in at.Values) list.Sort(System.StringComparer.Ordinal);
            return at;
        }
    }
}

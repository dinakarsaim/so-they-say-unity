using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SoTheySay.Gossip.Tests
{
    /// <summary>
    /// Strategy tests: play whole days of the slice village with fixed plans and check the game
    /// feels right. Lazy play fails, Pip doing the work lands a lie on day one, no single story
    /// wins, several routes do, twists are predictable tools, and getting caught is temporary.
    /// The rules are deterministic, so these are exact.
    /// </summary>
    public class StrategyTests
    {
        const int Morning = 0, Midday = 1, Afternoon = 2;

        /// <summary>
        /// "Doing the work" for one lie: whisper it to Juno (the gossip) and Wren (whom everyone
        /// trusts) first thing, then plant evidence at the tea stall, where the afternoon crowd is.
        /// </summary>
        static List<PipAction> Work(string subject, string claim) => new()
        {
            PipAction.Whisper(Morning, "juno", subject, claim),
            PipAction.Whisper(Morning, "wren", subject, claim),
            PipAction.Evidence(Afternoon, "tea", subject, claim),
        };

        static void Describe(GossipSim sim, string key)
        {
            var r = sim.Rumour(key);
            string beliefs = string.Join(", ", sim.Villagers.Select(v => $"{v.Id} {v.Belief(key):0.00}"));
            TestContext.WriteLine($"{key}: share {r?.Share:0.00} ({r?.Believers}/{r?.Population}), true={r?.IsTrue}; {beliefs}");
        }

        // ------------------------------------------------------------------ pace

        [Test]
        public void ALazyWhisperDoesNotComeTrueOvernight()
        {
            var sim = new GossipSim(SliceVillage.Create());
            var dawn = DayRunner.RunDay(sim, new[] { PipAction.Whisper(Morning, "juno", "crump", "hat_cursed") });
            Describe(sim, "crump:hat_cursed");
            CollectionAssert.DoesNotContain(dawn.BecameTrue, "crump:hat_cursed");
        }

        /// <summary>
        /// Lazy play fails: no single whisper or poster, to anyone, anywhere, at any time of day,
        /// makes any of Crump's lies come true overnight on its own.
        /// </summary>
        [Test]
        public void NoSingleActionLandsALie()
        {
            string[] villagers = { "pell", "juno", "crump", "hollis", "wren" };
            string[] places = { "bakery", "tea", "well", "manor", "shrine", "fields" };
            var landed = new List<string>();
            foreach (string key in new[] { "manor:haunted", "manor:sinking", "crump:hat_cursed", "crump:moustache_wig", "crump:fairy_gold" })
            {
                string subject = key.Split(':')[0], claim = key.Split(':')[1];
                for (int block = 0; block < DayRunner.Blocks; block++)
                {
                    foreach (string v in villagers)
                    {
                        var sim = new GossipSim(SliceVillage.Create());
                        DayRunner.RunDay(sim, new[] { PipAction.Whisper(block, v, subject, claim) });
                        if (sim.IsTrue(key)) landed.Add($"whisper {v} in block {block}: {key}");
                    }
                    foreach (string p in places)
                    {
                        var sim = new GossipSim(SliceVillage.Create());
                        DayRunner.RunDay(sim, new[] { PipAction.Evidence(block, p, subject, claim) });
                        if (sim.IsTrue(key)) landed.Add($"poster at {p} in block {block}: {key}");
                    }
                }
            }
            CollectionAssert.IsEmpty(landed);
        }

        /// <summary>
        /// The first-timer's morning from docs/MAP-SLICE.md section 8: post the haunted manor on the
        /// green's board while it's empty, and tell Juno at the bakery door. That lands on day one.
        /// </summary>
        [Test]
        public void TheFirstMorningPlanLands()
        {
            var sim = new GossipSim(SliceVillage.Create());
            var dawn = DayRunner.RunDay(sim, new[]
            {
                PipAction.Evidence(Morning, "well", "manor", "haunted"),
                PipAction.Whisper(Morning, "juno", "manor", "haunted"),
            });
            Describe(sim, "manor:haunted");
            CollectionAssert.Contains(dawn.BecameTrue, "manor:haunted");
        }

        [Test]
        public void DoingTheWorkLandsALieOnDayOne()
        {
            var sim = new GossipSim(SliceVillage.Create());
            var dawn = DayRunner.RunDay(sim, Work("crump", "hat_cursed"));
            Describe(sim, "crump:hat_cursed");
            CollectionAssert.Contains(dawn.BecameTrue, "crump:hat_cursed");
            CollectionAssert.Contains(dawn.ReasonsBroken, ("crump", "standing", "crump:hat_cursed"));
        }

        [Test]
        public void EveryKindOfLieCanLandOnDayOne([Values("hat_cursed", "moustache_wig", "fairy_gold")] string personClaim)
        {
            var sim = new GossipSim(SliceVillage.Create());
            var dawn = DayRunner.RunDay(sim, Work("crump", personClaim));
            Describe(sim, "crump:" + personClaim);
            CollectionAssert.Contains(dawn.BecameTrue, "crump:" + personClaim);
        }

        [Test]
        public void PlaceLiesCanLandOnDayOne([Values("haunted", "sinking")] string placeClaim)
        {
            var sim = new GossipSim(SliceVillage.Create());
            var dawn = DayRunner.RunDay(sim, Work("manor", placeClaim));
            Describe(sim, "manor:" + placeClaim);
            CollectionAssert.Contains(dawn.BecameTrue, "manor:" + placeClaim);
        }

        /// <summary>
        /// Not a pass/fail test: a report of which day-one plans land a lie, to tune against.
        /// Read it in the test output after changing any number in <see cref="Tuning"/>.
        /// </summary>
        [Test]
        public void BalanceReport()
        {
            var plans = new (string name, List<PipAction> plan)[]
            {
                ("whisper Juno", new() { PipAction.Whisper(Morning, "juno", "crump", "hat_cursed") }),
                ("whisper Wren", new() { PipAction.Whisper(Morning, "wren", "crump", "hat_cursed") }),
                ("evidence at tea", new() { PipAction.Evidence(Afternoon, "tea", "crump", "hat_cursed") }),
                ("whisper Juno + Wren", new() { PipAction.Whisper(Morning, "juno", "crump", "hat_cursed"),
                    PipAction.Whisper(Morning, "wren", "crump", "hat_cursed") }),
                ("whisper Juno + evidence", new() { PipAction.Whisper(Morning, "juno", "crump", "hat_cursed"),
                    PipAction.Evidence(Afternoon, "tea", "crump", "hat_cursed") }),
                ("whisper Wren + evidence", new() { PipAction.Whisper(Morning, "wren", "crump", "hat_cursed"),
                    PipAction.Evidence(Afternoon, "tea", "crump", "hat_cursed") }),
                ("whisper everyone", new() { PipAction.Whisper(Morning, "juno", "crump", "hat_cursed"),
                    PipAction.Whisper(Morning, "wren", "crump", "hat_cursed"), PipAction.Whisper(Morning, "hollis", "crump", "hat_cursed"),
                    PipAction.Whisper(Morning, "pell", "crump", "hat_cursed") }),
                ("the work (Juno + Wren + evidence)", Work("crump", "hat_cursed")),
            };
            foreach (var (name, plan) in plans)
            {
                var sim = new GossipSim(SliceVillage.Create());
                var dawn = DayRunner.RunDay(sim, plan);
                var r = sim.Rumour("crump:hat_cursed");
                TestContext.WriteLine($"{name,-36} → {(dawn.BecameTrue.Contains("crump:hat_cursed") ? "TRUE " : "no   ")} " +
                                      $"{r.Believers}/{r.Population} believed at dawn");
            }
        }

        [Test]
        public void SomethingHappensInTheFirstBlock()
        {
            // Every action gets a reaction: Pip's first whisper is a hop the player sees at once.
            var sim = new GossipSim(SliceVillage.Create());
            Assert.AreEqual(WhisperResult.Ok, sim.Whisper("juno", "crump", "hat_cursed"));
            Assert.AreEqual(1, sim.Hops.Count);
        }

        // ------------------------------------------------------------------ no dominant strategy

        [Test]
        public void OneStoryAloneNeverDrivesCrumpOut()
        {
            var sim = new GossipSim(SliceVillage.Create());
            for (int day = 0; day < 6; day++)
            {
                var plan = Work("crump", "hat_cursed");
                plan.Add(PipAction.Whisper(Morning, "hollis", "crump", "hat_cursed"));
                plan.Add(PipAction.Whisper(Morning, "pell", "crump", "hat_cursed"));
                DayRunner.RunDay(sim, plan);
            }
            TestContext.WriteLine("true: " + string.Join(", ", sim.Rumours.Where(r => r.IsTrue).Select(r => r.Key)));
            Assert.IsTrue(sim.IsPresent("crump"), "one reason broken (even by a story and its twists) isn't enough");
        }

        static IEnumerable<TestCaseData> Routes()
        {
            yield return new TestCaseData("crump", "hat_cursed", "manor", "haunted").SetName("Route: cursed hat, then haunted manor");
            yield return new TestCaseData("crump", "fairy_gold", "manor", "sinking").SetName("Route: fairy gold, then sinking manor");
            yield return new TestCaseData("crump", "moustache_wig", "crump", "fairy_gold").SetName("Route: wig, then fairy gold");
        }

        [TestCaseSource(nameof(Routes))]
        public void SeveralRoutesDriveCrumpOutInTwoDays(string s1, string c1, string s2, string c2)
        {
            var sim = new GossipSim(SliceVillage.Create());
            DayRunner.RunDay(sim, Work(s1, c1));
            Describe(sim, Rumour.MakeKey(s1, c1));
            var dawn = DayRunner.RunDay(sim, Work(s2, c2));
            Describe(sim, Rumour.MakeKey(s2, c2));
            CollectionAssert.Contains(dawn.Left, "crump");
        }

        // ------------------------------------------------------------------ twists are tools

        [Test]
        public void HollisAlwaysMakesItBigger()
        {
            var sim = new GossipSim(SliceVillage.Create());
            DayRunner.RunDay(sim, new[] { PipAction.Whisper(Morning, "hollis", "crump", "hat_cursed") });
            var told = sim.Hops.Where(h => h.Teller == "hollis" && h.Kind == HopKind.Chat).ToList();
            foreach (var h in told) TestContext.WriteLine(h);
            Assert.IsNotEmpty(told, "Hollis passes it on");
            Assert.IsTrue(told.All(h => h.Heard == "crump:cursed" && h.Meant == "crump:hat_cursed"),
                "every telling by the Exaggerator is the bigger version");
        }

        [Test]
        public void TheSamePlanAlwaysPlaysOutTheSameWay()
        {
            string Play()
            {
                var sim = new GossipSim(SliceVillage.Create());
                DayRunner.RunDay(sim, Work("crump", "hat_cursed"));
                DayRunner.RunDay(sim, Work("manor", "haunted"));
                return string.Join("\n", sim.Hops);
            }
            Assert.AreEqual(Play(), Play());
        }

        // ------------------------------------------------------------------ getting caught

        [Test]
        public void GettingCaughtSpreadsARumourAboutPipThatFades()
        {
            var sim = new GossipSim(SliceVillage.Create());
            sim.CatchPip("juno");
            Assert.AreEqual(WhisperResult.DistrustsPip, sim.Whisper("juno", "crump", "hat_cursed"));
            DayRunner.RunDay(sim);
            Describe(sim, sim.PipRumourKey);
            Assert.IsTrue(sim.Hops.Any(h => h.Teller == "juno" && h.Heard == sim.PipRumourKey && h.Kind == HopKind.Chat),
                "the village gossips about Pip by the same rules");
            Assert.IsFalse(sim.IsTrue(sim.PipRumourKey), "the rumour about Pip never comes true");

            DayRunner.RunDay(sim);
            DayRunner.RunDay(sim);
            Describe(sim, sim.PipRumourKey);
            Assert.IsFalse(sim.Villagers.Any(v => sim.DistrustsPip(v.Id)), "left alone, it fades within a few days");
        }

        // ------------------------------------------------------------------ what comes true stays

        [Test]
        public void WhatComesTrueStaysTrue()
        {
            var sim = new GossipSim(SliceVillage.Create());
            DayRunner.RunDay(sim, Work("manor", "haunted"));
            Assert.IsTrue(sim.IsTrue("manor:haunted"));
            for (int i = 0; i < 5; i++) DayRunner.RunDay(sim);
            Assert.IsTrue(sim.IsTrue("manor:haunted"));
            Assert.AreEqual(WhisperResult.AlreadyTrue, sim.Whisper("juno", "manor", "haunted"));
        }
    }
}

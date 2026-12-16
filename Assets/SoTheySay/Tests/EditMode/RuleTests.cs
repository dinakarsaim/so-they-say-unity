using System.Collections.Generic;
using NUnit.Framework;

namespace SoTheySay.Gossip.Tests
{
    /// <summary>Unit tests for the pure rules: believing, twisting and reasons to stay.</summary>
    public class RuleTests
    {
        static VillageDef TinyVillage()
        {
            var v = SliceVillage.Create();
            v.Villagers.Clear();
            v.Relations.Clear();
            v.Reasons.Clear();
            foreach (var (id, voice, ear) in new[]
                     {
                         ("ada", Voice.Gossip, Ear.LevelHeaded), ("bo", Voice.Secretive, Ear.LevelHeaded),
                         ("cy", Voice.Faithful, Ear.LevelHeaded), ("di", Voice.Exaggerator, Ear.Gullible),
                         ("ed", Voice.Romantic, Ear.Sceptic), ("fi", Voice.Jealous, Ear.Pious),
                         ("gus", Voice.Pessimist, Ear.LevelHeaded), ("hal", Voice.Faithful, Ear.LevelHeaded),
                     })
                v.Villagers.Add(new VillagerDef { Id = id, Name = id, Voice = voice, Ear = ear });
            v.Relations.Add(new RelationDef("fi", "gus", Relation.Rival));
            v.Relations.Add(new RelationDef("ada", "hal", Relation.Friend));
            return v;
        }

        // ------------------------------------------------------------------ believing

        [Test]
        public void CombineMovesTowardCertaintyAndNeverPastIt()
        {
            Assert.AreEqual(0.3f, BeliefRules.Combine(0f, 0.3f), 1e-5);
            Assert.AreEqual(0.65f, BeliefRules.Combine(0.5f, 0.3f), 1e-5);
            Assert.LessOrEqual(BeliefRules.Combine(0.99f, 0.9f), 1f);
        }

        [Test]
        public void ScepticsDoubtTalkButTrustTheirEyes()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("ada", "well", "sinking");
            var r = sim.Rumour("well:sinking");
            var claim = sim.Village.Claims["sinking"];
            float sceptic = BeliefRules.HearStrength(sim.Get("ed"), sim.Get("ada"), r, claim, 1f);
            float levelHeaded = BeliefRules.HearStrength(sim.Get("gus"), sim.Get("ada"), r, claim, 1f);
            Assert.Less(sceptic, levelHeaded, "sceptics believe talk less");
            Assert.AreEqual(BeliefRules.EvidenceStrength(sim.Get("gus"), r, claim),
                BeliefRules.EvidenceStrength(sim.Get("ed"), r, claim), 1e-5, "but evidence moves them fully");
        }

        [Test]
        public void PiousBelieveGhostsMoreThanOtherNews()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("ada", "well", "haunted");
            sim.Whisper("ada", "shrine", "sinking");
            var fi = sim.Get("fi");
            var ada = sim.Get("ada");
            float ghost = BeliefRules.HearStrength(fi, ada, sim.Rumour("well:haunted"), sim.Village.Claims["haunted"], 1f);
            float plain = BeliefRules.HearStrength(fi, ada, sim.Rumour("shrine:sinking"), sim.Village.Claims["sinking"], 1f);
            Assert.Greater(ghost, plain);
        }

        [Test]
        public void EveryoneTrustsTheFaithful()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("ada", "well", "sinking");
            var r = sim.Rumour("well:sinking");
            var claim = sim.Village.Claims["sinking"];
            var listener = sim.Get("gus");
            Assert.Greater(BeliefRules.HearStrength(listener, sim.Get("cy"), r, claim, 1f),
                BeliefRules.HearStrength(listener, sim.Get("ada"), r, claim, 1f));
        }

        [Test]
        public void BadNewsAboutARivalLandsHarderThanAboutAFriend()
        {
            Assert.Greater(BeliefRules.AttitudeMultiplier(Tuning.RivalTrust, -1),
                BeliefRules.AttitudeMultiplier(Tuning.FriendTrust, -1));
            Assert.Greater(BeliefRules.AttitudeMultiplier(Tuning.FriendTrust, 1),
                BeliefRules.AttitudeMultiplier(Tuning.RivalTrust, 1));
        }

        // ------------------------------------------------------------------ twisting

        [Test]
        public void TwistingVoicesAlwaysTwistTheSameWay()
        {
            var village = TinyVillage();
            var sim = new GossipSim(village);
            sim.Whisper("ada", "well", "haunted");
            sim.Whisper("ada", "hal", "hat_cursed");
            var haunted = sim.Rumour("well:haunted");
            var hat = sim.Rumour("hal:hat_cursed");
            bool Present(string id) => sim.IsPresent(id);

            Assert.AreEqual(("well", "cursed"), TwistRules.Twist(sim.Get("di"), haunted, village, Present), "Exaggerator: bigger");
            Assert.AreEqual(("well", "cursed"), TwistRules.Twist(sim.Get("gus"), haunted, village, Present), "Pessimist: darker");
            Assert.AreEqual(("hal", "in_love"), TwistRules.Twist(sim.Get("ed"), hat, village, Present), "Romantic: a love story");
            Assert.AreEqual(("gus", "hat_cursed"), TwistRules.Twist(sim.Get("fi"), hat, village, Present), "Jealous: pinned on a rival");
            Assert.IsNull(TwistRules.Twist(sim.Get("ada"), haunted, village, Present), "a Gossip repeats it word for word");
            Assert.IsNull(TwistRules.Twist(sim.Get("ed"), haunted, village, Present), "places can't fall in love");
        }

        [Test]
        public void AVariantNeverTwistsAgain()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("di", "well", "haunted");
            sim.Converse("di", "gus");                 // di (Exaggerator) tells gus: "well:cursed"
            var variant = sim.Rumour("well:cursed");
            Assert.IsNotNull(variant);
            Assert.IsTrue(variant.IsVariant);
            Assert.AreEqual("di", variant.TwistedBy);
            Assert.IsNull(TwistRules.Twist(sim.Get("gus"), variant, sim.Village, sim.IsPresent));
        }

        // ------------------------------------------------------------------ sharing

        [Test]
        public void AGossipTellsTwoStoriesAndTheSecretiveTellNone()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("ada", "well", "haunted");
            sim.Whisper("ada", "shrine", "sinking");
            sim.Whisper("ada", "manor", "haunted");
            sim.Whisper("bo", "well", "haunted");
            var hops = sim.Converse("ada", "bo");
            Assert.AreEqual(2, hops.FindAll(h => h.Teller == "ada").Count, "Gossip: two stories a chat");
            Assert.AreEqual(0, hops.FindAll(h => h.Teller == "bo").Count, "Secretive: never");
        }

        [Test]
        public void NobodyRepeatsTheSameStoryToTheSamePerson()
        {
            var sim = new GossipSim(TinyVillage());
            sim.Whisper("ada", "well", "haunted");
            Assert.AreEqual(1, sim.Converse("ada", "gus").Count);
            Assert.AreEqual(0, sim.Converse("ada", "gus").FindAll(h => h.Teller == "ada").Count);
        }

        // ------------------------------------------------------------------ Pip

        [Test]
        public void WhispersThatCantWorkAreRefused()
        {
            var sim = new GossipSim(TinyVillage());
            Assert.AreEqual(WhisperResult.AboutThemselves, sim.Whisper("hal", "hal", "hat_cursed"));
            Assert.AreEqual(WhisperResult.DoesNotApply, sim.Whisper("hal", "well", "hat_cursed"));
            Assert.AreEqual(WhisperResult.UnknownVillager, sim.Whisper("nobody", "well", "haunted"));
            Assert.AreEqual(WhisperResult.Ok, sim.Whisper("hal", "well", "haunted"));
            Assert.AreEqual(WhisperResult.AlreadyTold, sim.Whisper("hal", "well", "haunted"));
        }

        [Test]
        public void ContradictingYourselfGetsPipCaught()
        {
            var sim = new GossipSim(TinyVillage());
            Assert.AreEqual(WhisperResult.Ok, sim.Whisper("gus", "well", "haunted"));
            Assert.AreEqual(WhisperResult.Contradiction, sim.Whisper("gus", "well", "blessed"));
            Assert.IsTrue(sim.DistrustsPip("gus"));
            Assert.AreEqual(WhisperResult.DistrustsPip, sim.Whisper("gus", "shrine", "sinking"));
        }

        [Test]
        public void AVouchCanWinBackTrust()
        {
            var sim = new GossipSim(TinyVillage());
            sim.CatchPip("gus");
            Assert.IsTrue(sim.DistrustsPip("gus"));
            sim.Doubt("gus", sim.PipRumourKey, 0.6f);
            Assert.IsFalse(sim.DistrustsPip("gus"));
        }

        // ------------------------------------------------------------------ reasons to stay

        static VillageDef WithReasons()
        {
            var v = TinyVillage();
            v.Reasons["hal"] = new List<ReasonDef>
            {
                new() { Id = "a", BrokenBy = new[] { "hal:hat_cursed" } },
                new() { Id = "b", BrokenBy = new[] { "hal:moustache_wig" } },
                new() { Id = "c", BrokenBy = new[] { "well:haunted" } },
            };
            return v;
        }

        [Test]
        public void TwoBrokenReasonsOfThreeMeanLeaving()
        {
            var v = WithReasons();
            var trueKeys = new HashSet<string> { "hal:hat_cursed" };
            Assert.IsFalse(Reasons.ShouldLeave(Reasons.Evaluate("hal", v, trueKeys.Contains)));
            trueKeys.Add("well:haunted");
            Assert.IsTrue(Reasons.ShouldLeave(Reasons.Evaluate("hal", v, trueKeys.Contains)));
        }

        [Test]
        public void LoveIsOneMoreReasonToStay()
        {
            var v = WithReasons();
            var trueKeys = new HashSet<string> { "hal:hat_cursed", "well:haunted", "hal:in_love" };
            Assert.IsFalse(Reasons.ShouldLeave(Reasons.Evaluate("hal", v, trueKeys.Contains)), "two of four: stays");
            trueKeys.Add("hal:moustache_wig");
            Assert.IsTrue(Reasons.ShouldLeave(Reasons.Evaluate("hal", v, trueKeys.Contains)), "three of four: goes");
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SoTheySay.Game;
using SoTheySay.Gossip;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SoTheySay.Slice.Tests
{
    /// <summary>
    /// Checks the built map against docs/MAP-SLICE.md: each poster spot is quiet when the design
    /// says Pip can post there (and read when it says it's read), and every hiding spot is close
    /// enough to hear its meeting while hiding a crouched Pip from the talkers.
    /// </summary>
    public class SliceMapTests
    {
        GossipDirector d;

        IEnumerator Load()
        {
            SceneManager.LoadScene("Slice");
            yield return null;
            yield return null;
            d = Object.FindFirstObjectByType<GossipDirector>();
            Assert.IsNotNull(d, "director");
            d.normalSpeed = 0f;
            Time.timeScale = 0f;
        }

        [TearDown]
        public void Reset() => Time.timeScale = 1f;

        /// <summary>Puts everyone where they stand in this block (as if they'd all arrived).</summary>
        void Stand(int block)
        {
            foreach (var kv in DayRunner.WhereEveryoneIs(d.Sim, block))
            {
                Place place = d.PlaceById(kv.Key);
                for (int i = 0; i < kv.Value.Count; i++)
                    d.Agent(kv.Value[i]).PlaceAt(place, i, block);
            }
            Physics.SyncTransforms();
        }

        List<string> Watchers(EvidenceSpot spot) =>
            d.Agents.Values.Where(a => !a.Gone && Awareness.Sees(a.transform, a.eyeHeight, spot.PosterPosition, false)).Select(a => a.id).ToList();

        static readonly string[] BlockNames = { "morning", "midday", "afternoon", "evening" };

        [UnityTest]
        public IEnumerator EachPosterSpot_IsQuietWhenDesigned_AndReadWhenDesigned()
        {
            yield return Load();
            // MAP-SLICE.md section 6. Quiet: nobody can see the poster from where they stand.
            var quiet = new Dictionary<string, int[]> { ["tea_gate"] = new[] { 0, 3 }, ["green_board"] = new[] { 0 }, ["shrine_sign"] = new[] { 1, 3 } };
            var read = new Dictionary<string, int[]> { ["tea_gate"] = new[] { 1, 2 }, ["green_board"] = new[] { 3 }, ["shrine_sign"] = new[] { 0 } };
            Assert.AreEqual(3, d.Spots.Count, "three poster spots");
            for (int block = 0; block < DayRunner.Blocks; block++)
            {
                Stand(block);
                foreach (EvidenceSpot spot in d.Spots)
                {
                    var who = Watchers(spot);
                    Debug.Log($"[Map] {spot.id} {BlockNames[block]}: seen by [{string.Join(", ", who)}]");
                    if (quiet[spot.id].Contains(block))
                        Assert.IsEmpty(who, $"{spot.id} should be quiet in the {BlockNames[block]}");
                    if (read[spot.id].Contains(block))
                        Assert.IsNotEmpty(who, $"{spot.id} should be read in the {BlockNames[block]}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryHidingSpot_HearsItsMeeting_AndHidesACrouchedPip()
        {
            yield return Load();
            var cases = new (string cover, string clue, int block)[]
            {
                ("HidingSpot_BakerySacks", "", 0),                    // M1: the goal
                ("HidingSpot_TerraceUrn", "crump:fairy_gold", 0),     // H4
                ("HidingSpot_Chestnut", "crump:moustache_wig", 1),    // H6
                ("HidingSpot_FlowerCart", "crump:hat_cursed", 2),     // H5
            };
            foreach (var (coverName, unlocks, block) in cases)
            {
                d.SkipToBlock(block);
                yield return null;
                Stand(block);
                var cover = GameObject.Find(coverName);
                Assert.IsNotNull(cover, coverName);
                var clue = d.Clues.First(c => c.unlocks == unlocks && c.kind != ClueSource.ClueKind.Pickup);
                Assert.IsTrue(d.ClueActive(clue), $"{coverName}: the meeting is on in the {BlockNames[block]}");

                // Crouched behind the cover, on the side away from the talkers.
                Vector3 centre = clue.transform.position, c = cover.transform.position;
                Vector3 away = new Vector3(c.x - centre.x, 0, c.z - centre.z).normalized;
                Vector3 pip = c + away * 0.9f;
                float dist = Vector3.Distance(new Vector3(pip.x, 0, pip.z), new Vector3(centre.x, 0, centre.z));
                Assert.LessOrEqual(dist, clue.radius, $"{coverName} is within hearing of the meeting");
                foreach (string id in clue.needs)
                {
                    var a = d.Agent(id);
                    Assert.IsFalse(Awareness.Sees(a.transform, a.eyeHeight, pip + Vector3.up * 0.6f, true), $"{id} can't see Pip behind {coverName}");
                }
            }
        }

        [UnityTest]
        public IEnumerator CrumpsGrounds_ArePrivate_AndTheRestIsPublic()
        {
            yield return Load();
            Assert.AreEqual(1, d.Grounds.Count);
            var g = d.Grounds[0];
            Assert.IsTrue(g.Contains(new Vector3(24f, 0, -4.9f)), "the terrace is private");
            Assert.IsTrue(g.Contains(new Vector3(26f, 0, -11f)), "the pond is private");
            Assert.IsFalse(g.Contains(new Vector3(0, 0, 0)), "the green is public");
            Assert.IsFalse(g.Contains(g.throwOut.position), "Pip is thrown out, not in");
            Assert.IsFalse(g.Contains(new Vector3(17f, 0, 18.5f)), "the shrine is public");
        }
    }
}

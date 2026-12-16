using System.Collections;
using System.IO;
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
    /// Plays the slice scene at speed, as a player would: find a clue, whisper, plant a poster,
    /// watch the village gossip, and see the lie come true at dawn. Saves screenshots to
    /// Captures/Slice/play_*.png.
    /// </summary>
    public class SliceDayTests
    {
        const float Speed = 6f;
        GossipDirector d;
        PipInteractor pip;

        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "Slice"));

        IEnumerator Load()
        {
            SceneManager.LoadScene("Slice");
            yield return null;
            yield return null;
            d = Object.FindFirstObjectByType<GossipDirector>();
            pip = Object.FindFirstObjectByType<PipInteractor>();
            Assert.IsNotNull(d, "director");
            Assert.IsNotNull(pip, "interactor");
            Time.captureDeltaTime = 1f / 20f;
            d.normalSpeed = Speed;
        }

        [TearDown]
        public void Reset()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        void PutPipNear(VillagerAgent a, float distance = 1.1f)
        {
            var cc = pip.GetComponent<CharacterController>();
            cc.enabled = false;
            Vector3 p = a.transform.position + a.transform.forward * distance;
            pip.transform.position = p;
            pip.transform.rotation = Quaternion.LookRotation(a.transform.position - p);
            cc.enabled = true;
        }

        IEnumerator Until(System.Func<bool> condition, float gameSeconds)
        {
            float end = Time.time + gameSeconds;
            while (!condition() && Time.time < end) yield return null;
        }

        /// <summary>A screenshot from a set vantage point; waits a frame so the doodle cards turn to face it.</summary>
        static IEnumerator ShotFrom(string name, Vector3 from, Vector3 at)
        {
            Camera cam = Camera.main;
            var follow = cam.GetComponent<SoTheySay.Player.FollowCamera>();
            follow.enabled = false;
            cam.transform.position = from;
            cam.transform.LookAt(at);
            yield return null;
            Shot(name);
            follow.enabled = true;
        }

        static void Shot(string name)
        {
            Directory.CreateDirectory(Dir);
            Camera cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev;
            rt.Release();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ADayOfMischief_HauntsTheManor()
        {
            yield return Load();
            Assert.AreEqual(1, d.Day);
            Assert.AreEqual(5, d.Agents.Count, "five villagers");
            yield return Until(() => d.Agents.Values.All(a => a.Arrived), 20f);
            Shot("play_01_morning");

            // Find the sheet in the laundry basket: the haunted manor is now in Pip's notebook.
            var sheet = d.Clues.First(c => c.unlocks == "manor:haunted");
            d.FindClue(sheet, sheet.transform.position);
            Assert.Contains("manor:haunted", d.Unlocked);
            Assert.IsFalse(sheet.item.activeSelf, "the sheet is picked up");

            // Whisper it to Juno (the gossip, at the bakery door) and Wren (the pious one, sweeping the shrine steps).
            var juno = d.Agent("juno");
            PutPipNear(juno);
            Assert.AreEqual(WhisperResult.Ok, pip.DoWhisper(juno, "manor:haunted"));
            yield return new WaitForSeconds(0.5f);
            Shot("play_02_whisper_juno");
            var wren = d.Agent("wren");
            PutPipNear(wren);
            Assert.AreEqual(WhisperResult.Ok, pip.DoWhisper(wren, "manor:haunted"));
            yield return new WaitForSeconds(1f);

            // Pin a poster to the green's board while the green is empty (morning).
            var board = d.Spot("green_board");
            d.PlantEvidence(board, "manor:haunted");
            Assert.IsNotNull(board.Poster);

            // Midday: villagers walk to the tea garden and the well and chat; Pip now knows the goal.
            yield return Until(() => d.Block == 1, d.dayLength);
            Assert.IsTrue(d.GoalKnown, "Crump's reasons to stay are on the HUD by midday");
            yield return Until(() => d.Sim.Hops.Any(h => h.Kind == HopKind.Chat), d.BlockLength);
            yield return new WaitForSeconds(0.4f);
            yield return ShotFrom("play_03_midday_well", new Vector3(-3.5f, 3.2f, -7.5f), new Vector3(1.5f, 1.2f, -1.0f));
            yield return Until(() => d.Block == 3, d.dayLength);
            yield return new WaitForSeconds(30f);
            yield return ShotFrom("play_04_evening_gathering", new Vector3(-4.5f, 3.4f, -8.0f), new Vector3(1.5f, 1.2f, -1.0f));

            int chats = d.Sim.Hops.Count(h => h.Kind == HopKind.Chat);
            int seen = d.Sim.Hops.Count(h => h.Kind == HopKind.Evidence);
            Debug.Log($"[SliceTest] before dawn: {chats} chat hops, {seen} evidence hops, share {d.Sim.Share("manor:haunted"):0.00}");
            foreach (var v in d.Sim.Villagers) Debug.Log($"[SliceTest]   {v.Id}: {v.Belief("manor:haunted"):0.00}");
            Assert.Greater(chats, 0, "the rumour spreads in conversation");
            Assert.Greater(seen, 0, "villagers notice the poster");

            // Dawn: the village's belief becomes real.
            yield return Until(() => d.InDawn, d.dayLength);
            Assert.IsTrue(d.InDawn, "dawn comes");
            yield return Until(() => d.Showcase == "manor:haunted" || !d.InDawn, 60f);
            yield return new WaitForSeconds(1.2f);
            Shot("play_05_dawn_haunted");
            yield return Until(() => !d.InDawn, 60f);
            Debug.Log($"[SliceTest] dawn: became true [{string.Join(", ", d.LastReport.BecameTrue)}], fading [{string.Join(", ", d.LastReport.Fading)}]");
            Assert.AreEqual(2, d.Day);
            Assert.Contains("manor:haunted", d.LastReport.BecameTrue, "the lie came true");
            Assert.IsTrue(d.Sim.IsTrue("manor:haunted"));
            Assert.IsNull(board.Poster, "posters come down at dawn");
            Assert.IsTrue(d.transformations.Spawned.Count > 0, "something changed in the world");
            yield return new WaitForSeconds(2f);
            Shot("play_06_day_two");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhisperingAboutCrumpInFrontOfHim_GetsPipCaught()
        {
            yield return Load();
            d.Unlock("crump:hat_cursed", Vector3.zero);
            d.SkipToBlock(1);
            var crump = d.Agent("crump");
            var juno = d.Agent("juno");
            yield return Until(() => crump.Arrived && crump.Destination.id == "tea" && juno.Arrived, 120f);
            Assert.AreEqual("tea", crump.Destination.id, "Crump takes his tea at midday");

            // Stand where Crump can see Pip, and whisper about him to Juno.
            var cc = pip.GetComponent<CharacterController>();
            bool placed = false;
            foreach (float r in new[] { 1.8f, 2.6f, 3.4f, 4.2f })
            for (int angle = 0; angle <= 60 && !placed; angle += 10)
            for (int sign = -1; sign <= 1 && !placed; sign += 2)
            {
                Vector3 p = crump.transform.position + Quaternion.Euler(0, angle * sign, 0) * crump.transform.forward * r;
                if (Physics.CheckCapsule(p + Vector3.up * 0.3f, p + Vector3.up * 0.9f, 0.26f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (!Awareness.Sees(crump.transform, crump.eyeHeight, p + Vector3.up, false)) continue;
                cc.enabled = false;
                pip.transform.position = p;
                cc.enabled = true;
                placed = true;
            }
            Assert.IsTrue(placed, "found a spot in Crump's view");
            Assert.AreEqual(WhisperResult.Ok, pip.DoWhisper(juno, "crump:hat_cursed"));
            yield return new WaitForSeconds(0.6f);
            yield return ShotFrom("play_07_caught", crump.transform.position + crump.transform.forward * 4.5f + Vector3.up * 2.2f, crump.transform.position + Vector3.up * 1.4f);
            Assert.IsTrue(d.Sim.Get("crump").Believes(d.Sim.PipRumourKey), "Crump now thinks Pip is a fibber");

            // Pip is walked home to the back yard; the day carries on.
            yield return Until(() => !d.PipEscorted, 20f);
            Assert.Less(Vector3.Distance(pip.transform.position, d.pipHome.position), 1f, "Pip is back in the yard");
            Assert.IsFalse(pip.controller.Frozen, "Pip can move again");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SeenInCrumpsGrounds_GetsPipShooedOut_AndHeGuardsTheGate()
        {
            yield return Load();
            var crump = d.Agent("crump");
            yield return Until(() => crump.Arrived, 30f);
            Assert.AreEqual("manor", crump.Destination.id, "Crump is home in the morning");

            // Walk Pip onto the terrace in front of him.
            var cc = pip.GetComponent<CharacterController>();
            cc.enabled = false;
            pip.transform.position = crump.transform.position + crump.transform.forward * 2.5f;
            cc.enabled = true;
            yield return Until(() => d.PipEscorted, 5f);
            Assert.IsTrue(d.PipEscorted, "Crump spots Pip in his grounds");
            Assert.IsFalse(d.Sim.Get("crump").Believes(d.Sim.PipRumourKey), "trespassing isn't mischief: no rumour about Pip");
            yield return Until(() => !d.PipEscorted, 20f);
            var g = d.Grounds[0];
            Assert.Less(Vector3.Distance(pip.transform.position, g.throwOut.position), 1f, "Pip lands outside the front gate");
            Assert.IsFalse(g.Contains(pip.transform.position));
            yield return Until(() => crump.Arrived, 30f);
            Assert.Less(Vector3.Distance(crump.transform.position, g.gateWatch.position), 0.6f, "Crump guards the gate");
        }
    }
}

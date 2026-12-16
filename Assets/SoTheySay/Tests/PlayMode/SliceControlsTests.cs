using System.Collections;
using System.Linq;
using NUnit.Framework;
using SoTheySay.Game;
using SoTheySay.Gossip;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SoTheySay.Slice.Tests
{
    /// <summary>
    /// Drives the slice with a simulated keyboard, the way a player does: walk to the laundry
    /// basket and press E, walk up to Juno, press E, pick a lie with A/D, press E to whisper;
    /// then hold E at the green's poster board to pin a poster.
    /// </summary>
    public class SliceControlsTests : InputTestFixture
    {
        Keyboard kb;
        GossipDirector d;
        PipInteractor pip;

        IEnumerator Load()
        {
            kb = InputSystem.AddDevice<Keyboard>();
            SceneManager.LoadScene("Slice");
            yield return null;
            yield return null;
            d = Object.FindFirstObjectByType<GossipDirector>();
            pip = Object.FindFirstObjectByType<PipInteractor>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        void Teleport(Vector3 p, Vector3 face)
        {
            var cc = pip.GetComponent<CharacterController>();
            cc.enabled = false;
            pip.transform.position = p;
            pip.transform.rotation = Quaternion.LookRotation(new Vector3(face.x - p.x, 0, face.z - p.z));
            cc.enabled = true;
        }

        IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PickUpWhisperAndPlant_WithTheKeyboard()
        {
            yield return Load();

            // The laundry basket: E picks up the sheet.
            var sheet = d.Clues.First(c => c.unlocks == "manor:haunted");
            Teleport(sheet.transform.position + new Vector3(0.9f, 0, -0.3f), sheet.transform.position);
            yield return null;
            Assert.AreEqual("pickup", pip.PromptIcon, "the prompt offers to pick it up");
            yield return Tap(kb.eKey);
            Assert.IsTrue(sheet.Found);
            Assert.Contains("manor:haunted", d.Unlocked);

            // A second lie, so choosing matters.
            d.Unlock("well:blessed", Vector3.zero);

            // Juno at the bakery door: E opens the notebook, D moves to the next lie, A back, E whispers.
            // (Stand at her side, not between her and Nana Pell.)
            var juno = d.Agent("juno");
            yield return new WaitUntil(() => juno.Arrived);
            Teleport(juno.transform.position + juno.transform.right * 1.0f, juno.transform.position);
            yield return null;
            Assert.AreEqual("whisper", pip.PromptIcon);
            yield return Tap(kb.eKey);
            Assert.AreEqual(PipInteractor.Mode.Whisper, pip.MenuMode, "the whisper menu is open");
            Assert.IsTrue(pip.controller.Frozen, "Pip stands still while choosing");
            int start = pip.Selected;
            yield return Tap(kb.dKey);
            Assert.AreEqual((start + 1) % 2, pip.Selected);
            yield return Tap(kb.aKey);
            Assert.AreEqual(start, pip.Selected);
            while (pip.Choices[pip.Selected] != "manor:haunted") yield return Tap(kb.dKey);
            yield return Tap(kb.eKey);
            Assert.AreEqual(PipInteractor.Mode.None, pip.MenuMode, "the menu closes after whispering");
            Assert.IsFalse(pip.controller.Frozen);
            Assert.Greater(d.Sim.Belief("juno", "manor:haunted"), 0f, "Juno heard it");
            Assert.IsTrue(d.Sim.Hops.Any(h => h.Kind == HopKind.Whisper && h.Listener == "juno"));

            // Q closes the menu without doing anything.
            yield return Tap(kb.eKey);
            Assert.AreEqual(PipInteractor.Mode.Whisper, pip.MenuMode);
            yield return Tap(kb.qKey);
            Assert.AreEqual(PipInteractor.Mode.None, pip.MenuMode);

            // The green's board, with nobody looking: E opens the menu, then hold E to pin the poster.
            foreach (var a in d.Agents.Values) a.gameObject.SetActive(false); // the village looks away
            var board = d.Spot("green_board");
            Teleport(board.transform.position - board.transform.forward * 1.0f, board.transform.position);
            yield return null;
            Assert.AreEqual("plant", pip.PromptIcon);
            yield return Tap(kb.eKey);
            Assert.AreEqual(PipInteractor.Mode.Plant, pip.MenuMode);
            Press(kb.eKey);
            float until = Time.time + 3f;
            while (board.Poster == null && Time.time < until) yield return null;
            Release(kb.eKey);
            Assert.IsNotNull(board.Poster, "holding E pins the poster up");
            Assert.AreEqual(pip.Choices[pip.Selected], board.Planted);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SneakFitsUnderHedgeHeight_AndSpaceVaultsTheHedge()
        {
            yield return Load();
            var cc = pip.GetComponent<CharacterController>();

            // Sneaking (C) crouches Pip below the 0.95 m hedges along the road.
            Teleport(new Vector3(-5.5f, 0, 0), new Vector3(-9f, 0, 0));
            yield return new WaitForSeconds(0.3f);
            Press(kb.cKey);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(pip.controller.Sneaking);
            Assert.Less(cc.height, 0.95f, "crouched Pip is lower than a hedge");
            Release(kb.cKey);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(pip.controller.Sneaking);

            // Facing the road's west hedge from outside: Space vaults over it into the lane.
            Teleport(new Vector3(-3.65f, 0.05f, -13f), new Vector3(0f, 0, -13f));
            yield return new WaitForSeconds(0.4f);
            yield return Tap(kb.spaceKey);
            Assert.IsTrue(pip.controller.Climbing, "Space at a low hedge starts a vault");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(pip.controller.Climbing);
            Assert.Greater(pip.transform.position.x, -2.0f, "Pip landed on the far side");
        }
    }
}
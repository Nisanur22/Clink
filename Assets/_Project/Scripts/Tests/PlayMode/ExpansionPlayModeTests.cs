// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (level), Berk (sound).
// Checks the bigger lab in the real Scene_Game: metal grates, the vault lever, the ambience that robots must not
// hear, the danger heartbeat, the HUD room titles and the respawn rule for cells already in the exit panel.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using Clink.Sound;
using Clink.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class ExpansionPlayModeTests
    {
        PlayerController pc;
        string noiseSeen = "";
        readonly List<SoundEvent> heard = new List<SoundEvent>();
        void Record(SoundEvent e) { heard.Add(e); }

        [UnitySetUp]
        public IEnumerator Load()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.3f);
            pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            heard.Clear();
            SoundEventBus.OnSound += Record;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SoundEventBus.OnSound -= Record;
            Time.timeScale = 1f;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        IEnumerator Walk(Vector3 from, Vector3 lookAt, bool sneak, float seconds)
        {
            pc.Teleport(from, Quaternion.identity);
            pc.LookAt(lookAt);
            pc.simulatedSneak = sneak;
            pc.simulatedMove = new Vector2(0f, 1f);
            noiseSeen = "";
            var hud = Object.FindAnyObjectByType<HUDController>();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                if (hud != null && hud.NoiseLine.Length > 0) noiseSeen = hud.NoiseLine; // read while still moving
            }
            pc.simulatedMove = Vector2.zero;
            pc.simulatedSneak = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SneakingIsSilentOnTheFloorButHeardOnAGrate()
        {
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            Assert.AreEqual(3, Object.FindObjectsByType<NoisyFloor>().Length, "three grates in the Server Hall");

            yield return Walk(new Vector3(-5.3f, 0.05f, 60f), new Vector3(-5.3f, 1.5f, 66f), true, 1.5f); // west lane: no grate
            Assert.IsFalse(heard.Any(e => e.type == SoundType.Footstep || e.type == SoundType.GrateStep), "sneaking on the floor is silent");

            yield return Walk(new Vector3(0f, 0.05f, 61f), new Vector3(0f, 1.5f, 67f), true, 1.6f); // centre-lane grate
            var grate = heard.Where(e => e.type == SoundType.GrateStep).ToList();
            Assert.IsNotEmpty(grate, "sneaking on the grate is heard");
            Assert.AreEqual(4.5f, grate[0].radius, 0.01f);
            Assert.IsTrue(pc.OnGrate);
            StringAssert.Contains("grate", noiseSeen.ToLower(), "HUD noise line while sneaking on the grate");

            heard.Clear();
            yield return Walk(new Vector3(0f, 0.05f, 61f), new Vector3(0f, 1.5f, 67f), false, 1.2f);
            Assert.IsTrue(heard.Any(e => e.type == SoundType.GrateStep && e.radius > 6.9f), "walking on the grate is heard further than on the floor");
        }

        [UnityTest]
        public IEnumerator LeverOpensTheVaultForAWhileAndPullsTheRoom5Robots()
        {
            var lever = Object.FindAnyObjectByType<NoiseLever>();
            var vault = Object.FindObjectsByType<Door>().First(d => d.name == "Door_Vault");
            Assert.IsNotNull(lever.pullClip, "lever sound assigned");
            lever.openSeconds = 2.5f;
            var interactor = pc.GetComponent<PlayerInteractor>();
            pc.Teleport(new Vector3(7.3f, 0.05f, 88f), Quaternion.identity);
            pc.LookAt(new Vector3(8.55f, 1.0f, 88f));
            yield return null;
            yield return null;
            StringAssert.Contains("lever", interactor.CurrentPrompt.ToLower());
            Assert.IsTrue(interactor.InteractNow());
            Assert.IsTrue(vault.IsOpen);
            Assert.IsTrue(heard.Any(e => e.type == SoundType.Lever && e.radius >= 17f), "the clank is a loud sound event");
            Assert.AreEqual("", lever.Prompt, "no second pull while the vault is open");

            pc.Teleport(new Vector3(0f, 0.05f, 77.6f), Quaternion.identity); // out of the robots' way
            var room5 = RobotBrain.All.Where(r => r.roomIndex == 5).ToArray();
            var room4 = RobotBrain.All.Where(r => r.roomIndex == 4).ToArray();
            yield return new WaitForSeconds(GameTuning.Get().reactionDelay + 0.4f);
            Assert.IsTrue(room5.All(r => r.State == RobotState.Investigate), "both Room 5 robots come to the lever");
            Assert.IsTrue(room4.All(r => r.State == RobotState.Patrol), "Room 4 robots are too far to hear it");
            StringAssert.Contains("Vault closes", Object.FindAnyObjectByType<HUDController>().VaultLine);

            yield return new WaitForSeconds(2.6f);
            Assert.IsFalse(vault.IsOpen, "the vault shuts again");
            Assert.AreEqual("", Object.FindAnyObjectByType<HUDController>().VaultLine);
        }

        [UnityTest]
        public IEnumerator AmbientSoundsPlayButRobotsNeverHearThem()
        {
            var amb = Object.FindAnyObjectByType<AmbientOneShots>();
            Assert.IsNotNull(amb);
            Assert.GreaterOrEqual(amb.clips.Length, 4);
            Assert.AreEqual(5, Object.FindObjectsByType<AudioReverbZone>().Length, "one reverb zone per room");
            yield return null;
            int played = 0;
            for (int i = 0; i < 12; i++) if (amb.PlayOne()) played++;
            Assert.Greater(played, 0);
            Assert.IsEmpty(heard, "ambience must not reach the SoundEventBus");
            Assert.IsTrue(RobotBrain.All.All(r => r.State == RobotState.Patrol));
            var src = amb.GetComponent<AudioSource>();
            Assert.IsNotNull(src.outputAudioMixerGroup);
            Assert.AreEqual("Ambience", src.outputAudioMixerGroup.name);
            Assert.Greater(Object.FindObjectsByType<LightFlicker>().Length, 0, "flickering lamps");
        }

        [UnityTest]
        public IEnumerator HeartbeatOnlyWhenAHuntingRobotIsClose()
        {
            var hb = Object.FindAnyObjectByType<DangerHeartbeat>();
            Assert.IsNotNull(hb);
            Assert.IsNotNull(hb.GetComponent<AudioSource>().clip);
            var robot = RobotBrain.All.First(r => r.roomIndex == 1);
            Vector3 rp = robot.transform.position;
            Assert.AreEqual(0f, hb.DangerFor(rp + new Vector3(0f, 0f, 30f)), 0.001f, "far away: calm");
            Assert.AreEqual(0f, hb.DangerFor(rp + new Vector3(6f, 0f, 0f)), 0.001f, "patrolling robot 6 m away: calm");
            SoundEventBus.Emit(rp + Vector3.right, 10f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(GameTuning.Get().reactionDelay + 0.2f);
            Assert.AreEqual(RobotState.Investigate, robot.State);
            Assert.Greater(hb.DangerFor(robot.transform.position + new Vector3(4f, 0f, 0f)), 0.3f, "hunting robot 4 m away: heartbeat");
        }

        [UnityTest]
        public IEnumerator HudNamesEachRoomAndCountsFiveCells()
        {
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            var hud = Object.FindAnyObjectByType<HUDController>();
            yield return null;
            StringAssert.Contains("Room 1/5", hud.RoomTitle);
            StringAssert.EndsWith("/5", hud.CellsText);
            pc.Teleport(new Vector3(0f, 0.05f, 55.6f), Quaternion.identity);
            yield return null;
            yield return null;
            StringAssert.Contains("Room 4/5", hud.RoomTitle);
            StringAssert.Contains("Server Hall", hud.RoomTitle);
            StringAssert.Contains("grate", hud.ObjectiveLine.ToLower());
            pc.Teleport(new Vector3(0f, 0.05f, 77.6f), Quaternion.identity);
            pc.LookAt(new Vector3(0f, 1.6f, 85f));
            yield return new WaitForSeconds(0.6f);
            StringAssert.Contains("Reactor Control", hud.RoomTitle);
            StringAssert.Contains("vault", hud.ObjectiveLine.ToLower());
            yield return new WaitForEndOfFrame();
            SaveShot("room5_reactor");
            pc.Teleport(new Vector3(0f, 0.05f, 57f), Quaternion.Euler(0f, 0f, 0f));
            pc.LookAt(new Vector3(0f, 0.6f, 66f));
            yield return new WaitForSeconds(0.3f);
            yield return new WaitForEndOfFrame();
            SaveShot("room4_grates");
        }

        [UnityTest]
        public IEnumerator CaughtAfterUsingTheExitPanelDoesNotGiveTheCellsBack()
        {
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            var inv = pc.GetComponent<PlayerInventory>();
            inv.SetCells(4);
            pc.Teleport(new Vector3(0f, 0.05f, 77.6f), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.AreEqual(5, CheckpointManager.Instance.CurrentRoom);
            var panel = Object.FindAnyObjectByType<ExitPanel>();
            panel.Interact(inv);
            Assert.AreEqual(4, GameManager.Instance.CellsInserted);
            Assert.AreEqual(0, inv.Cells);
            CheckpointManager.Instance.Respawn();
            yield return null;
            Assert.AreEqual(0, inv.Cells, "cells already in the panel are not handed back");
            Assert.AreEqual(4, GameManager.Instance.CellsInserted);
            Assert.IsFalse(Object.FindObjectsByType<Door>().First(d => d.name == "ExitDoor").IsOpen, "the exit still needs the fifth cell");
        }

        static void SaveShot(string name)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "AgentBridge", "shots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}

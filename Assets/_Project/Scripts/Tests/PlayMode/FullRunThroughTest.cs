// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (level flow).
// End-to-end check on the real Scene_Game: every room can be solved with the intended mechanic.
// The player is moved by teleport between steps (this tests the level and systems, not aiming skill).
// AI-assisted: Claude (Anthropic), 2026-12-19: five rooms (grate in Room 4, vault lever in Room 5), five cells.
using System.Collections;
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
    public class FullRunThroughTest
    {
        PlayerController pc;

        /// <summary>Unloads every scene and leaves one empty scene, so tests never see objects from another test.</summary>
        public static IEnumerator FreshEmptyScene()
        {
            var empty = SceneManager.CreateScene("TestEmpty_" + System.Guid.NewGuid().ToString("N").Substring(0, 6));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return FreshEmptyScene();
        }

        PlayerInventory inv;
        PlayerInteractor interactor;

        IEnumerator MoveAndLook(Vector3 feet, Vector3 lookAt)
        {
            pc.Teleport(feet, Quaternion.identity);
            pc.LookAt(lookAt);
            yield return null;
            yield return null;
        }

        static T Named<T>(string name) where T : Component
        {
            return Object.FindObjectsByType<T>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == name);
        }

        IEnumerator WaitUntil(System.Func<bool> cond, float timeout, string what)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(cond(), "timed out waiting for: " + what);
        }

        [UnityTest]
        public IEnumerator WholeLevelCanBeCompleted()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.5f);

            pc = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(pc, "player missing in Scene_Game");
            pc.useSimulatedInput = true;
            inv = pc.GetComponent<PlayerInventory>();
            interactor = pc.GetComponent<PlayerInteractor>();
            var gm = GameManager.Instance;
            Assert.IsNotNull(gm);
            Assert.AreEqual(7, RobotBrain.All.Count, "seven robots in five rooms");

            // ---- Room 1: pick up a scrap, throw it, the robot reacts; take cell 1
            var r1 = RobotBrain.All.First(r => r.roomIndex == 1);
            yield return MoveAndLook(new Vector3(2.4f, 0.05f, 1.6f), new Vector3(2.4f, 0.1f, 2.6f));
            Assert.IsTrue(interactor.InteractNow(), "could not pick up the scrap next to the start");
            Assert.AreEqual(1, inv.Scraps);

            yield return MoveAndLook(new Vector3(-2f, 0.05f, 4.2f), new Vector3(-2f, 1.4f, 9f));
            pc.LookAt(new Vector3(4f, 3.5f, 8f));
            yield return null;
            yield return null;
            Assert.IsTrue(pc.GetComponent<ScrapThrower>().TryThrow(), "throw failed");
            yield return WaitUntil(() => r1.State == RobotState.Investigate, 4f, "Room 1 robot investigates the thrown scrap");

            yield return MoveAndLook(new Vector3(-3.6f, 0.05f, 9.0f), new Vector3(-3.6f, 1.2f, 10.6f));
            Assert.IsTrue(interactor.InteractNow(), "could not take power cell 1");
            Assert.AreEqual(1, inv.Cells);

            // ---- Room 2: reach the checkpoint, lure the robot onto the plate, take cell 2 through the door
            yield return MoveAndLook(new Vector3(0f, 0.05f, 17.6f), new Vector3(0f, 1.5f, 24f));
            yield return null;
            Assert.AreEqual(2, CheckpointManager.Instance.CurrentRoom, "Room 2 checkpoint saved");
            var door2 = Named<Door>("Door_Room2");
            var plate2 = Named<PressurePlate>("Plate_Room2");
            SoundEventBus.Emit(plate2.transform.position, GameTuning.Get().scrapImpactRadius, SoundType.ScrapImpact);
            yield return WaitUntil(() => door2.IsOpen, 15f, "robot presses the Room 2 plate and the door opens");
            yield return MoveAndLook(new Vector3(4.3f, 0.05f, 27.2f), new Vector3(5.5f, 1.2f, 28.6f));
            Assert.IsTrue(interactor.InteractNow(), "could not take power cell 2");
            Assert.AreEqual(2, inv.Cells);

            // ---- Room 3: same idea with the east plate and the west closet
            yield return MoveAndLook(new Vector3(0f, 0.05f, 35.6f), new Vector3(0f, 1.5f, 40f));
            yield return null;
            Assert.AreEqual(3, CheckpointManager.Instance.CurrentRoom, "Room 3 checkpoint saved");
            var door3 = Named<Door>("Door_Room3");
            var plate3 = Named<PressurePlate>("Plate_Room3");
            SoundEventBus.Emit(plate3.transform.position, GameTuning.Get().scrapImpactRadius, SoundType.ScrapImpact);
            yield return WaitUntil(() => door3.IsOpen, 15f, "robot presses the Room 3 plate and the door opens");
            yield return MoveAndLook(new Vector3(-4.2f, 0.05f, 47.2f), new Vector3(-5.5f, 1.2f, 48.6f));
            Assert.IsTrue(interactor.InteractNow(), "could not take power cell 3");
            Assert.AreEqual(3, inv.Cells);

            // ---- Room 4 (Server Hall): a sneaking step on the grate is heard; lure the east robot south, take cell 4
            yield return MoveAndLook(new Vector3(0f, 0.05f, 55.6f), new Vector3(0f, 1.5f, 60f));
            yield return null;
            Assert.AreEqual(4, CheckpointManager.Instance.CurrentRoom, "Room 4 checkpoint saved");
            yield return MoveAndLook(new Vector3(0f, 0.05f, 61.5f), new Vector3(0f, 1.5f, 66f));
            pc.simulatedSneak = true;
            pc.simulatedMove = new Vector2(0f, 1f);
            yield return WaitUntil(() => pc.GrateStepsEmitted > 0, 3f, "a sneaking step on the centre-lane grate");
            pc.simulatedMove = Vector2.zero;
            pc.simulatedSneak = false;
            var east = RobotBrain.All.First(r => r.name == "Robot_Room4_East");
            SoundEventBus.Emit(new Vector3(0f, 0.1f, 59.5f), GameTuning.Get().scrapImpactRadius, SoundType.ScrapImpact);
            yield return WaitUntil(() => east.State == RobotState.Investigate, 3f, "east robot goes to the noise");
            yield return MoveAndLook(new Vector3(5.6f, 0.05f, 69.6f), new Vector3(5.6f, 1.0f, 71.3f));
            Assert.IsTrue(interactor.InteractNow(), "could not take power cell 4");
            Assert.AreEqual(4, inv.Cells);

            // ---- Room 5 (Reactor Control): pull the lever, both robots come to it, take cell 5 from the vault
            yield return MoveAndLook(new Vector3(0f, 0.05f, 77.6f), new Vector3(0f, 1.5f, 82f));
            yield return null;
            Assert.AreEqual(5, CheckpointManager.Instance.CurrentRoom, "Room 5 checkpoint saved");
            var vault = Named<Door>("Door_Vault");
            var lever = Object.FindAnyObjectByType<NoiseLever>();
            Assert.IsFalse(vault.IsOpen, "vault starts shut");
            yield return MoveAndLook(new Vector3(7.3f, 0.05f, 88f), new Vector3(8.55f, 1.0f, 88f));
            Assert.IsTrue(interactor.InteractNow(), "could not pull the vault lever");
            Assert.IsTrue(vault.IsOpen, "the lever opens the vault");
            var room5 = RobotBrain.All.Where(r => r.roomIndex == 5).ToArray();
            Assert.AreEqual(2, room5.Length);
            // the player slips into the vault (the robots are blind; the vault is behind a wall)
            yield return MoveAndLook(new Vector3(-7.0f, 0.05f, 91.4f), new Vector3(-7.6f, 1.0f, 93.3f));
            yield return WaitUntil(() => room5.All(r => r.State == RobotState.Investigate), 3f, "both Room 5 robots hear the lever");
            pc.LookAt(new Vector3(-7.6f, 1.0f, 93.3f));
            yield return null;
            Assert.IsTrue(interactor.InteractNow(), "could not take power cell 5");
            Assert.AreEqual(5, inv.Cells);
            Assert.Greater(lever.SecondsLeft, 0f, "still inside the open time");

            yield return MoveAndLook(new Vector3(6.0f, 0.05f, 91.4f), new Vector3(6.0f, 1.0f, 93.2f));
            Assert.IsTrue(interactor.InteractNow(), "could not use the exit panel");
            Assert.AreEqual(5, gm.CellsInserted);
            Assert.AreEqual(5, GameManager.CellsNeeded);
            var exitDoor = Named<Door>("ExitDoor");
            Assert.IsTrue(exitDoor.IsOpen, "exit door opens with five cells");

            yield return new WaitForSeconds(1.2f);
            yield return MoveAndLook(new Vector3(0f, 0.05f, 96.6f), new Vector3(0f, 1.5f, 98f));
            yield return WaitUntil(() => gm.HasWon, 2f, "walking through the exit wins");
            var end = Object.FindAnyObjectByType<EndScreen>();
            Assert.IsTrue(end != null && end.IsShown, "end screen is shown");
            Assert.AreEqual(0, gm.Captures, "the scripted route should not get caught");
        }

        [UnityTest]
        public IEnumerator BeingCaughtInRoom1SendsPlayerBackToStart()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.5f);
            pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            var r1 = RobotBrain.All.First(r => r.roomIndex == 1);
            var start = CheckpointManager.Instance.Current.SpawnPosition;

            pc.Teleport(r1.transform.position + new Vector3(0.3f, 0.05f, 0.3f), Quaternion.identity);
            yield return WaitUntil(() => r1.State == RobotState.Capture, 1f, "contact capture");
            yield return WaitUntil(() => (pc.transform.position - start).magnitude < 0.6f, 3f, "player back at the Room 1 checkpoint");
            yield return null;
            Assert.AreEqual(RobotState.Patrol, r1.State);
            Assert.IsTrue(pc.controlsEnabled);
        }
    }
}

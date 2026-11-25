// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (level flow).
// End-to-end check on the real Scene_Game: every room can be solved with the intended mechanic.
// The player is moved by teleport between steps (this tests the level and systems, not aiming skill).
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
            Assert.AreEqual(3, RobotBrain.All.Count, "three robots");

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

            // ---- Room 3: same idea with the east plate and the west closet; then the exit panel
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

            yield return MoveAndLook(new Vector3(3.0f, 0.05f, 47.4f), new Vector3(3.0f, 1.0f, 49.2f));
            Assert.IsTrue(interactor.InteractNow(), "could not use the exit panel");
            Assert.AreEqual(3, gm.CellsInserted);
            var exitDoor = Named<Door>("ExitDoor");
            Assert.IsTrue(exitDoor.IsOpen, "exit door opens with three cells");

            yield return new WaitForSeconds(1.2f);
            yield return MoveAndLook(new Vector3(0f, 0.05f, 52.6f), new Vector3(0f, 1.5f, 56f));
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

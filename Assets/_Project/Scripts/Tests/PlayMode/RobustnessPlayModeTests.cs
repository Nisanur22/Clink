// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Error handling checks in the real Scene_Game: the playtest log file, and the vault lever after a capture.
using System.Collections;
using System.IO;
using System.Linq;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class RobustnessPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator Load()
        {
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        [UnityTest]
        public IEnumerator ErrorsAreWrittenToThePlaytestLog()
        {
            Assert.IsNotNull(RuntimeLog.FilePath, "log file opened at start-up");
            string marker = "clink-log-test-" + System.Guid.NewGuid().ToString("N");
            LogAssert.Expect(LogType.Error, marker);
            Debug.LogError(marker);
            Debug.Log("plain log " + marker + " (not written)");
            yield return null;
            string text = File.ReadAllText(RuntimeLog.FilePath);
            StringAssert.Contains("[ERROR] (Scene_Game) " + marker, text);
            StringAssert.DoesNotContain("plain log " + marker, text);
        }

        [UnityTest]
        public IEnumerator CaughtWhileTheVaultIsOpenClosesItAgain()
        {
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.Teleport(new Vector3(0f, 0.05f, 77.6f), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.AreEqual(5, CheckpointManager.Instance.CurrentRoom);
            var lever = Object.FindAnyObjectByType<NoiseLever>();
            var vault = Object.FindObjectsByType<Door>().First(d => d.name == "Door_Vault");
            lever.Interact(pc.GetComponent<PlayerInventory>());
            Assert.IsTrue(vault.IsOpen);
            Assert.IsTrue(lever.TimerRunning);
            CheckpointManager.Instance.Respawn();
            yield return null;
            Assert.IsFalse(lever.TimerRunning, "lever reset on respawn");
            Assert.IsFalse(vault.IsOpen, "vault shut again on respawn");
            yield return new WaitForSeconds(lever.cooldown + 0.1f); // the lever's own short cooldown after a pull
            Assert.AreNotEqual("", lever.Prompt, "the lever can be pulled again");
        }
    }
}

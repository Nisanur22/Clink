// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (audio), Nisanur (UI).
// Checks the 19 Dec improvements in the real Scene_Game: door lamps, the robot's alert voice, the HUD noise line,
// the Settings page in the pause menu, and that the saved volumes reach the Audio Mixer.
using System.Collections;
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
    public class PolishPlayModeTests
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
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        [UnityTest]
        public IEnumerator ClosetLampIsRedUntilTheDoorOpensThenGreen()
        {
            var door = Object.FindObjectsByType<Door>().First(d => d.name == "Door_Room2");
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            pc.Teleport(new Vector3(2.2f, 0.05f, 22.6f), Quaternion.identity);
            pc.LookAt(door.transform.position + new Vector3(0f, 2.2f, 0f));
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(door.LampColor.r, 0.8f, "locked = red");
            Assert.Less(door.LampColor.g, 0.3f, "locked = red");
            yield return new WaitForEndOfFrame();
            SaveShot("lamp_locked");
            door.SetOpen(true);
            yield return new WaitForSeconds(1.6f);
            yield return new WaitForEndOfFrame();
            SaveShot("lamp_open");
            Assert.Greater(door.LampColor.g, 0.8f, "open = green");
            Assert.Less(door.LampColor.r, 0.4f, "open = green");
        }

        [UnityTest]
        public IEnumerator RobotPlaysItsAlertOnceWhenItStartsInvestigating()
        {
            var robot = RobotBrain.All.First(r => r.roomIndex == 1);
            var vis = robot.GetComponent<RobotStateVisuals>();
            Assert.IsNotNull(vis.alertClip, "alert clip assigned on PF_Robot");
            int before = vis.AlertsPlayed;
            Vector3 p = robot.transform.position + new Vector3(1.5f, 0f, 0f);
            SoundEventBus.Emit(p, 10f, SoundType.ScrapImpact);
            yield return new WaitForSeconds(GameTuning.Get().reactionDelay + 0.3f);
            Assert.AreEqual(RobotState.Investigate, robot.State);
            Assert.IsNotNull(vis.huhClip, "huh clip assigned on PF_Robot");
            var huh = GameObject.Find("OneShot_" + vis.huhClip.name);
            Assert.IsNotNull(huh, "the robot says huh? after its chirp");
            Assert.AreEqual(AudioGroups.Sfx, huh.GetComponent<AudioSource>().outputAudioMixerGroup, "huh? goes through the SFX group");
            SoundEventBus.Emit(p + Vector3.right, 10f, SoundType.ScrapImpact); // a second sound while already listening
            yield return new WaitForSeconds(GameTuning.Get().reactionDelay + 0.3f);
            Assert.AreEqual(before + 1, vis.AlertsPlayed, "one chirp per investigation, not per sound");
        }

        [UnityTest]
        public IEnumerator HudSaysWhetherTheRobotsCanHearYou()
        {
            foreach (var r in RobotBrain.All.ToArray()) r.gameObject.SetActive(false);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var hud = Object.FindAnyObjectByType<HUDController>();
            pc.useSimulatedInput = true;
            pc.simulatedMove = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.8f);
            StringAssert.StartsWith("Walking", hud.NoiseLine);
            pc.simulatedSneak = true;
            yield return new WaitForSeconds(0.2f);
            StringAssert.StartsWith("Sneaking", hud.NoiseLine);
            pc.simulatedMove = Vector2.zero;
            yield return null;
            yield return null;
            Assert.AreEqual("", hud.NoiseLine);
        }

        [UnityTest]
        public IEnumerator PauseMenuSettingsChangeTheMixer()
        {
            var groups = AudioGroups.Get();
            Assert.IsNotNull(groups, "Resources/SO_AudioGroups");
            Assert.IsNotNull(groups.mixer, "mixer in SO_AudioGroups");
            float old = GameSettings.Music;
            try
            {
                var pause = Object.FindAnyObjectByType<PauseMenu>();
                pause.SetPaused(true);
                pause.OpenSettings();
                yield return null;
                Assert.IsTrue(pause.SettingsOpen);
                GameSettings.Music = 0.5f;
                yield return null;
                Assert.IsTrue(groups.mixer.GetFloat("MusicVolume", out float db), "MusicVolume is exposed on MainMixer");
                Assert.AreEqual(-6.02f, db, 0.05f);
                yield return new WaitForEndOfFrame();
                SaveShot("ui_settings_pause");
                pause.CloseSettings();
                Assert.IsFalse(pause.SettingsOpen);
                pause.SetPaused(false);
            }
            finally { GameSettings.Music = old; }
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

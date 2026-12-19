// AI-assisted: Claude (Anthropic), 2026-11-26. Reviewed by: Nisanur.
// Opens the main menu, the How to play page, the HUD and the pause menu, checks the rows work with the keyboard
// model (selection), and saves a screenshot of each to AgentBridge/shots/ui_*.png for a visual check.
using System.Collections;
using System.IO;
using System.Linq;
using Clink.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Clink.Tests
{
    public class MenuUiTest
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "AgentBridge", "shots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "ui_" + name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static Button Row(string label)
        {
            return Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == "Button_" + label);
        }

        [UnityTest]
        public IEnumerator MainMenuAndPauseMenuWork()
        {
            SceneManager.LoadScene("Scene_MainMenu");
            yield return null;
            yield return new WaitForSecondsRealtime(1.0f);
            Assert.IsNotNull(Row("Start game"), "Start game row");
            Assert.IsNotNull(Row("How to play"), "How to play row");
            Assert.AreEqual(Row("Start game").gameObject, EventSystem.current.currentSelectedGameObject, "first row is selected for keyboard use");
            Assert.IsNotNull(Resources.Load<Font>("UI/ChakraPetch-Medium"), "UI font in Resources");
            Assert.IsNotNull(Resources.Load<Texture2D>("UI/menu_bg"), "menu background in Resources");
            yield return Shot("menu");

            EventSystem.current.SetSelectedGameObject(Row("Credits").gameObject);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("menu_selected");

            Row("How to play").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            var back = Object.FindObjectsByType<Button>().Where(b => b.name == "Button_Back").ToArray();
            Assert.IsTrue(back.Any(b => b.gameObject.activeInHierarchy), "How to play page is open with a Back row");
            yield return Shot("howto");
            back.First(b => b.gameObject.activeInHierarchy).onClick.Invoke();
            yield return null;

            // 19 Dec: Settings page from the main menu, and the menu music
            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu.MusicSource, "menu music source");
            Assert.IsTrue(menu.MusicSource.isPlaying, "menu music plays");
            Row("Settings").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(Object.FindObjectsByType<Slider>().Any(s => s.gameObject.activeInHierarchy), "volume sliders shown");
            yield return Shot("settings");
            Object.FindObjectsByType<Button>().First(b => b.name == "Button_Back" && b.gameObject.activeInHierarchy).onClick.Invoke();
            yield return null;

            Row("Start game").onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual("Scene_Game", SceneManager.GetActiveScene().name, "Start game loads the level");
            yield return Shot("hud");

            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.SetPaused(true);
            yield return null;
            yield return new WaitForEndOfFrame();
            Assert.AreEqual(Row("Resume").gameObject, EventSystem.current.currentSelectedGameObject, "Resume is selected in the pause menu");
            Assert.IsNotNull(Row("Quit game"), "pause menu has a Quit game row (G8)");
            yield return Shot("pause");
            pause.SetPaused(false);
        }
    }
}

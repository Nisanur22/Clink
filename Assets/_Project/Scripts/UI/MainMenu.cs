// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Main menu scene: Start, Credits, Quit.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Clink.UI
{
    public class MainMenu : MonoBehaviour
    {
        public string gameScene = "Scene_Game";
        [TextArea(6, 20)]
        public string credits =
            "CLINK — by Clinkers\n" +
            "Bünyamin Aslan · Yusuf Berk Şahan · Özge Ceren Tekatlı · Nisanur Yılmaz\n\n" +
            "Laboratory_Pack — Unity Asset Store (Standard Unity Asset Store EULA)\n" +
            "\"Robot Sphere\" by Razgrizzz Demon — Unity Asset Store (Standard Unity Asset Store EULA)\n" +
            "Sound effects: synthesised by our own script (Tools/make_sfx.py, written with Claude) — team-owned\n\n" +
            "Made with AI assistance (Claude, Anthropic); see our prompt log.";

        GameObject menuRoot, creditsRoot;

        void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var canvas = UIFactory.Canvas("MainMenu", 0).transform;
            canvas.SetParent(transform, false);
            UIFactory.Panel(canvas, "Bg", new Color(0.05f, 0.06f, 0.08f, 0.6f), Vector2.zero, Vector2.one);
            menuRoot = new GameObject("Menu", typeof(RectTransform));
            menuRoot.transform.SetParent(canvas, false);
            var mr = menuRoot.GetComponent<RectTransform>();
            mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one; mr.offsetMin = mr.offsetMax = Vector2.zero;
            var title = UIFactory.Text(menuRoot.transform, "Title", "CLINK", 160, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1200, 200));
            title.color = new Color(1f, 0.6f, 0.2f);
            UIFactory.Text(menuRoot.transform, "Tag", "Every sound is a choice.", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1200, 60));
            UIFactory.Button(menuRoot.transform, "Start", new Vector2(0, 20), () => SceneManager.LoadScene(gameScene));
            UIFactory.Button(menuRoot.transform, "Credits", new Vector2(0, -70), () => ShowCredits(true));
            UIFactory.Button(menuRoot.transform, "Quit", new Vector2(0, -160), Quit);

            creditsRoot = UIFactory.Panel(canvas, "Credits", new Color(0.03f, 0.04f, 0.05f, 0.95f), Vector2.zero, Vector2.one).gameObject;
            var ct = UIFactory.Text(creditsRoot.transform, "Text", credits, 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1600, 600));
            ct.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Button(creditsRoot.transform, "Back", new Vector2(0, -330), () => ShowCredits(false));
            creditsRoot.SetActive(false);
        }

        void ShowCredits(bool on)
        {
            creditsRoot.SetActive(on);
            menuRoot.SetActive(!on);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

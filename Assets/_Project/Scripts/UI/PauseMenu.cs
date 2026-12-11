// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Esc: Resume / Restart / Main menu. R: back to the room checkpoint.
using Clink.Core;
using Clink.Player;
using UnityEngine;

namespace Clink.UI
{
    public class PauseMenu : MonoBehaviour
    {
        public bool IsPaused { get; private set; }
        PlayerController player;
        GameObject root;
        UnityEngine.UI.Button resume;

        void Awake()
        {
            player = FindAnyObjectByType<PlayerController>();
            var canvas = UIFactory.Canvas("PauseMenu", 50).transform;
            canvas.SetParent(transform, false);
            root = UIFactory.Panel(canvas, "Dim", Palette.Steel.A(0.82f), Vector2.zero, Vector2.one).gameObject;
            UIFactory.Gradient(root.transform, "Column", Palette.Steel.A(0.9f), Palette.Steel.A(0f), Vector2.zero, new Vector2(0.6f, 1f));
            UIFactory.Text(root.transform, "Title", "Paused", 110, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(112f, -250f), new Vector2(900f, 140f), true);
            var col = UIFactory.Column(root.transform, "Rows", new Vector2(110f, -430f), 640f);
            resume = UIFactory.MenuItem(col, "Resume", Resume);
            var restart = UIFactory.MenuItem(col, "Restart level", () => { SetPaused(false); GameManager.Instance?.ReloadLevel(); });
            var menu = UIFactory.MenuItem(col, "Main menu", () => { SetPaused(false); GameManager.Instance?.GoToMainMenu(); });
            UIFactory.LinkVertical(resume, restart, menu);
            root.SetActive(false);
        }

        void Update()
        {
            if (player == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.HasWon) return;
            if (player.Input.Pause.WasPressedThisFrame()) SetPaused(!IsPaused);
            if (!IsPaused && player.controlsEnabled && player.Input.Restart.WasPressedThisFrame()) gm?.RestartFromCheckpoint();
        }

        public void Resume() { SetPaused(false); }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            root.SetActive(paused);
            if (paused) UIFactory.Select(resume);
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            AudioListener.pause = paused;
        }
    }
}

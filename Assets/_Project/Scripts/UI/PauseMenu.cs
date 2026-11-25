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

        void Awake()
        {
            player = FindAnyObjectByType<PlayerController>();
            var canvas = UIFactory.Canvas("PauseMenu", 50).transform;
            canvas.SetParent(transform, false);
            root = UIFactory.Panel(canvas, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.75f), Vector2.zero, Vector2.one).gameObject;
            UIFactory.Text(root.transform, "Title", "Paused", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(800, 120));
            UIFactory.Button(root.transform, "Resume", new Vector2(0, 60), Resume);
            UIFactory.Button(root.transform, "Restart", new Vector2(0, -30), () => { SetPaused(false); GameManager.Instance?.ReloadLevel(); });
            UIFactory.Button(root.transform, "Main menu", new Vector2(0, -120), () => { SetPaused(false); GameManager.Instance?.GoToMainMenu(); });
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
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            AudioListener.pause = paused;
        }
    }
}

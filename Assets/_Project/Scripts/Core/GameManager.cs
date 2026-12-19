// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// AI-assisted: Claude (Anthropic), 2026-12-17 (win sound). Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (cells needed set per level: 5 in the five-room lab).
// Cells, win and lose, restart. One per game scene.
using System;
using Clink.Player;
using Clink.Robot;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Clink.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int DefaultCellsNeeded = 3;
        /// <summary>Cells the exit panel needs in the running level (the scene's GameManager decides; 3 when there is none).</summary>
        public static int CellsNeeded => Instance != null ? Mathf.Max(1, Instance.cellsNeeded) : DefaultCellsNeeded;
        public int CellsInserted { get; private set; }
        public bool HasWon { get; private set; }
        public bool IsRespawning { get; private set; }
        public float ElapsedTime => (HasWon ? winTime : Time.time) - startTime;
        public int Captures { get; private set; }

        public event Action OnCellsInsertedChanged;
        public event Action OnWin;
        public event Action OnCaught;

        [Tooltip("Seconds the ! stays on screen before the player is sent back.")]
        public float captureDelay = 1.2f;
        [Tooltip("Power cells the exit panel needs. The five-room lab uses 5.")]
        public int cellsNeeded = DefaultCellsNeeded;
        public string mainMenuScene = "Scene_MainMenu";
        [Tooltip("Played when the robot catches the player.")]
        public AudioClip caughtClip;
        public AudioSource sfxSource;
        [Tooltip("Played once when the player escapes.")]
        public AudioClip winClip;
        [Range(0f, 1f)] public float winVolume = 1f;

        float startTime;
        float winTime;
        float respawnAt;

        void Awake()
        {
            Instance = this;
            startTime = Time.time;
            Time.timeScale = 1f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (IsRespawning && Time.unscaledTime >= respawnAt)
            {
                IsRespawning = false;
                CheckpointManager.Instance?.Respawn();
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) pc.controlsEnabled = true;
            }
        }

        public void PlayerCaught(RobotBrain by)
        {
            if (IsRespawning || HasWon) return;
            Captures++;
            IsRespawning = true;
            respawnAt = Time.unscaledTime + captureDelay;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) pc.controlsEnabled = false;
            if (sfxSource != null && caughtClip != null) sfxSource.PlayOneShot(caughtClip);
            OnCaught?.Invoke();
        }

        /// <summary>R key: back to the room checkpoint immediately.</summary>
        public void RestartFromCheckpoint()
        {
            if (HasWon || IsRespawning) return;
            CheckpointManager.Instance?.Respawn();
        }

        public void InsertCells(int count)
        {
            if (count <= 0) return;
            CellsInserted = Mathf.Min(CellsNeeded, CellsInserted + count);
            OnCellsInsertedChanged?.Invoke();
        }

        public void Win()
        {
            if (HasWon) return;
            HasWon = true;
            if (sfxSource != null && winClip != null) sfxSource.PlayOneShot(winClip, winVolume);
            winTime = Time.time;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) pc.controlsEnabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            OnWin?.Invoke();
        }

        public void ReloadLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }

        // Pause menu "Quit game" (course rule G8: pause and quit from inside the game).
        public static void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

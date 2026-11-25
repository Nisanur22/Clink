// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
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

        public const int CellsNeeded = 3;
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
        public string mainMenuScene = "Scene_MainMenu";
        [Tooltip("Played when the robot catches the player.")]
        public AudioClip caughtClip;
        public AudioSource sfxSource;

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
    }
}

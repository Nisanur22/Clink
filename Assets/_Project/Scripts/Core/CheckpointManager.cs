// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge.
// Saves the room entrance automatically and puts the player back there.
// AI-assisted: Claude (Anthropic), 2026-12-19: cells already put in the exit panel are not given back on respawn
// (the panel is now in the last room, so this could open the exit early); the vault lever resets.
using System.Collections.Generic;
using System.Linq;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using UnityEngine;

namespace Clink.Core
{
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        public PlayerController player;
        public int CurrentRoom { get; private set; } = 1;
        public Checkpoint Current { get; private set; }
        /// <summary>Number of rooms in the level (highest checkpoint room index).</summary>
        public int RoomCount => checkpoints != null && checkpoints.Length > 0 ? checkpoints.Max(c => c.roomIndex) : 1;

        Checkpoint[] checkpoints;
        int savedCells;
        int savedInserted;
        readonly List<PowerCell> cellsTakenSinceCheckpoint = new List<PowerCell>();

        void Awake()
        {
            Instance = this;
            checkpoints = FindObjectsByType<Checkpoint>().OrderBy(c => c.roomIndex).ToArray();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            Current = checkpoints.FirstOrDefault(c => c.roomIndex == 1) ?? checkpoints.FirstOrDefault();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start() { Save(Current); }

        void Update()
        {
            if (player == null) return;
            foreach (var cp in checkpoints)
            {
                if (cp.roomIndex > CurrentRoom && cp.Contains(player.transform.position)) Save(cp);
            }
        }

        void Save(Checkpoint cp)
        {
            if (cp == null) return;
            Current = cp;
            CurrentRoom = cp.roomIndex;
            var inv = player != null ? player.GetComponent<PlayerInventory>() : null;
            savedCells = inv != null ? inv.Cells : 0;
            savedInserted = GameManager.Instance != null ? GameManager.Instance.CellsInserted : 0;
            cellsTakenSinceCheckpoint.Clear();
        }

        public void NotifyCellTaken(PowerCell cell) { cellsTakenSinceCheckpoint.Add(cell); }

        /// <summary>Back to the current room's entrance; that room's robot and cells reset. Scraps are kept.</summary>
        public void Respawn()
        {
            if (player == null || Current == null) return;
            player.Teleport(Current.SpawnPosition, Current.SpawnRotation);
            var inv = player.GetComponent<PlayerInventory>();
            int insertedSince = GameManager.Instance != null ? GameManager.Instance.CellsInserted - savedInserted : 0;
            if (inv != null) inv.SetCells(Mathf.Max(0, savedCells - insertedSince));
            foreach (var c in cellsTakenSinceCheckpoint) if (c != null) c.Restore();
            cellsTakenSinceCheckpoint.Clear();
            foreach (var r in RobotBrain.All.ToArray())
                if (r.roomIndex == CurrentRoom) r.ResetRobot();
            foreach (var lever in FindObjectsByType<NoiseLever>()) lever.ResetLever();
        }
    }
}

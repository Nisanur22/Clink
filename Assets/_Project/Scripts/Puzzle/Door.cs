// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// A door that slides its panel(s) open. Linked to a pressure plate or to the exit panel.
using UnityEngine;
using UnityEngine.AI;
using Clink.Core;

namespace Clink.Puzzle
{
    public class Door : MonoBehaviour
    {
        [Tooltip("Moving parts and how far each one slides (local space) when open.")]
        public Transform[] panels;
        public Vector3[] openOffsets;
        [Tooltip("Blocks the robot's path while closed.")]
        public NavMeshObstacle obstacle;
        public AudioSource audioSource;
        public AudioClip openClip;
        [Tooltip("While the player stands in this world-space box (doorway + room behind it) the door will not close, so nobody gets locked in.")]
        public Vector3 holdCenter;
        public Vector3 holdSize;

        public bool IsOpen { get; private set; }
        public float OpenAmount { get; private set; }
        /// <summary>The door was told to close but is waiting for the player to step out.</summary>
        public bool ClosePending { get; private set; }

        Transform player;

        Vector3[] closedPositions;
        float openTime;

        void Awake()
        {
            openTime = Mathf.Max(0.05f, GameTuning.Get().doorOpenTime);
            if (panels == null) panels = new Transform[0];
            closedPositions = new Vector3[panels.Length];
            for (int i = 0; i < panels.Length; i++) closedPositions[i] = panels[i] != null ? panels[i].localPosition : Vector3.zero;
            if (obstacle == null) obstacle = GetComponentInChildren<NavMeshObstacle>();
        }

        public void SetOpen(bool open)
        {
            if (open) ClosePending = false;
            if (!open && IsOpen && PlayerInHoldArea()) { ClosePending = true; return; }
            if (open == IsOpen) return;
            IsOpen = open;
            if (audioSource != null && openClip != null) audioSource.PlayOneShot(openClip);
        }

        public bool PlayerInHoldArea()
        {
            if (holdSize == Vector3.zero) return false;
            if (player == null)
            {
                var pc = FindAnyObjectByType<Clink.Player.PlayerController>();
                if (pc == null) return false;
                player = pc.transform;
            }
            return new Bounds(holdCenter, holdSize).Contains(player.position + Vector3.up * 0.9f);
        }

        void Update()
        {
            if (ClosePending && !PlayerInHoldArea()) { ClosePending = false; SetOpen(false); }
            float target = IsOpen ? 1f : 0f;
            OpenAmount = Mathf.MoveTowards(OpenAmount, target, Time.deltaTime / openTime);
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                Vector3 off = openOffsets != null && i < openOffsets.Length ? openOffsets[i] : Vector3.up * 3f;
                panels[i].localPosition = closedPositions[i] + off * Mathf.SmoothStep(0f, 1f, OpenAmount);
            }
            if (obstacle != null) obstacle.enabled = OpenAmount < 0.95f;
        }

        void OnDrawGizmosSelected()
        {
            if (holdSize == Vector3.zero) return;
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.4f);
            Gizmos.DrawWireCube(holdCenter, holdSize);
        }
    }
}

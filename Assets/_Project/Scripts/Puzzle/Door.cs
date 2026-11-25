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

        public bool IsOpen { get; private set; }
        public float OpenAmount { get; private set; }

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
            if (open == IsOpen) return;
            IsOpen = open;
            if (audioSource != null && openClip != null) audioSource.PlayOneShot(openClip);
        }

        void Update()
        {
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
    }
}

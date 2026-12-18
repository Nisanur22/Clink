// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// A door that slides its panel(s) open. Linked to a pressure plate or to the exit panel.
// AI-assisted: Claude (Anthropic), 2026-12-19 (status lamp: red locked, amber waiting, green open). Reviewed by: Özge.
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
        [Tooltip("Small lamp over the door: red = locked, amber = moving or waiting for you to step out, green = open.")]
        public bool showLamp = true;
        public Vector3 lampLocalPosition = new Vector3(0f, 2.7f, 0f);
        public Vector3 lampSize = new Vector3(0.8f, 0.08f, 1.1f); // deeper than the wall: shows on both sides of the frame
        public Color LampColor { get; private set; }

        static readonly Color LockedColor = new Color(1f, 0.12f, 0.08f);
        static readonly Color WaitColor = new Color(1f, 0.6f, 0.1f);
        static readonly Color OpenColor = new Color(0.2f, 1f, 0.35f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Renderer lamp;
        Light lampLight;
        MaterialPropertyBlock lampMpb;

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
            if (showLamp) CreateLamp();
        }

        void CreateLamp()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StatusLamp";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = lampLocalPosition;
            go.transform.localScale = lampSize;
            lamp = go.GetComponent<Renderer>();
            lamp.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var m = new Material(shader);
                m.EnableKeyword("_EMISSION");
                lamp.sharedMaterial = m;
            }
            lampMpb = new MaterialPropertyBlock();
            var lightGo = new GameObject("StatusLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = Vector3.down * 0.6f;
            lampLight = lightGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.range = 4f;
            lampLight.intensity = 2.2f;
            lampLight.shadows = LightShadows.None;
            PaintLamp(LockedColor);
        }

        void PaintLamp(Color c)
        {
            LampColor = c;
            if (lamp == null) return;
            lamp.GetPropertyBlock(lampMpb);
            lampMpb.SetColor(BaseColorId, c);
            lampMpb.SetColor(EmissionId, c * 3f);
            lamp.SetPropertyBlock(lampMpb);
            if (lampLight != null) lampLight.color = c;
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
            if (showLamp)
            {
                Color c = ClosePending ? WaitColor : OpenAmount >= 0.95f ? OpenColor : OpenAmount > 0.01f ? WaitColor : LockedColor;
                if (c != LampColor) PaintLamp(c);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (holdSize == Vector3.zero) return;
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.4f);
            Gizmos.DrawWireCube(holdCenter, holdSize);
        }
    }
}

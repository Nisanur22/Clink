// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// AI-assisted: Claude (Anthropic), 2026-12-17 (volume). Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (slow glow pulse while it waits, so players notice it). Reviewed by: Özge Ceren.
// Only the heavy robot can press it. Opens the linked door; the door closes 8 s after the robot leaves.
using Clink.Core;
using Clink.Robot;
using Clink.Sound;
using UnityEngine;

namespace Clink.Puzzle
{
    public class PressurePlate : MonoBehaviour
    {
        public Door linkedDoor;
        public Vector2 size = new Vector2(1.6f, 1.6f);
        public Renderer indicator;
        public AudioClip clickClip;
        [Range(0f, 1f)] public float clickVolume = 1f;

        public bool IsPressed { get; private set; }
        public bool RobotOnPlate { get; private set; }

        GameTuning tuning;
        float robotTime;
        float releaseTime = -999f;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            tuning = GameTuning.Get();
            mpb = new MaterialPropertyBlock();
        }

        void Update()
        {
            RobotOnPlate = false;
            foreach (var r in RobotBrain.All)
            {
                if (IsOnPlate(r.transform.position)) { RobotOnPlate = true; break; }
            }

            if (RobotOnPlate)
            {
                robotTime += Time.deltaTime;
                if (!IsPressed && robotTime >= tuning.plateTriggerDelay) Press();
            }
            else
            {
                if (robotTime > 0f) releaseTime = Time.time;
                robotTime = 0f;
                if (IsPressed && Time.time - releaseTime >= tuning.doorStaysOpen) Release();
            }
            // waiting for the robot: breathe the orange glow so the plate draws the eye
            if (!IsPressed) SetGlow(IdleColor * (0.75f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f))));
        }

        public bool IsOnPlate(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.y * 0.5f && local.y > -0.5f && local.y < 2.5f;
        }

        void Press()
        {
            IsPressed = true;
            SoundEventBus.Emit(transform.position, tuning.plateClickRadius, SoundType.PlateClick);
            SfxPlayer.PlayAt(clickClip, transform.position, clickVolume, 0f);
            if (linkedDoor != null) linkedDoor.SetOpen(true);
            SetGlow(new Color(0.2f, 1f, 0.3f));
        }

        void Release()
        {
            IsPressed = false;
            if (linkedDoor != null) linkedDoor.SetOpen(false);
            SetGlow(IdleColor);
        }

        static readonly Color IdleColor = new Color(1f, 0.55f, 0.1f);

        void Start() { SetGlow(IdleColor); }

        void SetGlow(Color c)
        {
            if (indicator == null) return;
            indicator.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, c * 2f);
            indicator.SetPropertyBlock(mpb);
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.6f);
            Gizmos.DrawWireCube(new Vector3(0f, 0.05f, 0f), new Vector3(size.x, 0.1f, size.y));
        }
    }
}

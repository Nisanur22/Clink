// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// First-person movement: walk is loud (footstep sound events), sneak (Left Shift) is silent.
// AI-assisted: Claude (Anthropic), 2026-12-19 (mouse settings, noise readout for the HUD). Reviewed by: Bünyamin.
using Clink.Core;
using Clink.Sound;
using UnityEngine;

namespace Clink.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraPivot;
        public bool controlsEnabled = true;

        [Header("Audio (optional)")]
        public AudioSource footstepSource;
        public AudioClip[] footstepClips;

        [Header("Testing (overrides input when set)")]
        public bool useSimulatedInput;
        public Vector2 simulatedMove;
        public bool simulatedSneak;

        public ClinkInput Input { get; private set; }
        public bool IsSneaking { get; private set; }
        public bool IsMoving { get; private set; }
        public float CurrentSpeed { get; private set; }
        public int FootstepsEmitted { get; private set; }
        /// <summary>Time.time of the last footstep the robots could hear (HUD noise indicator).</summary>
        public float LastNoiseTime { get; private set; } = -99f;

        CharacterController cc;
        GameTuning tuning;
        float pitch;
        float yaw;
        float verticalVelocity;
        float stepTimer;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            tuning = GameTuning.Get();
            Input = new ClinkInput();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            yaw = transform.eulerAngles.y;
        }

        void OnEnable() { Input.Enable(); }
        void OnDisable() { Input.Disable(); }
        void OnDestroy() { Input.Dispose(); }

        void Start()
        {
            if (!useSimulatedInput)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void Update()
        {
            bool canControl = controlsEnabled && Time.timeScale > 0f;
            Vector2 move = Vector2.zero;
            bool sneak = false;

            if (canControl)
            {
                if (useSimulatedInput)
                {
                    move = simulatedMove;
                    sneak = simulatedSneak;
                }
                else
                {
                    move = Input.Move.ReadValue<Vector2>();
                    sneak = Input.Sneak.IsPressed();
                    Vector2 look = Input.Look.ReadValue<Vector2>() * (tuning.mouseSensitivity * GameSettings.MouseSensitivity);
                    if (GameSettings.InvertY) look.y = -look.y;
                    yaw += look.x;
                    pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                }
            }

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            IsSneaking = sneak;
            float speed = sneak ? tuning.sneakSpeed : tuning.walkSpeed;
            Vector3 dir = transform.right * move.x + transform.forward * move.y;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            Vector3 horizontal = dir * speed;

            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += Physics.gravity.y * Time.deltaTime;

            cc.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

            CurrentSpeed = horizontal.magnitude;
            IsMoving = CurrentSpeed > 0.1f;
            UpdateFootsteps();
        }

        void UpdateFootsteps()
        {
            if (!IsMoving || IsSneaking)
            {
                stepTimer = 0f;
                return;
            }
            stepTimer += Time.deltaTime;
            if (stepTimer >= tuning.footstepInterval)
            {
                stepTimer = 0f;
                FootstepsEmitted++;
                LastNoiseTime = Time.time;
                SoundEventBus.Emit(transform.position, tuning.walkingRadius, SoundType.Footstep);
                if (footstepSource != null && footstepClips != null && footstepClips.Length > 0)
                {
                    footstepSource.pitch = Random.Range(0.92f, 1.08f);
                    footstepSource.PlayOneShot(footstepClips[Random.Range(0, footstepClips.Length)]);
                }
            }
        }

        /// <summary>Moves the player without the CharacterController blocking it (respawn).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            cc.enabled = false;
            transform.position = position;
            yaw = rotation.eulerAngles.y;
            pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            verticalVelocity = 0f;
            cc.enabled = true;
        }

        /// <summary>Aims the view at a point (used by tests and cutscene-free scripted checks).</summary>
        public void LookAt(Vector3 point)
        {
            Vector3 from = cameraPivot != null ? cameraPivot.position : transform.position;
            Vector3 d = point - from;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
    }
}

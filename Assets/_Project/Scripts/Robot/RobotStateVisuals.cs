// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Makes the AI readable (USP 3): eye light colour, ?/! icon, motor sound pitch, alert voice.
// AI-assisted: Claude (Anthropic), 2026-12-19 (alert voice, README sound #5).
using Clink.Sound;
using UnityEngine;

namespace Clink.Robot
{
    [RequireComponent(typeof(RobotBrain))]
    public class RobotStateVisuals : MonoBehaviour
    {
        public Light eyeLight;
        public Renderer[] eyeRenderers;
        public TextMesh stateIcon;
        public AudioSource motorAudio;
        [Tooltip("Short 3D chirp when the robot hears something and goes to look (README sound list #5).")]
        public AudioClip alertClip;
        [Range(0f, 1f)] public float alertVolume = 0.55f;
        public int AlertsPlayed { get; private set; }

        public Color patrolColor = new Color(0.25f, 0.55f, 1f);
        public Color investigateColor = new Color(1f, 0.8f, 0.15f);
        public Color captureColor = new Color(1f, 0.15f, 0.1f);

        public Color CurrentColor { get; private set; }
        public string CurrentIcon => stateIcon != null && stateIcon.gameObject.activeSelf ? stateIcon.text : "";

        RobotBrain brain;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            brain = GetComponent<RobotBrain>();
            mpb = new MaterialPropertyBlock();
        }

        void OnEnable() { brain.OnStateChanged += OnChanged; }
        void OnDisable() { brain.OnStateChanged -= OnChanged; }
        void Start() { Apply(brain.State); }

        void OnChanged(RobotState prev, RobotState next)
        {
            Apply(next);
            // only when it starts listening: re-targeting to a newer sound while already investigating stays quiet
            if (next == RobotState.Investigate && prev != RobotState.Investigate)
            {
                AlertsPlayed++;
                SfxPlayer.PlayAt(alertClip, transform.position + Vector3.up * 1.2f, alertVolume, 0.04f);
            }
        }

        void Apply(RobotState s)
        {
            Color c;
            string icon;
            float pitch;
            switch (s)
            {
                case RobotState.Investigate: c = investigateColor; icon = "?"; pitch = 1.25f; break;
                case RobotState.ReturnToPatrol: c = investigateColor; icon = ""; pitch = 1.0f; break;
                case RobotState.Capture: c = captureColor; icon = "!"; pitch = 1.5f; break;
                default: c = patrolColor; icon = ""; pitch = 0.9f; break;
            }
            CurrentColor = c;
            if (eyeLight != null) eyeLight.color = c;
            if (eyeRenderers != null)
            {
                foreach (var r in eyeRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(EmissionId, c * 2.5f);
                    mpb.SetColor(BaseColorId, c);
                    r.SetPropertyBlock(mpb);
                }
            }
            if (stateIcon != null)
            {
                stateIcon.text = icon;
                stateIcon.color = c;
                stateIcon.gameObject.SetActive(icon.Length > 0);
            }
            if (motorAudio != null) motorAudio.pitch = pitch;
        }

        void LateUpdate()
        {
            if (stateIcon == null || !stateIcon.gameObject.activeSelf) return;
            var cam = Camera.main;
            if (cam != null) stateIcon.transform.rotation = Quaternion.LookRotation(stateIcon.transform.position - cam.transform.position);
        }
    }
}

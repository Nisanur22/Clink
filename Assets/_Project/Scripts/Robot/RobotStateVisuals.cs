// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Makes the AI readable (USP 3): eye light colour, ?/! icon, motor sound pitch, alert voice.
// AI-assisted: Claude (Anthropic), 2026-12-19 (alert voice, README sound #5).
// AI-assisted: Claude (Anthropic), 2026-12-25 ("huh?" voice after the alert, README sound #21). Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch: "?.." while the model thinks, purple eye and "?!" while it
// checks its hunch, and a purple ring on the floor where it will look). Reviewed by: Bünyamin.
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
        [Tooltip("Own recording: the robot says \"huh?\" once, right after the alert chirp (README sound list #21).")]
        public AudioClip huhClip;
        [Range(0f, 1f)] public float huhVolume = 1f;
        [Tooltip("Seconds after the \"?\" appears, so the voice follows the chirp instead of covering it.")]
        public float huhDelay = 0.5f;
        public int AlertsPlayed { get; private set; }

        public Color patrolColor = new Color(0.25f, 0.55f, 1f);
        public Color investigateColor = new Color(1f, 0.8f, 0.15f);
        public Color captureColor = new Color(1f, 0.15f, 0.1f);
        public Color hunchColor = new Color(0.78f, 0.35f, 1f);

        /// <summary>The floor ring that shows where the robot will check its hunch (null when there is none).</summary>
        public LineRenderer HunchRing { get; private set; }
        static Material ringMat;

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
                SfxPlayer.PlayAt(huhClip, transform.position + Vector3.up * 1.2f, huhVolume, 0.04f, huhDelay);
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
                case RobotState.Hunch: c = hunchColor; icon = "?!"; pitch = 1.3f; break;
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

        void Update()
        {
            // "?.." while the hunch model is thinking about where the player went
            if (stateIcon != null && brain.State == RobotState.Investigate)
            {
                string want = brain.IsThinking ? "?.." : "?";
                if (stateIcon.text != want) stateIcon.text = want;
            }
            UpdateHunchRing();
        }

        void UpdateHunchRing()
        {
            var m = brain.Machine;
            bool show = (brain.State == RobotState.Investigate && m.HasHunch) || brain.State == RobotState.Hunch;
            if (!show)
            {
                if (HunchRing != null) HunchRing.gameObject.SetActive(false);
                return;
            }
            if (HunchRing == null) HunchRing = MakeRing();
            Vector3 p = brain.State == RobotState.Hunch ? m.InvestigateTarget : m.HunchPoint;
            HunchRing.transform.position = p + Vector3.up * 0.06f;
            if (!HunchRing.gameObject.activeSelf) HunchRing.gameObject.SetActive(true);
            // the URP Unlit material ignores vertex colours, so the pulse goes into the material colour
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 6f);
            ringMat.color = hunchColor * (0.55f + 0.6f * pulse);
        }

        LineRenderer MakeRing()
        {
            if (ringMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                ringMat = new Material(shader) { color = hunchColor };
            }
            var go = new GameObject(name + "_HunchRing");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 40;
            lr.widthMultiplier = 0.08f;
            lr.material = ringMat;
            const float r = 1.2f;
            for (int i = 0; i < lr.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / lr.positionCount;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            go.SetActive(false);
            return lr;
        }

        void OnDestroy()
        {
            if (HunchRing != null) Destroy(HunchRing.gameObject);
        }

        void LateUpdate()
        {
            if (stateIcon == null || !stateIcon.gameObject.activeSelf) return;
            var cam = Camera.main;
            if (cam != null) stateIcon.transform.rotation = Quaternion.LookRotation(stateIcon.transform.position - cam.transform.position);
        }
    }
}

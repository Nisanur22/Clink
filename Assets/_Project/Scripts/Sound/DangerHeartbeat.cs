// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Berk (sound).
// A low heartbeat that fades in when a hunting robot gets close to the player and speeds up the closer it is.
// Tells the player "you are in danger" without any extra UI. Only the player hears it (no SoundEventBus).
using Clink.Player;
using Clink.Robot;
using UnityEngine;

namespace Clink.Sound
{
    [RequireComponent(typeof(AudioSource))]
    public class DangerHeartbeat : MonoBehaviour
    {
        [Tooltip("A hunting (investigating) robot closer than this starts the heartbeat.")]
        public float huntRange = 8f;
        [Tooltip("Any robot closer than this starts it too, even on patrol.")]
        public float nearRange = 3.5f;
        [Range(0f, 1f)] public float maxVolume = 0.7f;
        public float fadeSpeed = 1.5f;

        /// <summary>0 = calm, 1 = a robot is right next to the player.</summary>
        public float Danger { get; private set; }
        AudioSource source;
        PlayerController player;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            if (source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = AudioGroups.Sfx;
        }

        void Update()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            float target = player != null && player.controlsEnabled && Time.timeScale > 0f ? DangerFor(player.transform.position) : 0f;
            Danger = Mathf.MoveTowards(Danger, target, Time.unscaledDeltaTime * fadeSpeed);
            if (source.clip == null) return;
            source.volume = maxVolume * Danger;
            source.pitch = Mathf.Lerp(0.95f, 1.45f, Danger); // faster beat when closer
            if (Danger > 0.01f && !source.isPlaying) source.Play();
            else if (Danger <= 0.01f && source.isPlaying) source.Stop();
        }

        /// <summary>How close the nearest threatening robot is (0..1). Public for tests.</summary>
        public float DangerFor(Vector3 playerPos)
        {
            float best = 0f;
            foreach (var r in RobotBrain.All)
            {
                if (r == null) continue;
                float d = Vector3.Distance(r.transform.position, playerPos);
                bool hunting = r.State == RobotState.Investigate || r.State == RobotState.Hunch || r.State == RobotState.Capture;
                float range = hunting ? huntRange : nearRange;
                if (d < range) best = Mathf.Max(best, 1f - d / range);
            }
            return Mathf.Clamp01(best * 1.4f);
        }
    }
}

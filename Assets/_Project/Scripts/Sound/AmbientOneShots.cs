// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Berk (sound).
// 19 Dec (error handling): PlayOne works even before Awake ran (no null AudioSource).
// Distant lab noises (metal creaks, steam, a far-off clank) at random places now and then, so the level never
// sounds empty. These are ONLY for the player's ears: they never go through the SoundEventBus, so robots
// cannot hear them and they never change the gameplay. Routed to the Ambience mixer group.
using UnityEngine;

namespace Clink.Sound
{
    [RequireComponent(typeof(AudioSource))]
    public class AmbientOneShots : MonoBehaviour
    {
        public AudioClip[] clips;
        [Tooltip("Where the sounds can come from. Points close to the player are skipped, so it always sounds distant.")]
        public Transform[] points;
        [Tooltip("Random wait between two sounds (seconds).")]
        public Vector2 interval = new Vector2(9f, 20f);
        public float minDistanceFromPlayer = 8f;
        [Range(0f, 1f)] public float volume = 0.6f;

        public int Played { get; private set; }
        AudioSource source;
        Transform listener;
        float nextAt;
        int lastClip = -1;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 4f;
            source.maxDistance = 40f;
            if (source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = AudioGroups.Ambience;
            nextAt = Time.time + Random.Range(4f, interval.y);
        }

        void Update()
        {
            if (Time.time < nextAt) return;
            nextAt = Time.time + Random.Range(interval.x, interval.y);
            PlayOne();
        }

        /// <summary>Plays one random sound at a random far point. Returns false when nothing could play.</summary>
        public bool PlayOne()
        {
            if (clips == null || clips.Length == 0 || points == null || points.Length == 0) return false;
            if (source == null) source = GetComponent<AudioSource>();
            if (source == null) return false;
            if (listener == null)
            {
                var l = FindAnyObjectByType<AudioListener>();
                if (l != null) listener = l.transform;
            }
            Transform at = null;
            for (int tries = 0; tries < 8 && at == null; tries++)
            {
                var p = points[Random.Range(0, points.Length)];
                if (p == null) continue;
                if (listener == null || (p.position - listener.position).sqrMagnitude >= minDistanceFromPlayer * minDistanceFromPlayer) at = p;
            }
            if (at == null) return false;
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == lastClip) i = (i + 1) % clips.Length; // never the same sound twice in a row
            lastClip = i;
            if (clips[i] == null) return false;
            transform.position = at.position;
            source.pitch = Random.Range(0.85f, 1.12f);
            source.PlayOneShot(clips[i], volume * Random.Range(0.6f, 1f));
            Played++;
            return true;
        }
    }
}

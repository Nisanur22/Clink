// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (look).
// A failing lamp: steady most of the time, then a short burst of flicker. Pure mood: it does not affect the robots.
using UnityEngine;

namespace Clink.Sound
{
    public class LightFlicker : MonoBehaviour
    {
        public Light target;
        [Tooltip("Steady time between two flicker bursts (seconds).")]
        public Vector2 calmSeconds = new Vector2(2.5f, 8f);
        [Tooltip("Length of one burst (seconds).")]
        public Vector2 burstSeconds = new Vector2(0.25f, 0.9f);
        [Tooltip("Optional quiet electric buzz played at each burst.")]
        public AudioSource buzz;

        public int Bursts { get; private set; }
        float baseIntensity;
        float burstEnd, nextBurst, nextChange;
        float level = 1f;

        void Awake()
        {
            if (target == null) target = GetComponent<Light>();
            if (target != null) baseIntensity = target.intensity;
            nextBurst = Time.time + Random.Range(calmSeconds.x, calmSeconds.y);
        }

        void Update()
        {
            if (target == null) return;
            float now = Time.time;
            if (now >= nextBurst)
            {
                Bursts++;
                burstEnd = now + Random.Range(burstSeconds.x, burstSeconds.y);
                nextBurst = burstEnd + Random.Range(calmSeconds.x, calmSeconds.y);
                if (buzz != null && buzz.clip != null) buzz.Play();
            }
            if (now < burstEnd)
            {
                // hold each on/off state for a few hundredths of a second so it reads as a bad contact, not noise
                if (now >= nextChange)
                {
                    level = Random.value < 0.5f ? Random.Range(0.02f, 0.2f) : Random.Range(0.75f, 1.1f);
                    nextChange = now + Random.Range(0.03f, 0.11f);
                }
            }
            else level = 0.96f + 0.04f * Mathf.PerlinNoise(now * 2.3f, 0.7f);
            target.intensity = baseIntensity * level;
        }
    }
}

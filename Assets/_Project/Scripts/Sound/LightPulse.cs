// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (look).
// Slow "breathing" glow for the Room 5 reactor core light. Mood only.
using UnityEngine;

namespace Clink.Sound
{
    public class LightPulse : MonoBehaviour
    {
        public Light target;
        [Tooltip("Breaths per second (the reactor hum swells at 0.5 Hz too).")]
        public float speed = 0.5f;
        [Range(0f, 1f)] public float depth = 0.35f;
        float baseIntensity;

        void Awake()
        {
            if (target == null) target = GetComponent<Light>();
            if (target != null) baseIntensity = target.intensity;
        }

        void Update()
        {
            if (target == null) return;
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
            target.intensity = baseIntensity * (1f - depth + depth * s);
        }
    }
}

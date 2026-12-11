// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Should-have: an expanding ring on the floor where a scrap lands, sized to the sound radius.
using UnityEngine;

namespace Clink.Sound
{
    public class SoundRingFx : MonoBehaviour
    {
        public float duration = 1f;
        public Color color = new Color(1f, 0.75f, 0.25f, 0.8f);
        Material mat;

        void OnEnable() { SoundEventBus.OnSound += OnSound; }
        void OnDisable() { SoundEventBus.OnSound -= OnSound; }

        void OnSound(SoundEvent e)
        {
            if (e.type != SoundType.ScrapImpact && e.type != SoundType.PlateClick) return;
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                mat.color = color;
            }
            var go = new GameObject("SoundRing");
            go.transform.position = e.position + Vector3.up * 0.05f;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 48;
            lr.widthMultiplier = 0.06f;
            lr.material = mat;
            lr.startColor = lr.endColor = color;
            var ring = go.AddComponent<Ring>();
            ring.Init(lr, e.radius, duration, color);
        }

        class Ring : MonoBehaviour
        {
            LineRenderer lr; float radius, duration, t; Color c;
            public void Init(LineRenderer l, float r, float d, Color col) { lr = l; radius = r; duration = d; c = col; Draw(0.05f); }
            void Update()
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                Draw(Mathf.Lerp(0.2f, radius, k));
                var col = new Color(c.r, c.g, c.b, c.a * (1f - k));
                lr.startColor = lr.endColor = col;
                if (k >= 1f) Destroy(gameObject);
            }
            void Draw(float r)
            {
                for (int i = 0; i < lr.positionCount; i++)
                {
                    float a = i * Mathf.PI * 2f / lr.positionCount;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
            }
        }
    }
}

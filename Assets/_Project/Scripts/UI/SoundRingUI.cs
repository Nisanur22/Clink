// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// A cyan ring that expands and fades, like the robot "hearing" circles in the game.
// The menu fires one from the title when a row is selected, and one every few seconds while idle.
using UnityEngine;
using UnityEngine.UI;

namespace Clink.UI
{
    public class SoundRingUI : MonoBehaviour
    {
        public float duration = 1.6f;
        public float maxSize = 640f;
        public float idleInterval = 6f;

        const int Pool = 4;
        RawImage[] rings;
        float[] started;
        float nextIdle;
        static Texture2D ringTex;

        void Awake()
        {
            if (ringTex == null) ringTex = MakeRing(256, 0.035f);
            rings = new RawImage[Pool];
            started = new float[Pool];
            for (int i = 0; i < Pool; i++)
            {
                var go = new GameObject("Ring" + i, typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(transform, false);
                var ri = go.GetComponent<RawImage>();
                ri.texture = ringTex;
                ri.raycastTarget = false;
                ri.color = Color.clear;
                rings[i] = ri;
                started[i] = -999f;
            }
            nextIdle = Time.unscaledTime + 1.2f;
        }

        public void Pulse(float strength = 1f)
        {
            int best = 0;
            for (int i = 1; i < Pool; i++) if (started[i] < started[best]) best = i;
            started[best] = Time.unscaledTime;
            rings[best].transform.localScale = Vector3.one * Mathf.Clamp(strength, 0.3f, 1.5f);
        }

        void Update()
        {
            if (idleInterval > 0f && Time.unscaledTime >= nextIdle) { Pulse(0.7f); nextIdle = Time.unscaledTime + idleInterval; }
            for (int i = 0; i < Pool; i++)
            {
                float t = (Time.unscaledTime - started[i]) / duration;
                if (t < 0f || t > 1f) { rings[i].color = Color.clear; continue; }
                float ease = 1f - (1f - t) * (1f - t);
                rings[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40f, maxSize, ease);
                rings[i].color = Palette.Listener.A(0.4f * (1f - t));
            }
        }

        static Texture2D MakeRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = 0.5f - thickness, half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2((x + 0.5f - half) / size, (y + 0.5f - half) / size).magnitude;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - r) / thickness);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            return tex;
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (audio), Bünyamin (controls).
// Player options, saved in PlayerPrefs: volumes (applied to MainMixer's exposed parameters) and mouse look.
// Exposed mixer parameters: MasterVolume, MusicVolume, SfxVolume, AmbienceVolume, UiVolume (dB).
using System;
using Clink.Sound;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Clink.Core
{
    public static class GameSettings
    {
        const string Prefix = "clink.settings.";

        public static float Master { get => Get("master", 1f); set => Set("master", value); }
        public static float Music { get => Get("music", 0.8f); set => Set("music", value); }
        /// <summary>Sound effects and UI sounds.</summary>
        public static float Effects { get => Get("effects", 1f); set => Set("effects", value); }
        public static float Ambience { get => Get("ambience", 1f); set => Set("ambience", value); }
        /// <summary>Multiplier on GameTuning.mouseSensitivity (0.25 - 2.5).</summary>
        public static float MouseSensitivity { get => Get("mouse", 1f); set => Set("mouse", Mathf.Clamp(value, 0.25f, 2.5f)); }
        public static bool InvertY { get => Get("invertY", 0f) > 0.5f; set => Set("invertY", value ? 1f : 0f); }

        public static event Action Changed;

        static readonly System.Collections.Generic.Dictionary<string, float> cache = new System.Collections.Generic.Dictionary<string, float>();

        static float Get(string key, float fallback)
        {
            if (!cache.TryGetValue(key, out float v)) { v = PlayerPrefs.GetFloat(Prefix + key, fallback); cache[key] = v; }
            return v;
        }

        static void Set(string key, float value)
        {
            cache[key] = value;
            PlayerPrefs.SetFloat(Prefix + key, value);
            ApplyAudio();
            Changed?.Invoke();
        }

        public static void Save() { PlayerPrefs.Save(); }

        /// <summary>Linear 0-1 slider value to mixer decibels (0 -> -80 dB, 1 -> 0 dB).</summary>
        public static float ToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(Mathf.Clamp01(linear)) * 20f;
        }

        public static void ApplyAudio()
        {
            var groups = AudioGroups.Get();
            if (groups == null || groups.mixer == null) return;
            groups.mixer.SetFloat("MasterVolume", ToDecibels(Master));
            groups.mixer.SetFloat("MusicVolume", ToDecibels(Music));
            groups.mixer.SetFloat("SfxVolume", ToDecibels(Effects));
            groups.mixer.SetFloat("UiVolume", ToDecibels(Effects));
            groups.mixer.SetFloat("AmbienceVolume", ToDecibels(Ambience));
        }

        // The mixer ignores SetFloat before the first frame, so the saved volumes are applied after every scene load.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            cache.Clear();
            var go = new GameObject("[GameSettings]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<SettingsApplier>();
        }
    }

    /// <summary>Applies the saved volumes once the mixer is ready and after each scene change.</summary>
    public class SettingsApplier : MonoBehaviour
    {
        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }
        void Start() { GameSettings.ApplyAudio(); }
        void OnLoaded(Scene s, LoadSceneMode m) { GameSettings.ApplyAudio(); }
    }
}

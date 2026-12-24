// AI-assisted: Claude (Anthropic), 2026-12-17. Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-25 (settings slider sound). Reviewed by: Özge Ceren.
// Holds the Audio Mixer groups (Music, SFX, Ambience, UI) so code can route sounds it creates at runtime.
// The asset lives at Resources/SO_AudioGroups and is filled by the menu Clink > Audio > Route All Sounds To Mixer.
using UnityEngine;
using UnityEngine.Audio;

namespace Clink.Sound
{
    [CreateAssetMenu(fileName = "SO_AudioGroups", menuName = "Clink/Audio Groups")]
    public class AudioGroups : ScriptableObject
    {
        public AudioMixer mixer;
        public AudioMixerGroup music;
        public AudioMixerGroup sfx;
        public AudioMixerGroup ambience;
        public AudioMixerGroup ui;
        [Tooltip("Own recording: played while a slider on the Settings page is dragged.")]
        public AudioClip sliderClip;
        [Range(0f, 1f)] public float sliderVolume = 0.6f;

        static AudioGroups cached;
        static bool loaded;

        /// <summary>The project's group asset (Resources/SO_AudioGroups), or null if it has not been made yet.</summary>
        public static AudioGroups Get()
        {
            if (!loaded)
            {
                cached = Resources.Load<AudioGroups>("SO_AudioGroups");
                loaded = true;
            }
            return cached;
        }

        public static AudioMixerGroup Music => Get() != null ? Get().music : null;
        public static AudioMixerGroup Sfx => Get() != null ? Get().sfx : null;
        public static AudioMixerGroup Ambience => Get() != null ? Get().ambience : null;
        public static AudioMixerGroup Ui => Get() != null ? Get().ui : null;
    }
}

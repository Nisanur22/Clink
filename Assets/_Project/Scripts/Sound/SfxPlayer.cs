// AI-assisted: Claude (Anthropic), 2026-12-17. Reviewed by: Özge Ceren.
// Plays a one-shot 3D sound in the world, routed to the SFX mixer group.
// Replaces AudioSource.PlayClipAtPoint, which cannot be routed to a mixer group.
// A small random pitch change keeps repeated sounds (impacts, pickups) from sounding identical.
using UnityEngine;

namespace Clink.Sound
{
    public static class SfxPlayer
    {
        public static AudioSource PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitchJitter = 0.06f, float delay = 0f)
        {
            if (clip == null || !Application.isPlaying) return null;

            var go = new GameObject("OneShot_" + clip.name);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.outputAudioMixerGroup = AudioGroups.Sfx;
            src.spatialBlend = 1f;              // world sound: 3D
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1f;
            src.maxDistance = 30f;
            src.volume = volume;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            if (delay > 0f) src.PlayDelayed(delay); else src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, src.pitch) + delay + 0.1f);
            return src;
        }
    }
}

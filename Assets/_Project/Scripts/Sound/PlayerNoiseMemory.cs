// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Remembers the last few noises the PLAYER made (steps, grates, cell pickups, the lever).
// The robot "hunch" model reads them: they are the only clues a blind robot has about where the player went.
using System.Collections.Generic;
using UnityEngine;

namespace Clink.Sound
{
    public struct PlayerNoise
    {
        public Vector3 position;
        public float time;
        public PlayerNoise(Vector3 position, float time) { this.position = position; this.time = time; }
    }

    public static class PlayerNoiseMemory
    {
        public const int Capacity = 8;
        static readonly List<PlayerNoise> recent = new List<PlayerNoise>(Capacity);

        /// <summary>Newest first.</summary>
        public static IReadOnlyList<PlayerNoise> Recent => recent;

        /// <summary>True for the sound types only the player makes.</summary>
        public static bool IsPlayerSound(SoundType t) =>
            t == SoundType.Footstep || t == SoundType.GrateStep || t == SoundType.CellPickup || t == SoundType.Lever;

        /// <summary>Called by SoundEventBus for every sound that is emitted.</summary>
        public static void Record(SoundEvent e)
        {
            if (!IsPlayerSound(e.type)) return;
            // footsteps come several times a second: keep one entry per ~0.6 s so the memory covers a few seconds
            if (recent.Count > 0 && e.time - recent[0].time < 0.6f && e.type == SoundType.Footstep)
            {
                recent[0] = new PlayerNoise(e.position, e.time);
                return;
            }
            recent.Insert(0, new PlayerNoise(e.position, e.time));
            if (recent.Count > Capacity) recent.RemoveAt(recent.Count - 1);
        }

        public static void Clear() { recent.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { recent.Clear(); }
    }
}

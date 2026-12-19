// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
// AI-assisted: Claude (Anthropic), 2026-12-19 (player noises go to PlayerNoiseMemory for the robot hunch). Reviewed by: Bünyamin.
using System;
using UnityEngine;

namespace Clink.Sound
{
    // Grate and Lever added 19 Dec 2026 (Room 4 metal grates, Room 5 vault lever). New values go at the end.
    public enum SoundType { Footstep, ScrapImpact, CellPickup, PlateClick, GrateStep, Lever }

    public struct SoundEvent
    {
        public Vector3 position;
        public float radius;
        public SoundType type;
        public float time;

        public SoundEvent(Vector3 position, float radius, SoundType type, float time)
        {
            this.position = position;
            this.radius = radius;
            this.type = type;
            this.time = time;
        }
    }

    /// <summary>The single sound-event channel (Technical Plan, Figure 1). Everything that makes noise goes through here.</summary>
    public static class SoundEventBus
    {
        public static event Action<SoundEvent> OnSound;

        public static void Emit(Vector3 position, float radius, SoundType type)
        {
            if (radius <= 0f) return; // sneaking is silent
            var e = new SoundEvent(position, radius, type, Time.time);
            PlayerNoiseMemory.Record(e);
            OnSound?.Invoke(e);
        }

        public static void Emit(SoundEvent e)
        {
            if (e.radius <= 0f) return;
            PlayerNoiseMemory.Record(e);
            OnSound?.Invoke(e);
        }

        /// <summary>Removes all listeners (used by tests and scene reloads).</summary>
        public static void ClearListeners() { OnSound = null; }
    }

    public static class SoundMath
    {
        /// <summary>Straight-line hearing: walls do not block sound.</summary>
        public static bool CanHear(Vector3 listener, SoundEvent e)
        {
            if (e.radius <= 0f) return false;
            return (listener - e.position).sqrMagnitude <= e.radius * e.radius;
        }

        /// <summary>True if a should replace b: louder wins, ties go to the more recent one.</summary>
        public static bool IsBetter(SoundEvent a, SoundEvent b)
        {
            if (a.radius > b.radius + 0.0001f) return true;
            if (Mathf.Abs(a.radius - b.radius) <= 0.0001f && a.time >= b.time) return true;
            return false;
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren (level), Berk (sound).
// Metal grating (Room 4, Server Hall). Every step on it rattles: walking is heard further than on the
// normal floor, and even sneaking is heard. The player controller asks NoisyFloor.At(feet) for each step.
using System.Collections.Generic;
using Clink.Core;
using UnityEngine;

namespace Clink.Sound
{
    public class NoisyFloor : AreaVolume
    {
        public static readonly List<NoisyFloor> All = new List<NoisyFloor>();

        [Tooltip("Hearing radius of a walking step on the grate (the normal floor is 3 m).")]
        public float walkRadius = 7f;
        [Tooltip("Hearing radius of a sneaking step on the grate (the normal floor is silent).")]
        public float sneakRadius = 4.5f;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>The grate under these feet, or null on a normal floor.</summary>
        public static NoisyFloor At(Vector3 feet)
        {
            Vector3 p = feet + Vector3.up * 0.3f;
            for (int i = 0; i < All.Count; i++)
                if (All[i] != null && All[i].Contains(p)) return All[i];
            return null;
        }

        public float RadiusFor(bool sneaking) => sneaking ? sneakRadius : walkRadius;

        protected override Color GizmoColor => new Color(1f, 0.35f, 0.1f, 0.25f);
    }
}

// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// The robot "hunch": plain C# rules around the neural network (no Unity components, so all of it is unit-tested).
//  - Build():    turns what a blind robot knows into the 12 numbers the model reads.
//  - Decode():   turns the model's 2 numbers back into a point in the level.
//  - Check():    the code decides: a model answer that is not a finite, nearby point is refused.
//  - Fallback(): what the robot uses when there is no model or the answer was refused.
// The same Build() is used to record training data (Tools/hunch/), so training and the game always agree.
using System.Collections.Generic;
using Clink.Sound;
using UnityEngine;

namespace Clink.Robot
{
    public enum HunchSource { None, Model, Fallback }

    public static class HunchFeatures
    {
        public const int InputSize = 12;
        public const int OutputSize = 2;
        /// <summary>Metres per model unit (inputs and outputs are divided by this).</summary>
        public const float Scale = 10f;
        /// <summary>Player noises older than this are treated as "not heard".</summary>
        public const float MaxAge = 15f;
        /// <summary>A hunch further than this from the noise the robot checked is refused.</summary>
        public const float MaxDistance = 12f;
        /// <summary>A hunch closer than this to the noise is not worth walking to.</summary>
        public const float MinDistance = 1.5f;

        /// <summary>
        /// 12 inputs, all relative to the noise the robot just checked (so the model works in every room):
        ///  0-8   the player's last 3 noises: dx/10, dz/10, age/15 (a missing noise is 0, 0, 1)
        ///  9     1 if the robot came for a noise the player made, 0 if it was a lure (scrap, plate)
        ///  10-11 the direction the robot came from (unit vector x, z)
        /// </summary>
        public static void Build(Vector3 noisePoint, Vector3 robotCameFrom, bool lureWasPlayer,
                                 IReadOnlyList<PlayerNoise> recent, float now, float[] dst)
        {
            int k = 0;
            for (int i = 0; i < recent.Count && k < 3; i++)
            {
                var n = recent[i];
                float age = now - n.time;
                if (age < 0f || age > MaxAge) continue;
                Vector3 d = n.position - noisePoint;
                if (d.x * d.x + d.z * d.z > 20f * 20f) continue; // another room: no clue for this robot
                dst[k * 3] = d.x / Scale;
                dst[k * 3 + 1] = d.z / Scale;
                dst[k * 3 + 2] = age / MaxAge;
                k++;
            }
            for (; k < 3; k++) { dst[k * 3] = 0f; dst[k * 3 + 1] = 0f; dst[k * 3 + 2] = 1f; }
            dst[9] = lureWasPlayer ? 1f : 0f;
            Vector3 from = robotCameFrom - noisePoint; from.y = 0f;
            if (from.sqrMagnitude > 0.01f) from.Normalize(); else from = Vector3.zero;
            dst[10] = from.x;
            dst[11] = from.z;
        }

        public static Vector3 Decode(Vector3 noisePoint, float ox, float oz)
        {
            return noisePoint + new Vector3(ox * Scale, 0f, oz * Scale);
        }

        /// <summary>The code decides: only a finite point between MinDistance and MaxDistance from the noise is used.</summary>
        public static bool Check(Vector3 noisePoint, float ox, float oz, out Vector3 point, out string reason)
        {
            point = noisePoint;
            if (float.IsNaN(ox) || float.IsNaN(oz) || float.IsInfinity(ox) || float.IsInfinity(oz)) { reason = "not a number"; return false; }
            point = Decode(noisePoint, ox, oz);
            float d = new Vector2(point.x - noisePoint.x, point.z - noisePoint.z).magnitude;
            if (d > MaxDistance) { reason = "too far (" + d.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " m)"; return false; }
            if (d < MinDistance) { reason = "too close to the noise"; return false; }
            reason = "";
            return true;
        }

        /// <summary>
        /// Without the model (missing file, error, refused answer): go to the player's newest noise from the last
        /// 6 seconds, if there is one. This is the simple rule the model is measured against.
        /// </summary>
        public static bool Fallback(Vector3 noisePoint, IReadOnlyList<PlayerNoise> recent, float now, out Vector3 point)
        {
            point = noisePoint;
            for (int i = 0; i < recent.Count; i++)
            {
                var n = recent[i];
                float age = now - n.time;
                if (age < 0f || age > 6f) continue;
                Vector3 d = n.position - noisePoint; d.y = 0f;
                float m = d.magnitude;
                if (m < MinDistance || m > MaxDistance) continue;
                point = new Vector3(n.position.x, noisePoint.y, n.position.z);
                return true;
            }
            return false;
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (balance values).
// AI-assisted: Claude (Anthropic), 2026-12-19 (warning when the tuning asset is missing). Reviewed by: Özge.
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch values). Reviewed by: Bünyamin.
// Every tunable number from the GDD (section 4). Edit the SO_GameTuning asset, not this file.
using UnityEngine;

namespace Clink.Core
{
    [CreateAssetMenu(fileName = "SO_GameTuning", menuName = "Clink/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        [Header("Player")]
        public float walkSpeed = 3.5f;
        public float sneakSpeed = 1.5f;
        public float mouseSensitivity = 0.12f;
        public float interactDistance = 2.5f;
        public float footstepInterval = 0.5f;

        [Header("Scrap")]
        public int maxScrapsCarried = 3;
        public float throwMaxRange = 12f;
        public float throwCooldown = 0.5f;

        [Header("Sound radius (m)")]
        public float walkingRadius = 3f;
        public float sneakingRadius = 0f;
        public float scrapImpactRadius = 10f;
        public float cellPickupRadius = 4f;
        public float plateClickRadius = 6f;

        [Header("Robot")]
        public float patrolSpeed = 1.5f;
        public float investigateSpeed = 3.0f;
        public float reactionDelay = 0.5f;
        public float searchWait = 3.5f;
        public float stuckTimeout = 3f;
        public float captureRadius = 0.9f;

        [Header("Robot hunch (AI model, added 19 Dec 2026)")]
        [Tooltip("After an empty search the robot walks to the spot the hunch model suggests and looks around this long.")]
        public float hunchWait = 2f;
        [Tooltip("Off: robots never use hunches (the game as it was before the AI feature).")]
        public bool useHunches = true;

        [Header("Pressure plate and doors")]
        public float plateTriggerDelay = 0.2f;
        public float doorStaysOpen = 8f;
        public float doorOpenTime = 1f;

        static GameTuning cached;
        /// <summary>For tests only: load another resource name.</summary>
        public static string ResourceNameForTests;

        /// <summary>The project's tuning asset (Resources/SO_GameTuning), or defaults if it is missing.</summary>
        public static GameTuning Get()
        {
            if (cached != null) return cached;
            string name = ResourceNameForTests ?? "SO_GameTuning";
            cached = Resources.Load<GameTuning>(name);
            if (cached == null)
            {
                // 19 Dec: say so instead of silently playing with default numbers (run Clink > Setup Project)
                Debug.LogWarning("[GameTuning] Resources/" + name + " is missing, using default values. Run Clink > Setup Project.");
                cached = CreateInstance<GameTuning>();
            }
            return cached;
        }

        /// <summary>For tests only.</summary>
        public static void ResetCacheForTests() { cached = null; }

        /// <summary>For tests: use a specific tuning object.</summary>
        public static void Override(GameTuning t) { cached = t; }
    }
}

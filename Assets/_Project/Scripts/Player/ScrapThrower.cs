// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// AI-assisted: Claude (Anthropic), 2026-12-17 (throw sound). Reviewed by: Özge Ceren.
// Left click throws a carried scrap where the camera aims; it lands in an arc and makes noise.
using Clink.Core;
using Clink.Puzzle;
using Clink.Sound;
using UnityEngine;

namespace Clink.Player
{
    public static class ThrowMath
    {
        /// <summary>Launch speed so a 45° throw lands at 'range' on flat ground: v = sqrt(R*g).</summary>
        public static float SpeedForRange(float range, float gravity)
        {
            return Mathf.Sqrt(Mathf.Max(0f, range) * Mathf.Abs(gravity));
        }

        /// <summary>Flat-ground distance for a launch speed and elevation angle (degrees).</summary>
        public static float RangeFor(float speed, float angleDeg, float gravity)
        {
            return speed * speed * Mathf.Sin(2f * angleDeg * Mathf.Deg2Rad) / Mathf.Abs(gravity);
        }
    }

    [RequireComponent(typeof(PlayerController), typeof(PlayerInventory))]
    public class ScrapThrower : MonoBehaviour
    {
        public MetalPiece scrapPrefab;
        public float spawnForward = 0.6f;
        [Tooltip("Played when the player throws (left click).")]
        public AudioClip throwClip;
        [Range(0f, 1f)] public float throwVolume = 1f;
        public int ThrowsDone { get; private set; }

        PlayerController controller;
        PlayerInventory inventory;
        GameTuning tuning;
        float nextThrow;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            inventory = GetComponent<PlayerInventory>();
            tuning = GameTuning.Get();
        }

        void Update()
        {
            if (!controller.controlsEnabled || Time.timeScale <= 0f) return;
            if (controller.Input.Throw.WasPressedThisFrame()) TryThrow();
        }

        public bool TryThrow()
        {
            if (Time.time < nextThrow || scrapPrefab == null) return false;
            if (!inventory.TryUseScrap()) return false;
            nextThrow = Time.time + tuning.throwCooldown;

            Transform cam = controller.cameraPivot != null ? controller.cameraPivot : transform;
            Vector3 pos = cam.position + cam.forward * spawnForward;
            var piece = Instantiate(scrapPrefab, pos, Random.rotation);
            float speed = ThrowMath.SpeedForRange(tuning.throwMaxRange, Physics.gravity.y);
            piece.Launch(cam.forward * speed, GetComponent<CharacterController>());
            SfxPlayer.PlayAt(throwClip, pos, throwVolume);
            ThrowsDone++;
            return true;
        }
    }
}

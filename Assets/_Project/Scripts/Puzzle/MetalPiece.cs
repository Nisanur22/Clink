// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// AI-assisted: Claude (Anthropic), 2026-12-17 (pickup sound, volumes). Reviewed by: Özge Ceren.
// Metal scrap: pick up with E, throw with left click; the first landing makes a loud sound event.
using Clink.Core;
using Clink.Player;
using Clink.Sound;
using UnityEngine;

namespace Clink.Puzzle
{
    [RequireComponent(typeof(Rigidbody))]
    public class MetalPiece : MonoBehaviour, IInteractable
    {
        public AudioClip impactClip;
        [Range(0f, 1f)] public float impactVolume = 1f;
        [Tooltip("Played when the player picks the scrap up (E).")]
        public AudioClip pickupClip;
        [Range(0f, 1f)] public float pickupVolume = 1f;
        public bool InFlight { get; private set; }
        public int ImpactsEmitted { get; private set; }

        Rigidbody rb;
        Collider[] ownColliders;
        Collider ignoredThrower;

        public string Prompt => InFlight ? "" : "E – Pick up scrap";

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            ownColliders = GetComponentsInChildren<Collider>();
        }

        public void Launch(Vector3 velocity, Collider thrower)
        {
            if (rb == null) Awake();
            InFlight = true;
            ignoredThrower = thrower;
            if (thrower != null) foreach (var c in ownColliders) Physics.IgnoreCollision(c, thrower, true);
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!InFlight) return;
            InFlight = false;
            Vector3 p = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            ImpactsEmitted++;
            SoundEventBus.Emit(p, GameTuning.Get().scrapImpactRadius, SoundType.ScrapImpact);
            SfxPlayer.PlayAt(impactClip, p, impactVolume);
            if (ignoredThrower != null) foreach (var c in ownColliders) Physics.IgnoreCollision(c, ignoredThrower, false);
            ignoredThrower = null;
        }

        public void Interact(PlayerInventory inventory)
        {
            if (InFlight) return;
            if (!inventory.TryAddScrap()) return;
            SfxPlayer.PlayAt(pickupClip, transform.position, pickupVolume);
            Destroy(gameObject);
        }
    }
}

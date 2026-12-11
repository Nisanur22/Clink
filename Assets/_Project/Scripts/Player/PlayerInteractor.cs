// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// E to pick up / use what the camera is pointing at.
using Clink.Core;
using UnityEngine;

namespace Clink.Player
{
    [RequireComponent(typeof(PlayerController), typeof(PlayerInventory))]
    public class PlayerInteractor : MonoBehaviour
    {
        public LayerMask mask = ~0;
        public string CurrentPrompt { get; private set; } = "";
        public IInteractable Current { get; private set; }

        PlayerController controller;
        PlayerInventory inventory;
        GameTuning tuning;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            inventory = GetComponent<PlayerInventory>();
            tuning = GameTuning.Get();
        }

        void Update()
        {
            Current = FindTarget();
            CurrentPrompt = Current != null ? Current.Prompt : "";
            if (Current != null && controller.controlsEnabled && Time.timeScale > 0f && controller.Input.Interact.WasPressedThisFrame())
                Current.Interact(inventory);
        }

        IInteractable FindTarget()
        {
            Transform cam = controller.cameraPivot != null ? controller.cameraPivot : transform;
            var hits = Physics.RaycastAll(cam.position, cam.forward, tuning.interactDistance, mask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                var it = h.collider.GetComponentInParent<IInteractable>();
                if (it != null && !string.IsNullOrEmpty(it.Prompt)) return it;
                if (!h.collider.isTrigger) return null; // a wall is in the way
            }
            return null;
        }

        /// <summary>For tests: use whatever is in front right now.</summary>
        public bool InteractNow()
        {
            Current = FindTarget();
            if (Current == null) return false;
            Current.Interact(inventory);
            return true;
        }
    }
}

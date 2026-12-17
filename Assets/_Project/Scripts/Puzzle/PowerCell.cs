// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// AI-assisted: Claude (Anthropic), 2026-12-17 (volume). Reviewed by: Özge Ceren.
// One per room. Picking it up makes a small noise (radius 4 m).
using Clink.Core;
using Clink.Player;
using Clink.Sound;
using UnityEngine;

namespace Clink.Puzzle
{
    public class PowerCell : MonoBehaviour, IInteractable
    {
        public AudioClip pickupClip;
        [Range(0f, 1f)] public float pickupVolume = 1f;
        public string Prompt => "E – Take power cell";

        public void Interact(PlayerInventory inventory)
        {
            inventory.AddCell();
            SoundEventBus.Emit(transform.position, GameTuning.Get().cellPickupRadius, SoundType.CellPickup);
            SfxPlayer.PlayAt(pickupClip, transform.position, pickupVolume);
            CheckpointManager.Instance?.NotifyCellTaken(this);
            gameObject.SetActive(false);
        }

        /// <summary>Puts the cell back (the player was caught before leaving the room).</summary>
        public void Restore() { gameObject.SetActive(true); }

        void Update()
        {
            transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Insert the power cells here; when GameManager.CellsNeeded are in (5 in the full lab) the exit door opens.
// AI-assisted: Claude (Anthropic), 2026-12-19 (insert / unlock sounds, README sound #11).
using Clink.Core;
using Clink.Player;
using Clink.Sound;
using UnityEngine;

namespace Clink.Puzzle
{
    public class ExitPanel : MonoBehaviour, IInteractable
    {
        public Door exitDoor;
        public Renderer[] cellSlots;
        [Tooltip("Played for each insert that does not yet open the exit.")]
        public AudioClip insertClip;
        [Range(0f, 1f)] public float insertVolume = 0.7f;
        [Tooltip("Played once when the third cell goes in and the exit unlocks.")]
        public AudioClip unlockClip;
        [Range(0f, 1f)] public float unlockVolume = 0.8f;

        PlayerInventory inv;

        public string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm != null && gm.CellsInserted >= GameManager.CellsNeeded) return "";
                // cached: Prompt is read every frame while the player looks at the panel
                if (inv == null) inv = FindAnyObjectByType<PlayerInventory>();
                if (inv != null && inv.Cells > 0) return "E – Insert power cell";
                return "Exit panel: " + (gm != null ? gm.CellsInserted : 0) + "/" + GameManager.CellsNeeded + " cells";
            }
        }

        public void Interact(PlayerInventory inventory)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.CellsInserted >= GameManager.CellsNeeded) return;
            int n = inventory.TakeAllCells();
            if (n <= 0) return;
            gm.InsertCells(n);
            UpdateSlots();
            bool unlocked = gm.CellsInserted >= GameManager.CellsNeeded;
            SfxPlayer.PlayAt(unlocked ? unlockClip : insertClip, transform.position + Vector3.up, unlocked ? unlockVolume : insertVolume, 0f);
            if (unlocked && exitDoor != null) exitDoor.SetOpen(true);
        }

        void UpdateSlots()
        {
            if (cellSlots == null || GameManager.Instance == null) return;
            for (int i = 0; i < cellSlots.Length; i++)
                if (cellSlots[i] != null) cellSlots[i].gameObject.SetActive(i < GameManager.Instance.CellsInserted);
        }

        void Start() { UpdateSlots(); }
    }
}

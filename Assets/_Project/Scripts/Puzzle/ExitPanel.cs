// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Insert the power cells here; with 3 inserted the exit door opens.
using Clink.Core;
using Clink.Player;
using UnityEngine;

namespace Clink.Puzzle
{
    public class ExitPanel : MonoBehaviour, IInteractable
    {
        public Door exitDoor;
        public Renderer[] cellSlots;

        public string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm != null && gm.CellsInserted >= GameManager.CellsNeeded) return "";
                var inv = FindAnyObjectByType<PlayerInventory>();
                if (inv != null && inv.Cells > 0) return "E – Insert power cell";
                return "Exit panel: " + (gm != null ? gm.CellsInserted : 0) + "/" + GameManager.CellsNeeded + " cells";
            }
        }

        public void Interact(PlayerInventory inventory)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            int n = inventory.TakeAllCells();
            gm.InsertCells(n);
            UpdateSlots();
            if (gm.CellsInserted >= GameManager.CellsNeeded && exitDoor != null) exitDoor.SetOpen(true);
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

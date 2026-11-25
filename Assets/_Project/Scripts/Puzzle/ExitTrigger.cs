// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Walking through the open exit door wins the game.
using Clink.Core;
using Clink.Player;
using UnityEngine;

namespace Clink.Puzzle
{
    public class ExitTrigger : AreaVolume
    {
        public Door exitDoor;
        Transform player;

        void Start()
        {
            var p = FindAnyObjectByType<PlayerController>();
            if (p != null) player = p.transform;
        }

        void Update()
        {
            if (player == null || GameManager.Instance == null || GameManager.Instance.HasWon) return;
            if (exitDoor != null && !exitDoor.IsOpen) return;
            if (Contains(player.position)) GameManager.Instance.Win();
        }

        protected override Color GizmoColor => new Color(0.3f, 0.6f, 1f, 0.25f);
    }
}

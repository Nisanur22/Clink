// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge.
// Room-entrance checkpoint. The player respawns at spawnPoint after a capture or R.
using UnityEngine;

namespace Clink.Core
{
    public class Checkpoint : AreaVolume
    {
        [Tooltip("1 = Room 1 (start), 2, 3, 4, 5")]
        public int roomIndex = 1;
        public Transform spawnPoint;

        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;
        public Quaternion SpawnRotation => spawnPoint != null ? spawnPoint.rotation : transform.rotation;
        protected override Color GizmoColor => new Color(1f, 0.6f, 0.1f, 0.2f);
    }
}

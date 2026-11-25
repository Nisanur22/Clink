// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// A box area checked by position each frame (no physics trigger needed).
using UnityEngine;

namespace Clink.Core
{
    public class AreaVolume : MonoBehaviour
    {
        public Vector3 size = new Vector3(4f, 3f, 4f);

        public bool Contains(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 h = size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        protected virtual Color GizmoColor => new Color(0.2f, 1f, 0.4f, 0.25f);

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = GizmoColor;
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = new Color(GizmoColor.r, GizmoColor.g, GizmoColor.b, 1f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}

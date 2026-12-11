// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge.
// Waypoints are the child transforms of this object, in order.
using UnityEngine;

namespace Clink.Robot
{
    public class PatrolRoute : MonoBehaviour
    {
        public int Count => transform.childCount;
        public Vector3 Get(int i) => transform.GetChild(Mathf.Clamp(i, 0, transform.childCount - 1)).position;

        public int NearestIndex(Vector3 from)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < transform.childCount; i++)
            {
                float d = (transform.GetChild(i).position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f);
            for (int i = 0; i < transform.childCount; i++)
            {
                var a = transform.GetChild(i).position;
                var b = transform.GetChild((i + 1) % transform.childCount).position;
                Gizmos.DrawSphere(a, 0.15f);
                Gizmos.DrawLine(a, b);
            }
        }
    }
}

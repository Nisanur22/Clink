// AI-assisted: Claude (Anthropic), 2026-12-19. Editor helper: prints the size of Laboratory_Pack props so the level layout numbers fit.
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class PropProbe
    {
        public static string Sizes()
        {
            var sb = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Laboratory_Pack/!Prefabs_Props" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(go);
                inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
                var rs = inst.GetComponentsInChildren<Renderer>();
                Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool any = false;
                foreach (var r in rs) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                int cols = inst.GetComponentsInChildren<Collider>().Length;
                sb.Append(path.Replace("Assets/Laboratory_Pack/!Prefabs_Props/", "")).Append(" c=").Append(b.center.ToString("F2")).Append(" s=").Append(b.size.ToString("F2")).Append(" col=").Append(cols).AppendLine();
                Object.DestroyImmediate(inst);
            }
            return sb.ToString();
        }
    }
}

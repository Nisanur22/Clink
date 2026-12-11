// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Menu: Clink > Sharp Game View. The Game view was at Scale 1.3x (and may render at low resolution on
// high-DPI screens), which upscales the picture and makes all text blurry. This sets it back to 1:1.
// Uses Unity's internal GameView API through reflection; if Unity renames it, do it by hand:
// Game view > Scale slider to 1x, and untick "Low Resolution Aspect Ratios" in the aspect dropdown.
using System;
using System.Reflection;
using System.Text;
using UnityEditor;

namespace Clink.EditorTools
{
    public static class GameViewTools
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [MenuItem("Clink/Sharp Game View (scale 1x, full resolution)")]
        public static string MakeSharp()
        {
            var sb = new StringBuilder();
            Type gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gvType == null) return "GameView type not found";
            var views = UnityEngine.Resources.FindObjectsOfTypeAll(gvType);
            if (views.Length == 0) return "no Game view open";
            foreach (var v in views)
            {
                var lowRes = gvType.GetProperty("lowResolutionForAspectRatios", Any);
                if (lowRes != null && lowRes.CanWrite) { lowRes.SetValue(v, false); sb.Append("lowRes=off "); }
                else sb.Append("lowRes prop missing ");

                var snap = gvType.GetMethod("SnapZoom", Any, null, new[] { typeof(float) }, null);
                if (snap != null) { snap.Invoke(v, new object[] { 1f }); sb.Append("zoom=1 "); }
                else sb.Append("SnapZoom missing ");
                ((EditorWindow)v).Repaint();
            }
            return sb.ToString();
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (art).
// Build size helper. The Windows build is ~730 MB and ~570 MB of that is the Laboratory_Pack textures (145 PNGs, 2048²).
// Many of them are imported UNCOMPRESSED (32 bits per pixel). "Report" only reads. "Compress" changes the import
// settings (.meta files) of the third-party pack,
// which CLAUDE.md says not to touch without a team decision, so it asks first and is never run by the builders.
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class TextureBudget
    {
        static readonly string[] Folders = { "Assets/Laboratory_Pack", "Assets/RobotSphere" };

        [MenuItem("Clink/Build/Report texture sizes")]
        static void ReportMenu() { Debug.Log(Report()); }

        /// <summary>Rough size of each texture in a Windows build (compressed format + mips), biggest first.</summary>
        public static string Report()
        {
            var rows = AssetDatabase.FindAssets("t:Texture2D", Folders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(p => (path: p, imp: AssetImporter.GetAtPath(p) as TextureImporter, tex: AssetDatabase.LoadAssetAtPath<Texture2D>(p)))
                .Where(r => r.imp != null && r.tex != null)
                .Select(r =>
                {
                    var s = r.imp.GetPlatformTextureSettings("Standalone");
                    int max = s.overridden ? s.maxTextureSize : r.imp.maxTextureSize;
                    int w = Mathf.Min(r.tex.width, max), h = Mathf.Min(r.tex.height, max);
                    bool alpha = r.imp.DoesSourceTextureHaveAlpha() && r.imp.alphaSource != TextureImporterAlphaSource.None;
                    float bpp = r.imp.textureCompression == TextureImporterCompression.Uncompressed ? 32f : (alpha || r.imp.textureType == TextureImporterType.NormalMap ? 8f : 4f);
                    long bytes = (long)(w * (long)h * bpp / 8f * (r.imp.mipmapEnabled ? 1.333f : 1f));
                    return (r.path, w, h, crunch: r.imp.crunchedCompression, uncompressed: r.imp.textureCompression == TextureImporterCompression.Uncompressed, bytes);
                })
                .OrderByDescending(r => r.bytes).ToList();
            long total = rows.Sum(r => r.bytes);
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} textures, about {1:F0} MB if all were in a build; {2} uncompressed ({3:F0} MB), {4} crunched",
                rows.Count, total / 1e6, rows.Count(r => r.uncompressed), rows.Where(r => r.uncompressed).Sum(r => r.bytes) / 1e6, rows.Count(r => r.crunch)));
            foreach (var r in rows.Take(15))
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,6:F1} MB  {1}x{2}  {3}", r.bytes / 1e6, r.w, r.h, r.path));
            return sb.ToString();
        }

        [MenuItem("Clink/Build/Compress Laboratory_Pack textures (team decision)")]
        static void CompressMenu()
        {
            if (!EditorUtility.DisplayDialog("Compress Laboratory_Pack textures?",
                "This changes the import settings of the third-party textures that are imported uncompressed (their .meta files) " +
                "and reimports them, which takes a few minutes. They use about 4x less space in the build and in video memory; " +
                "resolution stays the same (high-quality block compression). Only do this if the team agreed.", "Compress them", "Cancel")) return;
            Debug.Log(ApplyCompression());
        }

        /// <summary>Switches uncompressed pack textures to high-quality block compression. Resolution is not changed.</summary>
        public static string ApplyCompression()
        {
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in AssetDatabase.FindAssets("t:Texture2D", Folders).Select(AssetDatabase.GUIDToAssetPath))
                {
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) continue;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                    changed++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return "high-quality compression on for " + changed + " textures";
        }
    }
}

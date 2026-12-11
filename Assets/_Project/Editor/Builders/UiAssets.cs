// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Menu: Clink > Setup UI assets. Import settings for the menu background (sharp, uncompressed, no mipmaps)
// and checks that the UI font is in Resources/UI.
using UnityEditor;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class UiAssets
    {
        public const string Dir = ProjectSetup.Root + "/Resources/UI";

        [MenuItem("Clink/Setup UI assets")]
        public static string Setup()
        {
            var sb = new System.Text.StringBuilder();
            string bg = Dir + "/menu_bg.png";
            var imp = AssetImporter.GetAtPath(bg) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 2048;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
                sb.Append("menu_bg ok; ");
            }
            else sb.Append("menu_bg missing; ");
            foreach (var f in new[] { "ChakraPetch-Medium", "ChakraPetch-Bold" })
                sb.Append(AssetDatabase.LoadAssetAtPath<Font>(Dir + "/" + f + ".ttf") != null ? f + " ok; " : f + " MISSING; ");
            return sb.ToString();
        }
    }
}

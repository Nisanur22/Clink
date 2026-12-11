// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// Menu: Clink > Build Windows (development). Output goes to Builds/Windows (git-ignored).
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class BuildTools
    {
        [MenuItem("Clink/Build Windows (development)")]
        public static string BuildWindows()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(dir, "Clink.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string msg = "result=" + s.result + " size=" + (s.totalSize / (1024f * 1024f)).ToString("0.0") + "MB errors=" + s.totalErrors +
                         " warnings=" + s.totalWarnings + " time=" + s.totalTime + " path=" + options.locationPathName +
                         " scenes=" + string.Join(",", options.scenes);
            Debug.Log("[Clink] " + msg);
            return msg;
        }
    }
}

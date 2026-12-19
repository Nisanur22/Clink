// AI-assisted: Claude (Anthropic), 2026-12-19 (security review). Reviewed by: Bünyamin.
// The agent bridge runs editor commands from files dropped into <project>/AgentBridge/cmd/. That is useful while an
// AI agent builds the project, but nobody else should have it running silently: it is OFF unless it was switched on
// for this PC (Clink > Agent Bridge > Enable on this PC). The setting lives in EditorPrefs, so it is per machine and
// is never committed to the repository.
using UnityEditor;
using UnityEngine;

namespace Clink.AgentBridge
{
    public static class BridgeSettings
    {
        const string Key = "Clink.AgentBridge.Enabled";

        public static bool Enabled => EditorPrefs.GetBool(Key, false);

        [MenuItem("Clink/Agent Bridge/Enable on this PC")]
        public static void EnableOnThisPc()
        {
            EditorPrefs.SetBool(Key, true);
            Debug.Log("[AgentBridge] enabled on this PC. It starts after the next script reload.");
            EditorUtility.RequestScriptReload();
        }

        [MenuItem("Clink/Agent Bridge/Disable on this PC")]
        public static void DisableOnThisPc()
        {
            EditorPrefs.SetBool(Key, false);
            Debug.Log("[AgentBridge] disabled on this PC.");
            EditorUtility.RequestScriptReload();
        }

        [MenuItem("Clink/Agent Bridge/Enable on this PC", true)]
        static bool CanEnable() => !Enabled;

        [MenuItem("Clink/Agent Bridge/Disable on this PC", true)]
        static bool CanDisable() => Enabled;
    }
}

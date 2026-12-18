// AI-assisted: Claude (Anthropic), 2026-12-17. Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (quiet versions for the build tools). Reviewed by: Özge Ceren.
// Menu: Clink > Audio > Route All Sounds To Mixer.
// 1. Finds the project's Audio Mixer (prefers one called MainMixer) and its groups Music, SFX, Ambience, UI.
// 2. Saves them in Resources/SO_AudioGroups so runtime code (SfxPlayer, MainMenu) can use them.
// 3. Sets the Output of every AudioSource in our prefabs and scenes:
//    clip "music_*" -> Music, clip "amb_*" -> Ambience, anything else -> SFX.
// Run it again whenever you add a new AudioSource. It only touches Assets/_Project.
using System.Linq;
using System.Text;
using Clink.Sound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace Clink.EditorTools
{
    public static class AudioMixerRouting
    {
        const string GroupsAssetPath = "Assets/_Project/Resources/SO_AudioGroups.asset";
        const string PrefabFolder = "Assets/_Project/Prefabs";
        const string SceneFolder = "Assets/_Project/Scenes";

        [MenuItem("Clink/Audio/Route All Sounds To Mixer")]
        public static void RouteAll()
        {
            var mixer = FindMixer();
            if (mixer == null)
            {
                EditorUtility.DisplayDialog("Clink Audio",
                    "No Audio Mixer found.\n\nIn the Project window: right-click > Create > Audio Mixer, name it MainMixer, " +
                    "and add the child groups Music, SFX, Ambience and UI under Master. Then run this menu again.", "OK");
                return;
            }

            var groups = LoadOrCreateGroups();
            groups.mixer = mixer;
            groups.music = FindGroup(mixer, "Music");
            groups.sfx = FindGroup(mixer, "SFX");
            groups.ambience = FindGroup(mixer, "Ambience");
            groups.ui = FindGroup(mixer, "UI");
            EditorUtility.SetDirty(groups);
            AssetDatabase.SaveAssets();

            var missing = new[] { ("Music", groups.music), ("SFX", groups.sfx), ("Ambience", groups.ambience), ("UI", groups.ui) }
                .Where(p => p.Item2 == null).Select(p => p.Item1).ToArray();
            if (missing.Length > 0)
            {
                EditorUtility.DisplayDialog("Clink Audio",
                    "The mixer '" + mixer.name + "' is missing these groups: " + string.Join(", ", missing) +
                    "\n\nOpen it (Window > Audio > Audio Mixer), right-click Master > Add child group, and name them exactly like that. " +
                    "Then run this menu again.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var log = new StringBuilder();
            int changed = RoutePrefabs(groups, log) + RouteScenes(groups, log);
            AssetDatabase.SaveAssets();

            Debug.Log("[Clink Audio] Routing done, " + changed + " AudioSource(s) changed.\n" + log);
            EditorUtility.DisplayDialog("Clink Audio",
                "Done. " + changed + " AudioSource(s) were routed to the mixer.\nDetails are in the Console.", "OK");
        }

        // ---- quiet versions for Clink > Setup Project and Clink > Build Scene_Game (19 Dec, no dialogs) ----

        /// <summary>Loads Resources/SO_AudioGroups; false (and nothing routed) if it or one of its groups is missing.</summary>
        public static bool TryLoadGroups(out AudioGroups groups)
        {
            groups = AssetDatabase.LoadAssetAtPath<AudioGroups>(GroupsAssetPath);
            return groups != null && groups.music != null && groups.sfx != null && groups.ambience != null && groups.ui != null;
        }

        public static int RoutePrefabsQuiet(StringBuilder log)
        {
            if (!TryLoadGroups(out var groups)) { log.AppendLine("mixer routing skipped: run Clink > Audio > Route All Sounds To Mixer once"); return 0; }
            int n = RoutePrefabs(groups, log);
            log.AppendLine("mixer: " + n + " prefab AudioSource(s) routed");
            return n;
        }

        /// <summary>Routes every AudioSource in the open scene. The caller saves the scene.</summary>
        public static int RouteOpenScene(StringBuilder log)
        {
            if (!TryLoadGroups(out var groups)) { log.AppendLine("mixer routing skipped: run Clink > Audio > Route All Sounds To Mixer once"); return 0; }
            var scene = EditorSceneManager.GetActiveScene();
            int n = 0;
            foreach (var root in scene.GetRootGameObjects()) n += Route(root, groups, scene.name, log);
            if (n > 0) EditorSceneManager.MarkSceneDirty(scene);
            log.AppendLine("mixer: " + n + " AudioSource(s) routed in " + scene.name);
            return n;
        }

        static AudioMixer FindMixer()
        {
            var mixers = AssetDatabase.FindAssets("t:AudioMixer")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<AudioMixer>)
                .Where(m => m != null)
                .ToArray();
            return mixers.FirstOrDefault(m => m.name == "MainMixer") ?? mixers.FirstOrDefault();
        }

        static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            var all = mixer.FindMatchingGroups("Master").Concat(mixer.FindMatchingGroups(name));
            return all.FirstOrDefault(g => g != null && string.Equals(g.name, name, System.StringComparison.OrdinalIgnoreCase));
        }

        static AudioGroups LoadOrCreateGroups()
        {
            var groups = AssetDatabase.LoadAssetAtPath<AudioGroups>(GroupsAssetPath);
            if (groups != null) return groups;
            groups = ScriptableObject.CreateInstance<AudioGroups>();
            AssetDatabase.CreateAsset(groups, GroupsAssetPath);
            return groups;
        }

        /// <summary>Which group an AudioSource belongs to, decided by its clip name.</summary>
        public static AudioMixerGroup Pick(AudioSource source, AudioGroups groups)
        {
            string clip = source.clip != null ? source.clip.name.ToLowerInvariant() : "";
            if (clip.StartsWith("music_")) return groups.music;
            if (clip.StartsWith("amb_")) return groups.ambience;
            if (clip.StartsWith("ui_")) return groups.ui;
            return groups.sfx;
        }

        static int Route(GameObject root, AudioGroups groups, string where, StringBuilder log)
        {
            int n = 0;
            foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
            {
                var target = Pick(src, groups);
                if (src.outputAudioMixerGroup == target) continue;
                src.outputAudioMixerGroup = target;
                EditorUtility.SetDirty(src);
                n++;
                log.AppendLine("  " + where + " / " + src.gameObject.name + " (" + (src.clip != null ? src.clip.name : "no clip") +
                               ") -> " + target.name);
            }
            return n;
        }

        static int RoutePrefabs(AudioGroups groups, StringBuilder log)
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int c = Route(root, groups, System.IO.Path.GetFileNameWithoutExtension(path), log);
                    if (c > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                    n += c;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return n;
        }

        static int RouteScenes(AudioGroups groups, StringBuilder log)
        {
            string startScene = EditorSceneManager.GetActiveScene().path;
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int c = 0;
                foreach (var root in scene.GetRootGameObjects())
                    c += Route(root, groups, scene.name, log);
                if (c > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                n += c;
            }
            if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
            return n;
        }
    }
}

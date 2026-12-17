// AI-assisted: Claude (Anthropic), 2026-12-17. Reviewed by: Özge Ceren.
// Menu: Clink > Audio > Apply Sound Pack (17 Dec).
// Puts the new sounds (Pixabay + own recording, see README) on the prefabs and Scene_Game,
// with in-game volumes matched to the sounds they replace. Safe to run more than once.
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class ApplySoundPack
    {
        const string SfxDir = "Assets/_Project/Audio/SFX/";
        const string PrefabDir = "Assets/_Project/Prefabs/";
        const string GameScene = "Assets/_Project/Scenes/Scene_Game.unity";

        [MenuItem("Clink/Audio/Apply Sound Pack (17 Dec)")]
        public static void Apply()
        {
            var log = new StringBuilder();
            AudioClip C(string n)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".wav");
                if (c == null) log.AppendLine("  MISSING clip " + n);
                return c;
            }

            Edit<PlayerController>("PF_Player", pc =>
            {
                pc.footstepClips = new[] { C("foley_player_footstep_01"), C("foley_player_footstep_02"), C("foley_player_footstep_03") }
                    .Where(c => c != null).ToArray();
                if (pc.footstepSource != null) pc.footstepSource.volume = 0.21f;
                var thrower = pc.GetComponent<ScrapThrower>();
                if (thrower != null) { thrower.throwClip = C("sfx_scrap_throw_01"); thrower.throwVolume = 0.33f; }
            }, log);
            Edit<MetalPiece>("PF_Scrap", m =>
            {
                m.impactClip = C("sfx_scrap_impact_01"); m.impactVolume = 0.8f;
                m.pickupClip = C("foley_scrap_pickup_01"); m.pickupVolume = 1f;
            }, log);
            Edit<PowerCell>("PF_PowerCell", p => { p.pickupClip = C("sfx_cell_pickup_01"); p.pickupVolume = 0.86f; }, log);
            Edit<PressurePlate>("PF_PressurePlate", p => { p.clickClip = C("sfx_plate_press_01"); p.clickVolume = 1f; }, log);
            Edit<Door>("PF_Door", d =>
            {
                d.openClip = C("sfx_door_open_01");
                if (d.audioSource != null) d.audioSource.volume = 0.49f;
            }, log);

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string start = EditorSceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.winClip = C("sfx_game_win_01"); gm.winVolume = 0.89f;
                EditorUtility.SetDirty(gm);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                log.AppendLine("  Scene_Game / GameManager: win sound");
            }
            else log.AppendLine("  MISSING GameManager in Scene_Game");
            if (!string.IsNullOrEmpty(start) && start != GameScene) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            Debug.Log("[Clink Audio] Sound pack applied.\n" + log);
            EditorUtility.DisplayDialog("Clink Audio", "Sound pack applied. Details are in the Console.", "OK");
        }

        static void Edit<T>(string prefab, System.Action<T> change, StringBuilder log) where T : Component
        {
            string path = PrefabDir + prefab + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var c = root.GetComponentInChildren<T>(true);
                if (c == null) { log.AppendLine("  MISSING " + typeof(T).Name + " on " + prefab); return; }
                change(c);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine("  " + prefab + ": done");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}

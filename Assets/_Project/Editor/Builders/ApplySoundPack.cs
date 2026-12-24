// AI-assisted: Claude (Anthropic), 2026-12-17. Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (split into parts the build tools call too; planned sounds). Reviewed by: Özge Ceren.
// Menu: Clink > Audio > Apply Sound Pack (17 Dec).
// Puts the new sounds (Pixabay + own recording, see README) on the prefabs and Scene_Game,
// with in-game volumes matched to the sounds they replace. Safe to run more than once.
// Clink > Setup Project and Clink > Build Scene_Game call ApplyPrefabs / ApplyGameScene / ApplyMenuScene as well,
// so rebuilding never puts the old placeholder sounds back.
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using Clink.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Clink.EditorTools
{
    public static class ApplySoundPack
    {
        const string SfxDir = "Assets/_Project/Audio/SFX/";
        const string MusicDir = "Assets/_Project/Audio/Music/";
        const string PrefabDir = "Assets/_Project/Prefabs/";
        const string GameScene = "Assets/_Project/Scenes/Scene_Game.unity";
        const string MenuScene = "Assets/_Project/Scenes/Scene_MainMenu.unity";

        [MenuItem("Clink/Audio/Apply Sound Pack (17 Dec)")]
        public static void Apply()
        {
            var log = new StringBuilder();
            ApplyPrefabs(log);

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string start = EditorSceneManager.GetActiveScene().path;
            foreach (var path in new[] { GameScene, MenuScene })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (path == GameScene) ApplyGameScene(log); else ApplyMenuScene(log);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(start) && start != MenuScene) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            Debug.Log("[Clink Audio] Sound pack applied.\n" + log);
            EditorUtility.DisplayDialog("Clink Audio", "Sound pack applied. Details are in the Console.", "OK");
        }

        static AudioClip C(string n, StringBuilder log, string dir = SfxDir)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + n + ".wav");
            if (c == null) log.AppendLine("  MISSING clip " + n);
            return c;
        }

        /// <summary>The 17 Dec sounds and volumes on the prefabs (+ the robot alert voice, 19 Dec).</summary>
        public static void ApplyPrefabs(StringBuilder log)
        {
            Edit<PlayerController>("PF_Player", pc =>
            {
                pc.footstepClips = new[] { C("foley_player_footstep_01", log), C("foley_player_footstep_02", log), C("foley_player_footstep_03", log) }
                    .Where(c => c != null).ToArray();
                if (pc.footstepSource != null) pc.footstepSource.volume = 0.42f;
                var thrower = pc.GetComponent<ScrapThrower>();
                if (thrower != null) { thrower.throwClip = C("sfx_scrap_throw_01", log); thrower.throwVolume = 0.33f; }
            }, log);
            Edit<MetalPiece>("PF_Scrap", m =>
            {
                m.impactClip = C("sfx_scrap_impact_01", log); m.impactVolume = 0.8f;
                m.pickupClip = C("foley_scrap_pickup_01", log); m.pickupVolume = 1f;
            }, log);
            Edit<PowerCell>("PF_PowerCell", p => { p.pickupClip = C("sfx_cell_pickup_01", log); p.pickupVolume = 0.86f; }, log);
            Edit<PressurePlate>("PF_PressurePlate", p => { p.clickClip = C("sfx_plate_press_01", log); p.clickVolume = 1f; }, log);
            Edit<Door>("PF_Door", d =>
            {
                d.openClip = C("sfx_door_open_01", log);
                if (d.audioSource != null) d.audioSource.volume = 0.49f;
            }, log);
            // planned row 5 of the README sound list: the robot's alert voice when it hears something
            Edit<RobotStateVisuals>("PF_Robot", v => { v.alertClip = C("sfx_robot_alert", log); v.alertVolume = 0.55f;
                // own recording: "huh?" right after the chirp (README row 21)
                v.huhClip = C("voice_robot_huh_01", log); v.huhVolume = 1f; v.huhDelay = 0.5f; }, log);
        }

        /// <summary>Scene_Game must be the open scene: win sound, and the exit panel's insert / unlock sounds.</summary>
        public static void ApplyGameScene(StringBuilder log)
        {
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.winClip = C("sfx_game_win_01", log); gm.winVolume = 0.89f;
                EditorUtility.SetDirty(gm);
                log.AppendLine("  Scene_Game / GameManager: win sound");
            }
            else log.AppendLine("  MISSING GameManager in Scene_Game");

            // planned row 11: cell insert / exit open
            var panel = Object.FindAnyObjectByType<ExitPanel>();
            if (panel != null)
            {
                panel.insertClip = C("sfx_cell_insert", log); panel.insertVolume = 0.7f;
                panel.unlockClip = C("sfx_exit_unlock", log); panel.unlockVolume = 0.8f;
                EditorUtility.SetDirty(panel);
                log.AppendLine("  Scene_Game / ExitPanel: insert + unlock sounds");
            }
        }

        /// <summary>Scene_MainMenu must be the open scene: menu music (planned row 15).</summary>
        public static void ApplyMenuScene(StringBuilder log)
        {
            var menu = Object.FindAnyObjectByType<MainMenu>();
            if (menu == null) { log.AppendLine("  MISSING MainMenu in Scene_MainMenu"); return; }
            menu.musicClip = C("music_menu_loop", log, MusicDir);
            menu.musicVolume = 0.45f;
            EditorUtility.SetDirty(menu);
            log.AppendLine("  Scene_MainMenu / MainMenu: music");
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

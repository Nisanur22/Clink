// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Özge (layouts), Bünyamin (gameplay objects).
// Menu: Clink > Build Scene_Game. Builds the three-room lab from Laboratory_Pack pieces (GDD section 7)
// and places every gameplay object. Re-running it rebuilds Scene_Game from scratch.
// Layout numbers live in this file so the level designer can move things and rebuild.
// AI-assisted: Claude (Anthropic), 2026-12-19: the lab grows to five rooms (Server Hall with metal grates,
// Reactor Control with the vault lever), five cells, and ambience (reverb per room, machine loops,
// distant one-shots, flickering corridor lamps, danger heartbeat). Reviewed by: Özge (layouts).
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using Clink.Sound;
using Clink.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Clink.EditorTools
{
    public static class LevelBuilder
    {
        const string L = "Assets/Laboratory_Pack/!Prefabs_Level/";
        const string P = "Assets/Laboratory_Pack/!Prefabs_Props/";
        public const string GameScenePath = ProjectSetup.SceneDir + "/Scene_Game.unity";
        public const string MenuScenePath = ProjectSetup.SceneDir + "/Scene_MainMenu.unity";

        static Transform level, gameplay;
        static StringBuilder log;
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        // Room rectangles (x min/max, z min/max). Walls are on a 2 m grid.
        struct Room { public string name; public float x0, x1, z0, z1; public Room(string n, float a, float b, float c, float d) { name = n; x0 = a; x1 = b; z0 = c; z1 = d; } }
        static readonly Room R1 = new Room("Room1_SupplyRoom", -7, 7, 0, 12);
        static readonly Room R2 = new Room("Room2_TestChamber", -7, 7, 16, 30);
        static readonly Room R3 = new Room("Room3_ArchiveHall", -7, 7, 34, 50);
        static readonly Room R4 = new Room("Room4_ServerHall", -7, 7, 54, 72);
        static readonly Room R5 = new Room("Room5_ReactorControl", -9, 9, 76, 94);
        public const int CellsInLevel = 5;

        [MenuItem("Clink/Build Scene_Game (rooms + gameplay)")]
        public static string BuildGameScene()
        {
            log = new StringBuilder();
            cache.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            level = new GameObject("Level").transform;
            gameplay = new GameObject("Gameplay").transform;

            BuildRoomShell(R1, south: false, north: true);
            BuildRoomShell(R2, south: true, north: true);
            BuildRoomShell(R3, south: true, north: true);
            BuildRoomShell(R4, south: true, north: true);
            BuildRoomShell(R5, south: true, north: true);
            Corridor(14f, "Corridor_1_2");
            Corridor(32f, "Corridor_2_3");
            Flicker(Corridor(52f, "Corridor_3_4"));
            Flicker(Corridor(74f, "Corridor_4_5"));
            Corridor(96f, "Corridor_Exit");
            CapCorridorEnd(98f);

            var closet2 = BuildCloset("Closet_Room2", 3, 7, 26, 30, doorOnSouth: true, doorX0: 3, doorX1: 5);
            var closet3 = BuildCloset("Closet_Room3", -7, -3, 46, 50, doorOnSouth: true, doorX0: -5, doorX1: -3);
            BuildCloset("Vault_Room5", -9, -5, 90, 94, doorOnSouth: true, doorX0: -7, doorX1: -5);

            Room1Content();
            Room2Content();
            Room3Content();
            Room4Content();
            Room5Content();
            Lighting();
            Ambience();
            SetupNavMesh();
            Systems();
            // the team's sound pack (win, exit panel) and the Audio Mixer routing survive a rebuild (19 Dec)
            ApplySoundPack.ApplyGameScene(log);
            AudioMixerRouting.RouteOpenScene(log);

            Directory(ProjectSetup.SceneDir);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            BakeAndSaveNavMesh(scene);
            EditorSceneManager.SaveScene(scene, GameScenePath);
            BuildMenuScene();
            SetBuildScenes();
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            log.AppendLine("saved " + GameScenePath);
            Debug.Log("[Clink] Level built:\n" + log);
            return log.ToString();
        }

        // ---------- placement helpers ----------
        static GameObject Prefab(string path)
        {
            if (cache.TryGetValue(path, out var p)) return p;
            p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p == null) log.AppendLine("MISSING prefab " + path);
            cache[path] = p;
            return p;
        }

        static GameObject Place(string path, Vector3 pos, float rotY, Transform parent, float scale = 1f, string name = null)
        {
            var src = Prefab(path);
            if (src == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            if (scale != 1f) go.transform.localScale = Vector3.one * scale;
            if (name != null) go.name = name;
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // A wall segment is 2 m wide; its visible face points along its local +Z.
        // rotY: south edge 0, north edge 180, west edge 90, east edge 270 (faces into the room).
        static readonly string[] WallVariants = { "Rooms/Room_Wall_1.prefab", "Rooms/Room_Wall_2.prefab", "Rooms/Room_Wall_1.prefab", "Rooms/Room_Wall_3.prefab" };

        static void WallSegment(Vector3 center, float rotY, Transform parent, int variant, bool doubleSided = false)
        {
            int n = WallVariants.Length;
            variant = ((variant % n) + n) % n;
            Place(L + WallVariants[variant % WallVariants.Length], center, rotY, parent);
            Place(L + "Rooms/Wall_Border.prefab", center, rotY, parent);
            if (doubleSided)
            {
                Place(L + WallVariants[(variant + 1) % WallVariants.Length], center, rotY + 180f, parent);
                Place(L + "Rooms/Wall_Border.prefab", center, rotY + 180f, parent);
            }
        }

        static void Doorway(Vector3 center, float rotY, Transform parent)
        {
            Place(L + "Rooms/Room_1_Doorway.prefab", center, rotY, parent, 1f, "Doorway");
            Place(L + "Rooms/Wall_Border.prefab", center, rotY, parent);
            Place(L + "Rooms/Wall_Border.prefab", center, rotY + 180f, parent);
        }

        static void BuildRoomShell(Room r, bool south, bool north)
        {
            var root = Group(r.name, level);
            var shell = Group("Shell", root);
            int v = 0;
            for (float x = r.x0 + 1; x < r.x1; x += 2)
                for (float z = r.z0 + 1; z < r.z1; z += 2)
                {
                    Place(L + "Rooms/Room_2_Floor.prefab", new Vector3(x, 0, z), 0, shell);
                    Place(L + "Rooms/Room_2_Ceiling.prefab", new Vector3(x, 0, z), 0, shell);
                }
            for (float x = r.x0 + 1; x < r.x1; x += 2)
            {
                bool gap = Mathf.Abs(x) < 0.5f; // doorways are centred on x = 0
                if (south && gap) Doorway(new Vector3(x, 0, r.z0), 0, shell); else WallSegment(new Vector3(x, 0, r.z0), 0, shell, v++);
                if (north && gap) Doorway(new Vector3(x, 0, r.z1), 180, shell); else WallSegment(new Vector3(x, 0, r.z1), 180, shell, v++);
            }
            for (float z = r.z0 + 1; z < r.z1; z += 2)
            {
                WallSegment(new Vector3(r.x0, 0, z), 90, shell, v++);
                WallSegment(new Vector3(r.x1, 0, z), 270, shell, v++);
            }
            log.AppendLine("room " + r.name);
        }

        static Light Corridor(float zCenter, string name)
        {
            var g = Group(name, level);
            Place(L + "Corridor/Corridor_LP_WCovers.prefab", new Vector3(0, 0, zCenter), 0, g);
            var light = AddLight(new Vector3(0, 2.5f, zCenter), g, new Color(0.8f, 0.9f, 1f), 1.6f, 6f);
            // robots never leave their room: no NavMesh in corridors
            var vol = new GameObject("NoRobots").AddComponent<NavMeshModifierVolume>();
            vol.transform.SetParent(g, false);
            vol.transform.position = new Vector3(0, 1.5f, zCenter);
            vol.size = new Vector3(6f, 3f, 5.6f);
            vol.area = 1; // Not Walkable
            return light;
        }

        // a failing lamp: mood only (19 Dec)
        static void Flicker(Light l)
        {
            var f = l.gameObject.AddComponent<LightFlicker>();
            f.target = l;
        }

        static void CapCorridorEnd(float z)
        {
            var g = Group("ExitCap", level);
            for (int i = -1; i <= 1; i++) WallSegment(new Vector3(i * 2f, 0, z), 180, g, i + 1);
        }

        static Transform BuildCloset(string name, float x0, float x1, float z0, float z1, bool doorOnSouth, float doorX0, float doorX1)
        {
            var g = Group(name, level);
            for (float x = x0 + 1; x < x1; x += 2)
            {
                bool isDoor = x > doorX0 && x < doorX1;
                if (!isDoor) WallSegment(new Vector3(x, 0, z0), 0, g, (int)x, doubleSided: true);
                else Doorway(new Vector3(x, 0, z0), 0, g);
            }
            float innerX = x0 < 0 ? x1 : x0; // the side wall that faces the room
            for (float z = z0 + 1; z < z1; z += 2)
                WallSegment(new Vector3(innerX, 0, z), x0 < 0 ? 270 : 90, g, (int)z, doubleSided: true);
            return g;
        }

        // ---------- gameplay objects ----------
        static T Spawn<T>(string prefabName, Vector3 pos, float rotY, Transform parent, string name = null) where T : Component
        {
            var go = Place(ProjectSetup.PrefabDir + "/" + prefabName + ".prefab", pos, rotY, parent, 1f, name);
            return go != null ? go.GetComponent<T>() : null;
        }

        static PatrolRoute Route(string name, Transform parent, params Vector3[] pts)
        {
            var r = Group(name, parent);
            for (int i = 0; i < pts.Length; i++)
            {
                var w = new GameObject("WP" + i).transform;
                w.SetParent(r, false);
                w.position = pts[i];
            }
            return r.gameObject.AddComponent<PatrolRoute>();
        }

        static RobotBrain Robot(string name, int room, Transform parent, params Vector3[] route)
        {
            var b = Spawn<RobotBrain>("PF_Robot", route[0], 0, parent, name);
            b.roomIndex = room;
            b.route = Route(name + "_Route", parent, route);
            return b;
        }

        static Checkpoint CheckpointAt(int room, Vector3 spawn, Vector3 volumeCenter, Vector3 size, Transform parent)
        {
            var go = new GameObject("Checkpoint_Room" + room);
            go.transform.SetParent(parent, false);
            go.transform.position = volumeCenter;
            var cp = go.AddComponent<Checkpoint>();
            cp.roomIndex = room;
            cp.size = size;
            var sp = new GameObject("Spawn").transform;
            sp.SetParent(go.transform, false);
            sp.position = spawn;
            sp.rotation = Quaternion.identity; // facing +Z, into the room
            cp.spawnPoint = sp;
            return cp;
        }

        static void Scrap(Vector3 pos, Transform parent) { Spawn<MetalPiece>("PF_Scrap", pos, Random.Range(0f, 360f), parent); }

        static void Room1Content()
        {
            var g = Group("Room1_Gameplay", gameplay);
            var props = Group("Props", level.Find(R1.name));
            // a row of tall storage units blocks the direct way north; the gap is on the east side
            for (float x = -6.55f; x <= 2.6f; x += 0.9f) Place(P + "Furniture_Simple/Locker_WShelves.prefab", new Vector3(x, 0, 6f), 180, props);
            Place(P + "Furniture_Complex/Lab_Table_3.prefab", new Vector3(-3.6f, 0, 10.6f), 0, props, 1f, "Bench_Cell1");
            Place(P + "Furniture_Simple/Prop_7_Desk_1.prefab", new Vector3(-4.4f, 0, 1.4f), 180, props, 1f, "Desk_Start");
            Place(P + "Consoles/Console_1.prefab", new Vector3(5.1f, 0, 11.2f), 180, props);
            Place(P + "Furniture_Simple/Props_6_Freezer.prefab", new Vector3(5.2f, 0, 0.7f), 0, props);
            Place(P + "Boxes/Props_4_Box.prefab", new Vector3(-5.3f, 0, 8.2f), 30, props);
            Place(P + "Boxes/Box_Large.prefab", new Vector3(1.5f, 0, 11.4f), 0, props);

            Spawn<PowerCell>("PF_PowerCell", new Vector3(-3.6f, 1.05f, 10.6f), 0, g, "PowerCell_1");
            Scrap(new Vector3(-4.4f, 1.25f, 1.4f), g);
            Scrap(new Vector3(2.4f, 0.1f, 2.6f), g);
            Scrap(new Vector3(4.2f, 0.1f, 1.6f), g);
            Robot("Robot_Room1", 1, g, new Vector3(4.5f, 0, 8f), new Vector3(4.5f, 0, 10.4f), new Vector3(-0.5f, 0, 10.4f), new Vector3(-0.5f, 0, 8f));

            var player = Spawn<PlayerController>("PF_Player", new Vector3(0, 0.05f, 1.6f), 0, g, "Player");
            CheckpointAt(1, new Vector3(0, 0.05f, 1.6f), new Vector3(0, 1.5f, 1.5f), new Vector3(8, 3, 3), g);
        }

        static void Room2Content()
        {
            var g = Group("Room2_Gameplay", gameplay);
            var props = Group("Props", level.Find(R2.name));
            Place(P + "Furniture_Complex/Lab_Table_1.prefab", new Vector3(-3.8f, 0, 19.2f), 0, props);
            Place(P + "Furniture_Complex/Lab_Table_3.prefab", new Vector3(3.6f, 0, 20.4f), 90, props);
            for (float z = 26.6f; z <= 29.4f; z += 0.95f) Place(P + "Furniture_Simple/Locker_WOShelves.prefab", new Vector3(-6.4f, 0, z), 90, props);
            // kept clear of the north doorway (x = 0): the scanner used to block the way to Room 3
            Place(P + "Scanners/Scanner_Base_1.prefab", new Vector3(-3.4f, 0, 28.7f), 180, props);
            Place(P + "Furniture_Simple/Props_6_Box_Large_1.prefab", new Vector3(5.5f, 0, 28.6f), 180, props, 1f, "CellStand_2");

            var door = Spawn<Door>("PF_Door", new Vector3(4f, 0, 26f), 0, g, "Door_Room2");
            door.holdCenter = new Vector3(5f, 1.5f, 27.6f); door.holdSize = new Vector3(4f, 3f, 5f);
            var plate = Spawn<PressurePlate>("PF_PressurePlate", new Vector3(-4.5f, 0.0f, 24f), 0, g, "Plate_Room2");
            plate.linkedDoor = door;
            Spawn<PowerCell>("PF_PowerCell", new Vector3(5.5f, 1.0f, 28.6f), 0, g, "PowerCell_2");
            Scrap(new Vector3(-5.8f, 0.1f, 17.4f), g);
            Scrap(new Vector3(5.8f, 0.1f, 17.6f), g);
            Robot("Robot_Room2", 2, g, new Vector3(2f, 0, 19.5f), new Vector3(2f, 0, 24f), new Vector3(-1.5f, 0, 24f), new Vector3(-1.5f, 0, 19.5f));
            CheckpointAt(2, new Vector3(0, 0.05f, 17.4f), new Vector3(0, 1.5f, 17.6f), new Vector3(4, 3, 3), g);
        }

        static void Room3Content()
        {
            var g = Group("Room3_Gameplay", gameplay);
            var props = Group("Props", level.Find(R3.name));
            // two rows of tall storage units make three narrow aisles; they stop at z 44.5 so a cross aisle
            // in front of the closet (z 45-46) joins all three
            for (float z = 36.5f; z <= 44.6f; z += 1.0f)
            {
                Place(P + "Furniture_Simple/Locker_WShelves.prefab", new Vector3(-3.5f, 0, z), 90, props);
                Place(P + "Furniture_Simple/Locker_WShelves.prefab", new Vector3(3.5f, 0, z), 270, props);
            }
            Place(P + "Furniture_Simple/Props_6_Box_Large_1.prefab", new Vector3(-5.5f, 0, 48.6f), 180, props, 1f, "CellStand_3");
            Place(P + "Furniture_Simple/Props_6_Freezer.prefab", new Vector3(6.3f, 0, 35.2f), 270, props);

            var door = Spawn<Door>("PF_Door", new Vector3(-4f, 0, 46f), 0, g, "Door_Room3");
            door.openOffsets = new[] { new Vector3(-1.95f, 0, 0) }; // slide into the wall on the west side
            door.holdCenter = new Vector3(-5f, 1.5f, 47.6f); door.holdSize = new Vector3(4f, 3f, 5f);
            var plate = Spawn<PressurePlate>("PF_PressurePlate", new Vector3(5.5f, 0f, 40f), 0, g, "Plate_Room3");
            plate.linkedDoor = door;
            Spawn<PowerCell>("PF_PowerCell", new Vector3(-5.5f, 1.0f, 48.6f), 0, g, "PowerCell_3");
            Scrap(new Vector3(-6.0f, 0.1f, 35.4f), g);
            Scrap(new Vector3(6.0f, 0.1f, 36.6f), g);
            Robot("Robot_Room3", 3, g, new Vector3(0f, 0, 38.5f), new Vector3(0f, 0, 45.6f));
            CheckpointAt(3, new Vector3(0, 0.05f, 35.4f), new Vector3(0, 1.5f, 35.6f), new Vector3(4, 3, 3), g);
            // the exit panel moved to Room 5 (19 Dec); a plain console keeps the corner furnished
            Place(P + "Consoles/Console_3.prefab", new Vector3(3.2f, 0, 49.2f), 180, props);
        }

        // Exit panel (needs CellsInLevel cells), exit door in the north doorway, and the trigger in the corridor behind it.
        static void ExitArea(Transform g, Vector3 panelPos, float doorZ)
        {
            var panelGo = Place(P + "Consoles/Console_1.prefab", panelPos, 180, g, 1f, "ExitPanel");
            var col = panelGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0.2f, 0.75f, 0f);
            col.size = new Vector3(1.3f, 1.5f, 1.4f);
            var panel = panelGo.AddComponent<ExitPanel>();
            var slots = new List<Renderer>();
            var mCell = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_PowerCell.mat");
            for (int i = 0; i < CellsInLevel; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.name = "CellSlot" + i;
                s.transform.SetParent(panelGo.transform, false);
                s.transform.localPosition = new Vector3(-0.4f + i * 0.2f, 1.6f, 0.2f);
                s.transform.localScale = new Vector3(0.11f, 0.1f, 0.11f);
                s.GetComponent<Renderer>().sharedMaterial = mCell;
                s.SetActive(false);
                slots.Add(s.GetComponent<Renderer>());
            }
            panel.cellSlots = slots.ToArray();
            var exitDoor = Spawn<Door>("PF_Door", new Vector3(0f, 0, doorZ), 0, g, "ExitDoor");
            panel.exitDoor = exitDoor;
            var exitGo = new GameObject("ExitTrigger");
            exitGo.transform.SetParent(g, false);
            exitGo.transform.position = new Vector3(0, 1.5f, doorZ + 2.6f);
            var exit = exitGo.AddComponent<ExitTrigger>();
            exit.size = new Vector3(4f, 3f, 2.4f);
            exit.exitDoor = exitDoor;
        }

        // ---------- Room 4: Server Hall (19 Dec) ----------
        // Two rows of server racks make three lanes. Metal grates (NoisyFloor) are heard even when sneaking:
        // a band at the entrance, the whole centre lane, and the north aisle except the east end.
        // The cell is in the north-east corner, next to the end of the east robot's patrol: lure it away first.
        static void Room4Content()
        {
            var g = Group("Room4_Gameplay", gameplay);
            var props = Group("Props", level.Find(R4.name));
            var mGreen = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_PowerCell.mat");
            var mAmber = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_PlateRim.mat");
            var state = Random.state;
            Random.InitState(4); // same blinking-light pattern on every rebuild
            for (float z = 58.6f; z <= 67.7f; z += 1.0f)
            {
                // playtest 19 Dec: a 2 m gap half way along both rows, so robots (and thrown scrap) can cross between
                // the lanes; without it the east robot could only be lured out of its lane from the far ends
                if (z > 62.1f && z < 64.1f) continue;
                Place(P + "Furniture_Simple/Locker_WOShelves.prefab", new Vector3(-3.2f, 0, z), 90, props, 1f, "Rack");
                Place(P + "Furniture_Simple/Locker_WOShelves.prefab", new Vector3(3.2f, 0, z), 270, props, 1f, "Rack");
                // status LEDs on both faces of each rack
                foreach (float x in new[] { -3.72f, -2.68f, 2.68f, 3.72f })
                    for (int k = 0; k < 2; k++)
                        Led(props, new Vector3(x, Random.Range(0.8f, 2.1f), z + Random.Range(-0.3f, 0.3f)), Random.value < 0.75f ? mGreen : mAmber);
            }
            Random.state = state;
            Place(P + "Consoles/Console_2.prefab", new Vector3(-5.4f, 0, 54.8f), 0, props);
            Place(P + "Consoles/Console_5.prefab", new Vector3(5.2f, 0, 54.8f), 0, props);
            Place(P + "Furniture_Simple/Props_6_Box_Large_2.prefab", new Vector3(-6.2f, 0, 66f), 90, props);
            foreach (float x in new[] { -4f, 0f, 4f })
                foreach (float z in new[] { 59f, 65f, 70.5f })
                    Place(L + "Rooms/Room_2_Pipes.prefab", new Vector3(x, 0, z), 0, props);

            Grate("Grate_Entrance", new Vector3(0, 0, 57.5f), 14, 2, g);
            Grate("Grate_CentreLane", new Vector3(0, 0, 64f), 6, 10, g);
            Grate("Grate_NorthAisle", new Vector3(-2f, 0, 70f), 10, 2, g);

            Place(P + "Furniture_Simple/Props_6_Box_Large_1.prefab", new Vector3(5.6f, 0, 71.3f), 180, props, 1f, "CellStand_4");
            Spawn<PowerCell>("PF_PowerCell", new Vector3(5.6f, 1.0f, 71.3f), 0, g, "PowerCell_4");
            Scrap(new Vector3(-1.6f, 0.1f, 55.6f), g);
            Scrap(new Vector3(6.2f, 0.1f, 55.8f), g);
            Scrap(new Vector3(-6.3f, 0.1f, 63.6f), g);
            Robot("Robot_Room4_East", 4, g, new Vector3(5.3f, 0, 60.5f), new Vector3(5.3f, 0, 67f));
            Robot("Robot_Room4_North", 4, g, new Vector3(-5.2f, 0, 61f), new Vector3(-5.2f, 0, 70.3f), new Vector3(1.8f, 0, 70.3f));
            CheckpointAt(4, new Vector3(0, 0.05f, 55.4f), new Vector3(0, 1.5f, 55.6f), new Vector3(4, 3, 3), g);

            // the machines: two humming racks
            Loop3D("ServerFans_W", "amb_server_loop", new Vector3(-3.2f, 1.8f, 61f), props, 0.5f, 2f, 14f);
            Loop3D("ServerFans_E", "amb_server_loop", new Vector3(3.2f, 1.8f, 66f), props, 0.45f, 2f, 14f);
        }

        static void Led(Transform parent, Vector3 pos, Material m)
        {
            var led = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(led.GetComponent<Collider>());
            led.name = "LED";
            led.transform.SetParent(parent, false);
            led.transform.position = pos;
            led.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            var r = led.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // A metal grate: 1 m floor tiles, a yellow hazard border and the NoisyFloor box the player controller checks.
        static NoisyFloor Grate(string name, Vector3 center, int sizeX, int sizeZ, Transform parent)
        {
            var root = Group(name, parent);
            root.position = center;
            var mGrate = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_Grate.mat");
            var mHazard = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_Hazard.mat");
            for (int i = 0; i < sizeX; i++)
                for (int j = 0; j < sizeZ; j++)
                {
                    var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(t.GetComponent<Collider>());
                    t.name = "GrateTile";
                    t.transform.SetParent(root, false);
                    t.transform.localPosition = new Vector3(-sizeX * 0.5f + 0.5f + i, 0.012f, -sizeZ * 0.5f + 0.5f + j);
                    t.transform.localScale = new Vector3(0.98f, 0.02f, 0.98f);
                    t.GetComponent<Renderer>().sharedMaterial = mGrate;
                }
            void Edge(Vector3 pos, Vector3 scale)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(e.GetComponent<Collider>());
                e.name = "HazardEdge";
                e.transform.SetParent(root, false);
                e.transform.localPosition = pos;
                e.transform.localScale = scale;
                e.GetComponent<Renderer>().sharedMaterial = mHazard;
            }
            Edge(new Vector3(0, 0.016f, -sizeZ * 0.5f), new Vector3(sizeX, 0.02f, 0.12f));
            Edge(new Vector3(0, 0.016f, sizeZ * 0.5f), new Vector3(sizeX, 0.02f, 0.12f));
            Edge(new Vector3(-sizeX * 0.5f, 0.016f, 0), new Vector3(0.12f, 0.02f, sizeZ));
            Edge(new Vector3(sizeX * 0.5f, 0.016f, 0), new Vector3(0.12f, 0.02f, sizeZ));
            var floor = root.gameObject.AddComponent<NoisyFloor>();
            floor.size = new Vector3(sizeX, 1.5f, sizeZ);
            return floor;
        }

        // ---------- Room 5: Reactor Control (19 Dec) ----------
        // A wide hall around the reactor core. The last cell is in the vault (north-west). The lever on the east wall
        // opens the vault for 20 s, but its clank (17 m) pulls both robots to the lever: pull it, then circle the
        // reactor the other way. The exit panel and exit door are on the north wall.
        static void Room5Content()
        {
            var g = Group("Room5_Gameplay", gameplay);
            var props = Group("Props", level.Find(R5.name));
            var mBlock = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_Blocker.mat");
            var mCore = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_ReactorCore.mat");
            var mHazard = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_Hazard.mat");

            // reactor core: base, glowing column, three cage rings; colliders on base and column block the NavMesh
            var core = Group("ReactorCore", props);
            core.position = new Vector3(0, 0, 85f);
            Shape(PrimitiveType.Cylinder, "Base", core, new Vector3(0, 0.15f, 0), new Vector3(4.2f, 0.15f, 4.2f), mBlock, true);
            Shape(PrimitiveType.Cylinder, "Column", core, new Vector3(0, 2.1f, 0), new Vector3(2.4f, 1.8f, 2.4f), mCore, true);
            for (int i = 0; i < 3; i++)
                Shape(PrimitiveType.Cylinder, "CageRing", core, new Vector3(0, 1.1f + i * 1.1f, 0), new Vector3(2.9f, 0.05f, 2.9f), mBlock, false);
            foreach (var p in new[] { new Vector3(-2.7f, 0, 82.3f), new Vector3(2.7f, 0, 82.3f), new Vector3(-2.7f, 0, 87.7f), new Vector3(2.7f, 0, 87.7f) })
                Place(P + "Canisters/Props_5_Canister_4.prefab", p, 0, props);
            var glow = AddLight(new Vector3(0, 2.4f, 85f), core, new Color(0.35f, 0.85f, 1f), 3.2f, 12f);
            var pulse = glow.gameObject.AddComponent<LightPulse>();
            pulse.target = glow;
            Loop3D("ReactorHum", "amb_reactor_loop", new Vector3(0, 1.5f, 85f), core, 0.6f, 3f, 24f);

            // control desks along the walls (clear of the vault, the lever and the exit panel)
            Place(P + "Consoles/Console_3.prefab", new Vector3(-8.2f, 0, 81.5f), 90, props);
            Place(P + "Consoles/Console_4.prefab", new Vector3(-8.2f, 0, 83.5f), 90, props);
            Place(P + "Consoles/Console_2.prefab", new Vector3(8.3f, 0, 80.5f), 270, props);
            Place(P + "Consoles/Console_5.prefab", new Vector3(8.3f, 0, 82.5f), 270, props);
            Place(P + "Furniture_Simple/Locker_WShelves.prefab", new Vector3(3.5f, 0, 93.4f), 180, props);
            Place(P + "Furniture_Simple/Locker_WShelves.prefab", new Vector3(-3.6f, 0, 93.4f), 180, props);
            foreach (float x in new[] { -6f, -2f, 2f, 6f })
                Place(L + "Rooms/Room_2_Pipes.prefab", new Vector3(x, 0, 79f), 0, props);

            // the vault
            var vault = Spawn<Door>("PF_Door", new Vector3(-6f, 0, 90f), 0, g, "Door_Vault");
            vault.openOffsets = new[] { new Vector3(-1.95f, 0, 0) };
            vault.holdCenter = new Vector3(-7f, 1.5f, 91.8f); vault.holdSize = new Vector3(4f, 3f, 4.6f);
            Place(P + "Furniture_Simple/Props_6_Box_Large_1.prefab", new Vector3(-7.6f, 0, 93.3f), 180, props, 1f, "CellStand_5");
            Spawn<PowerCell>("PF_PowerCell", new Vector3(-7.6f, 1.0f, 93.3f), 0, g, "PowerCell_5");
            AddLight(new Vector3(-7f, 2.8f, 92f), g, new Color(1f, 0.25f, 0.15f), 1.6f, 4.5f);

            // the lever
            var lever = BuildLever(new Vector3(8.55f, 0, 88f), 270f, g);
            lever.vaultDoor = vault;
            lever.pullClip = ProjectSetup.Clip("sfx_lever_pull");
            foreach (var (pos, scale) in new[] {
                (new Vector3(7.6f, 0.016f, 86.9f), new Vector3(1.6f, 0.02f, 0.12f)), (new Vector3(7.6f, 0.016f, 89.1f), new Vector3(1.6f, 0.02f, 0.12f)),
                (new Vector3(6.8f, 0.016f, 88f), new Vector3(0.12f, 0.02f, 2.2f)) })
                Shape(PrimitiveType.Cube, "LeverHazard", g, pos, scale, mHazard, false);

            Scrap(new Vector3(-2.0f, 0.1f, 77.6f), g);
            Scrap(new Vector3(3.4f, 0.1f, 77.8f), g);
            Scrap(new Vector3(8.2f, 0.1f, 78.4f), g);
            Robot("Robot_Room5_Vault", 5, g, new Vector3(-7f, 0, 88.2f), new Vector3(-2f, 0, 88.2f));
            Robot("Robot_Room5_South", 5, g, new Vector3(-5.5f, 0, 80.5f), new Vector3(5.5f, 0, 80.5f));
            CheckpointAt(5, new Vector3(0, 0.05f, 77.4f), new Vector3(0, 1.5f, 77.6f), new Vector3(4, 3, 3), g);

            ExitArea(g, new Vector3(6.0f, 0, 93.2f), 94f);
            // two red emergency lamps, one of them failing
            AddLight(new Vector3(-8.3f, 3.2f, 88.6f), g, new Color(1f, 0.2f, 0.12f), 1.3f, 5f);
            Flicker(AddLight(new Vector3(8.3f, 3.2f, 92.6f), g, new Color(1f, 0.2f, 0.12f), 1.3f, 5f));
        }

        static GameObject Shape(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // Lever box on a wall: rotY makes its front face the room. The handle swings forward when pulled.
        static NoiseLever BuildLever(Vector3 pos, float rotY, Transform parent)
        {
            var root = new GameObject("VaultLever");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, rotY, 0);
            var mBlock = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_Blocker.mat");
            var mHandle = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_LeverHandle.mat");
            var mLamp = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.MatDir + "/M_LeverHandle.mat");
            Shape(PrimitiveType.Cube, "Box", root.transform, new Vector3(0, 0.75f, 0), new Vector3(0.7f, 1.5f, 0.45f), mBlock, false);
            var pivot = new GameObject("HandlePivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, 1.05f, 0.25f);
            Shape(PrimitiveType.Cylinder, "Handle", pivot, new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.3f, 0.07f), mBlock, false);
            Shape(PrimitiveType.Sphere, "Knob", pivot, new Vector3(0, 0.62f, 0), new Vector3(0.16f, 0.16f, 0.16f), mHandle, false);
            var lamp = Shape(PrimitiveType.Cube, "Lamp", root.transform, new Vector3(0, 1.6f, 0.05f), new Vector3(0.3f, 0.12f, 0.3f), mLamp, false);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.9f, 0.1f);
            col.size = new Vector3(0.8f, 1.8f, 0.7f);
            var lever = root.AddComponent<NoiseLever>();
            lever.handle = pivot;
            lever.lamp = lamp.GetComponent<Renderer>();
            lever.openSeconds = 20f; // playtest 19 Dec: 14 s was too short when sneaking past the robots coming to the lever
            lever.noiseRadius = 17f;
            return lever;
        }

        // A looping machine sound in the world, routed to the Ambience group by its amb_ name.
        static AudioSource Loop3D(string name, string clip, Vector3 pos, Transform parent, float volume, float minDist, float maxDist)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = ProjectSetup.Clip(clip);
            a.loop = true;
            a.playOnAwake = true;
            a.volume = volume;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = minDist;
            a.maxDistance = maxDist;
            a.dopplerLevel = 0f;
            return a;
        }

        // ---------- lights, navmesh, systems ----------
        static Light AddLight(Vector3 pos, Transform parent, Color c, float intensity, float range, bool shadows = false)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        static void RoomLights(Room r) { RoomLights(r, new Color(1f, 0.93f, 0.82f), 2.2f); }

        static void RoomLights(Room r, Color warm, float intensity)
        {
            var g = Group("Lights", level.Find(r.name));
            float w = r.x1 - r.x0, d = r.z1 - r.z0;
            int nx = w > 15 ? 3 : 2, nz = d > 13 ? 3 : 2;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var pos = new Vector3(r.x0 + w * (i + 0.5f) / nx, 3.6f, r.z0 + d * (j + 0.5f) / nz);
                    Place(P + "Lights/Lab_Light_2.prefab", new Vector3(pos.x, 3.95f, pos.z), 0, g);
                    AddLight(pos, g, warm, intensity, 8f, i == 0 && j == 0);
                }
        }

        static void Lighting()
        {
            RoomLights(R1);
            RoomLights(R2);
            RoomLights(R3);
            RoomLights(R4, new Color(0.78f, 0.88f, 1f), 1.9f); // cold server-room light
            RoomLights(R5, new Color(1f, 0.9f, 0.8f), 1.7f);   // dimmer: the reactor glow carries the room
            var sun = new GameObject("Directional Light (dim)").AddComponent<Light>();
            sun.transform.SetParent(level, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.05f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
            RenderSettings.fog = false;

            var volGo = new GameObject("Global Volume");
            volGo.transform.SetParent(level, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProjectSetup.SettingsDir + "/VP_Lab.asset");
        }

        static void SetupNavMesh()
        {
            var surface = level.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        }

        static void BakeAndSaveNavMesh(Scene scene)
        {
            var surface = level.GetComponent<NavMeshSurface>();
            surface.BuildNavMesh();
            string dir = ProjectSetup.SceneDir + "/Scene_Game";
            Directory(dir);
            string path = dir + "/NavMesh-Level.asset";
            AssetDatabase.DeleteAsset(path);
            var data = surface.navMeshData;
            surface.RemoveData();
            AssetDatabase.CreateAsset(data, path);
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            surface.AddData();
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(scene);
            var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
            log.AppendLine("navmesh baked: " + tri.vertices.Length + " verts");
        }

        static void Systems()
        {
            var sys = new GameObject("GameSystems");
            var gm = sys.AddComponent<GameManager>();
            gm.cellsNeeded = CellsInLevel;
            var cpm = sys.AddComponent<CheckpointManager>();
            cpm.player = Object.FindAnyObjectByType<PlayerController>();
            sys.AddComponent<SoundRingFx>();
            var amb = sys.AddComponent<AudioSource>();
            amb.loop = true;
            amb.playOnAwake = true;
            amb.volume = 0.35f;
            amb.spatialBlend = 0f;
            amb.clip = ProjectSetup.Clip("amb_lab_loop");
            var sfx = sys.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.volume = 0.7f;
            gm.sfxSource = sfx;
            gm.caughtClip = ProjectSetup.Clip("sfx_capture_alarm");

            var ui = new GameObject("UI");
            ui.AddComponent<HUDController>();
            ui.AddComponent<PauseMenu>();
            ui.AddComponent<EndScreen>();
            ui.AddComponent<DevOverlay>();

            // a heartbeat that fades in when a hunting robot is close (player-only sound)
            var hbGo = new GameObject("DangerHeartbeat");
            hbGo.transform.SetParent(sys.transform, false);
            var hbSrc = hbGo.AddComponent<AudioSource>();
            hbSrc.clip = ProjectSetup.Clip("sfx_heartbeat_loop");
            hbSrc.loop = true;
            hbSrc.playOnAwake = false;
            hbSrc.volume = 0f;
            hbSrc.spatialBlend = 0f;
            hbGo.AddComponent<DangerHeartbeat>();
        }

        // ---------- ambience (19 Dec) ----------
        // Reverb per room, and distant one-shots (creaks, steam, a far clank) that robots never hear.
        static void Ambience()
        {
            var root = new GameObject("Ambience").transform;
            Reverb(R1, AudioReverbPreset.Room, root);
            Reverb(R2, AudioReverbPreset.Stoneroom, root);
            Reverb(R3, AudioReverbPreset.Hallway, root);
            Reverb(R4, AudioReverbPreset.StoneCorridor, root);
            Reverb(R5, AudioReverbPreset.Auditorium, root);

            var pts = Group("OneShotPoints", root);
            var list = new List<Transform>();
            foreach (var r in new[] { R1, R2, R3, R4, R5 })
                foreach (var c in new[] { new Vector2(r.x0 + 1f, r.z0 + 1f), new Vector2(r.x1 - 1f, r.z0 + 1f), new Vector2(r.x0 + 1f, r.z1 - 1f), new Vector2(r.x1 - 1f, r.z1 - 1f) })
                {
                    var p = new GameObject("Point_" + r.name.Substring(0, 5) + "_" + list.Count).transform;
                    p.SetParent(pts, false);
                    p.position = new Vector3(c.x, 3.2f, c.y);
                    list.Add(p);
                }
            var go = new GameObject("AmbientOneShots");
            go.transform.SetParent(root, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.clip = ProjectSetup.Clip("amb_creak_1"); // lets the mixer routing pick the Ambience group
            var one = go.AddComponent<AmbientOneShots>();
            one.clips = new[] { "amb_creak_1", "amb_creak_2", "amb_steam_hiss", "amb_distant_clank" }
                .Select(ProjectSetup.Clip).Where(c => c != null).ToArray();
            one.points = list.ToArray();
            log.AppendLine("ambience: 5 reverb zones, " + one.clips.Length + " one-shot clips, " + list.Count + " points");
        }

        static void Reverb(Room r, AudioReverbPreset preset, Transform parent)
        {
            var go = new GameObject("Reverb_" + r.name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((r.x0 + r.x1) * 0.5f, 1.6f, (r.z0 + r.z1) * 0.5f);
            var z = go.AddComponent<AudioReverbZone>();
            z.reverbPreset = preset;
            float half = Mathf.Min(r.x1 - r.x0, r.z1 - r.z0) * 0.5f;
            z.minDistance = half * 0.9f;
            z.maxDistance = half + 3f;
        }

        static void BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            camGo.AddComponent<AudioListener>();
            var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
            menu.selectClip = ProjectSetup.Clip("sfx_plate_click");
            menu.confirmClip = ProjectSetup.Clip("sfx_scrap_impact");
            var amb = menu.gameObject.AddComponent<AudioSource>();
            amb.clip = ProjectSetup.Clip("amb_lab_loop");
            amb.loop = true;
            amb.playOnAwake = true;
            amb.volume = 0.25f;
            amb.spatialBlend = 0f;
            ApplySoundPack.ApplyMenuScene(log);
            AudioMixerRouting.RouteOpenScene(log);
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
        }

        static void Directory(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        // ---------- checks used by the agent / tests ----------
        [MenuItem("Clink/Check Scene_Game")]
        public static string CheckScene()
        {
            var sb = new StringBuilder();
            sb.AppendLine("robots=" + Object.FindObjectsByType<RobotBrain>().Length);
            sb.AppendLine("cells=" + Object.FindObjectsByType<PowerCell>(FindObjectsInactive.Include).Length);
            sb.AppendLine("scraps=" + Object.FindObjectsByType<MetalPiece>().Length);
            sb.AppendLine("plates=" + Object.FindObjectsByType<PressurePlate>().Length);
            sb.AppendLine("doors=" + Object.FindObjectsByType<Door>().Length);
            sb.AppendLine("checkpoints=" + Object.FindObjectsByType<Checkpoint>().Length);
            sb.AppendLine("exitPanels=" + Object.FindObjectsByType<ExitPanel>().Length);
            sb.AppendLine("levers=" + Object.FindObjectsByType<NoiseLever>().Length);
            sb.AppendLine("grates=" + Object.FindObjectsByType<NoisyFloor>().Length);
            sb.AppendLine("reverbZones=" + Object.FindObjectsByType<AudioReverbZone>().Length);
            var gmCheck = Object.FindAnyObjectByType<GameManager>();
            sb.AppendLine("cellsNeeded=" + (gmCheck != null ? gmCheck.cellsNeeded : 0));
            var leverCheck = Object.FindAnyObjectByType<NoiseLever>();
            foreach (var r in Object.FindObjectsByType<RobotBrain>())
            {
                bool onMesh = UnityEngine.AI.NavMesh.SamplePosition(r.transform.position, out var hit, 0.6f, UnityEngine.AI.NavMesh.AllAreas);
                sb.Append(r.name).Append(" onNavMesh=").Append(onMesh);
                foreach (var p in Object.FindObjectsByType<PressurePlate>())
                {
                    if (Mathf.Abs(p.transform.position.z - r.transform.position.z) > 9f) continue;
                    var path = new NavMeshPath();
                    UnityEngine.AI.NavMesh.CalculatePath(hit.position, p.transform.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    sb.Append(" pathTo(").Append(p.name).Append(")=").Append(path.status);
                }
                if (leverCheck != null && r.roomIndex == 5)
                {
                    var path = new NavMeshPath();
                    UnityEngine.AI.NavMesh.SamplePosition(leverCheck.transform.position, out var leverHit, 1.5f, UnityEngine.AI.NavMesh.AllAreas);
                    UnityEngine.AI.NavMesh.CalculatePath(hit.position, leverHit.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    float dist = Vector3.Distance(r.transform.position, leverCheck.transform.position + Vector3.up);
                    sb.Append(" pathTo(lever)=").Append(path.status).Append(" hearsLever=").Append(dist <= leverCheck.noiseRadius);
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}

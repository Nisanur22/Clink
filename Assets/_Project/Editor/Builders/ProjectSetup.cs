// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur (P0 setup).
// Menu: Clink > Setup Project. Safe to run again: it rebuilds our own prefabs/materials, never touches third-party folders.
using System.IO;
using System.Linq;
using System.Text;
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Clink.EditorTools
{
    public static class ProjectSetup
    {
        public const string Root = "Assets/_Project";
        public const string PrefabDir = Root + "/Prefabs";
        public const string MatDir = Root + "/Art/Materials";
        public const string SceneDir = Root + "/Scenes";
        public const string SettingsDir = Root + "/Settings";
        public const string RobotSource = "Assets/RobotSphere/Assets/Prefab/robotSphere.prefab";

        [MenuItem("Clink/Setup Project (folders, tags, prefabs)")]
        public static string Run()
        {
            var log = new StringBuilder();
            EnsureFolders(log);
            EnsureTagsAndLayers(log);
            EnsureTuning(log);
            CreateMaterials(log);
            CreatePrefabs(log);
            AssignAudio(log);
            CreateVolumeProfile(log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Clink] Setup done:\n" + log);
            return log.ToString();
        }

        static void EnsureFolders(StringBuilder log)
        {
            string[] dirs =
            {
                Root, Root + "/Scripts", PrefabDir, SceneDir, Root + "/Art", MatDir, Root + "/Art/Models",
                Root + "/Art/Textures", Root + "/Art/Icons", Root + "/Audio", Root + "/Audio/SFX", Root + "/Audio/Music",
                SettingsDir, Root + "/Resources"
            };
            foreach (var d in dirs)
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
                log.AppendLine("folder " + d);
            }
        }

        static void EnsureTagsAndLayers(StringBuilder log)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = tm.FindProperty("tags");
            foreach (var t in new[] { "Robot", "Scrap", "PowerCell" })
            {
                bool found = false;
                for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == t) found = true;
                if (!found)
                {
                    tags.InsertArrayElementAtIndex(tags.arraySize);
                    tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = t;
                    log.AppendLine("tag " + t);
                }
            }
            var layers = tm.FindProperty("layers");
            SetLayer(layers, 8, "Robot", log);
            SetLayer(layers, 9, "Interactable", log);
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetLayer(SerializedProperty layers, int index, string name, StringBuilder log)
        {
            var p = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = name; log.AppendLine("layer " + index + " " + name); }
        }

        static void EnsureTuning(StringBuilder log)
        {
            string path = Root + "/Resources/SO_GameTuning.asset";
            if (AssetDatabase.LoadAssetAtPath<GameTuning>(path) != null) return;
            var t = ScriptableObject.CreateInstance<GameTuning>();
            AssetDatabase.CreateAsset(t, path);
            log.AppendLine("created " + path);
        }

        // ---------- materials ----------
        public static Material Mat(string name, Color baseColor, float metallic = 0f, float smooth = 0.5f, Color? emission = null)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void CreateMaterials(StringBuilder log)
        {
            Mat("M_Scrap", new Color(0.55f, 0.57f, 0.6f), 0.9f, 0.55f);
            Mat("M_PowerCell", new Color(0.2f, 0.9f, 0.35f), 0.1f, 0.8f, new Color(0.15f, 1.6f, 0.35f));
            Mat("M_PowerCellCasing", new Color(0.18f, 0.19f, 0.21f), 0.8f, 0.6f);
            Mat("M_Plate", new Color(0.16f, 0.17f, 0.19f), 0.8f, 0.4f);
            Mat("M_PlateRim", new Color(0.9f, 0.5f, 0.1f), 0f, 0.5f, new Color(1.6f, 0.8f, 0.15f));
            Mat("M_Door", new Color(0.86f, 0.87f, 0.88f), 0.2f, 0.45f);
            Mat("M_DoorStripe", new Color(0.95f, 0.45f, 0.08f), 0f, 0.4f, new Color(0.4f, 0.15f, 0.02f));
            Mat("M_Blocker", new Color(0.3f, 0.3f, 0.32f), 0.3f, 0.3f);
            // 19 Dec: Room 4 metal grates, Room 5 reactor and lever
            var grate = Mat("M_Grate", new Color(0.75f, 0.77f, 0.8f), 0.85f, 0.45f);
            var grateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/T_Grate.png");
            if (grateTex != null)
            {
                grate.SetTexture("_BaseMap", grateTex);
                grate.SetTexture("_MainTex", grateTex);
                EditorUtility.SetDirty(grate);
            }
            Mat("M_Hazard", new Color(1f, 0.78f, 0.1f), 0f, 0.4f, new Color(0.7f, 0.5f, 0.04f));
            Mat("M_LeverHandle", new Color(0.9f, 0.12f, 0.08f), 0.3f, 0.6f, new Color(0.6f, 0.04f, 0.02f));
            Mat("M_ReactorCore", new Color(0.25f, 0.75f, 0.95f), 0f, 0.9f, new Color(0.35f, 1.5f, 2.4f));
            log.AppendLine("materials ok");
        }

        // ---------- prefabs ----------
        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static T Save<T>(GameObject go, string name) where T : Component
        {
            string path = PrefabDir + "/" + name + ".prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved != null ? saved.GetComponent<T>() : null;
        }

        static void CreatePrefabs(StringBuilder log)
        {
            var mScrap = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Scrap.mat");
            var mCell = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PowerCell.mat");
            var mCasing = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PowerCellCasing.mat");
            var mPlate = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Plate.mat");
            var mRim = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PlateRim.mat");
            var mDoor = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Door.mat");
            var mStripe = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_DoorStripe.mat");

            // Scrap
            {
                var go = new GameObject("PF_Scrap");
                go.tag = "Scrap";
                Prim(PrimitiveType.Cube, "Body", go.transform, Vector3.zero, new Vector3(0.3f, 0.06f, 0.16f), mScrap, true);
                Prim(PrimitiveType.Cube, "Bent", go.transform, new Vector3(0.13f, 0.04f, 0f), new Vector3(0.06f, 0.1f, 0.16f), mScrap, false);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                go.AddComponent<MetalPiece>();
                Save<MetalPiece>(go, "PF_Scrap");
            }
            // Power cell
            {
                var go = new GameObject("PF_PowerCell");
                go.tag = "PowerCell";
                var core = Prim(PrimitiveType.Cylinder, "Core", go.transform, new Vector3(0, 0.22f, 0), new Vector3(0.16f, 0.16f, 0.16f), mCell, false);
                Prim(PrimitiveType.Cylinder, "CapTop", go.transform, new Vector3(0, 0.4f, 0), new Vector3(0.2f, 0.03f, 0.2f), mCasing, false);
                Prim(PrimitiveType.Cylinder, "CapBottom", go.transform, new Vector3(0, 0.04f, 0), new Vector3(0.2f, 0.03f, 0.2f), mCasing, false);
                var col = go.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0, 0.22f, 0);
                col.radius = 0.14f;
                col.height = 0.5f;
                var lgo = new GameObject("Glow");
                lgo.transform.SetParent(go.transform, false);
                lgo.transform.localPosition = new Vector3(0, 0.25f, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.3f, 1f, 0.45f);
                l.range = 2.5f;
                l.intensity = 1.5f;
                l.shadows = LightShadows.None;
                go.AddComponent<PowerCell>();
                Save<PowerCell>(go, "PF_PowerCell");
            }
            // Pressure plate
            {
                var go = new GameObject("PF_PressurePlate");
                Prim(PrimitiveType.Cube, "Plate", go.transform, new Vector3(0, 0.03f, 0), new Vector3(1.5f, 0.06f, 1.5f), mPlate, false);
                var rim = Prim(PrimitiveType.Cube, "Rim", go.transform, new Vector3(0, 0.015f, 0), new Vector3(1.72f, 0.03f, 1.72f), mRim, false);
                var plate = go.AddComponent<PressurePlate>();
                plate.indicator = rim.GetComponent<Renderer>();
                Save<PressurePlate>(go, "PF_PressurePlate");
            }
            // Door (pivot = middle of the opening on the floor; slides along local +X)
            {
                var go = new GameObject("PF_Door");
                var panel = Prim(PrimitiveType.Cube, "Panel", go.transform, new Vector3(0, 1.3f, 0), new Vector3(1.96f, 2.6f, 0.12f), mDoor, true);
                Prim(PrimitiveType.Cube, "Stripe", panel.transform, new Vector3(0, 0.05f, 0), new Vector3(1.01f, 0.07f, 1.2f), mStripe, false);
                Prim(PrimitiveType.Cube, "StripeLow", panel.transform, new Vector3(0, -0.35f, 0), new Vector3(1.01f, 0.03f, 1.2f), mStripe, false);
                var obs = go.AddComponent<NavMeshObstacle>();
                obs.shape = NavMeshObstacleShape.Box;
                obs.center = new Vector3(0, 1.3f, 0);
                obs.size = new Vector3(2.2f, 2.6f, 0.6f);
                obs.carving = true;
                obs.carveOnlyStationary = false;
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                var door = go.AddComponent<Door>();
                door.panels = new[] { panel.transform };
                door.openOffsets = new[] { new Vector3(1.95f, 0f, 0f) };
                door.obstacle = obs;
                door.audioSource = src;
                Save<Door>(go, "PF_Door");
            }
            // Player
            {
                var scrapPrefab = AssetDatabase.LoadAssetAtPath<MetalPiece>(PrefabDir + "/PF_Scrap.prefab");
                var go = new GameObject("PF_Player");
                go.tag = "Player";
                var cc = go.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0, 0.9f, 0);
                cc.stepOffset = 0.35f;
                var camGo = new GameObject("PlayerCamera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(go.transform, false);
                camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
                var cam = camGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.05f;
                cam.fieldOfView = 70f;
                camGo.AddComponent<AudioListener>();
                var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
                urp.renderPostProcessing = true;
                var pc = go.AddComponent<PlayerController>();
                pc.cameraPivot = camGo.transform;
                go.AddComponent<PlayerInventory>();
                go.AddComponent<PlayerInteractor>();
                var thrower = go.AddComponent<ScrapThrower>();
                thrower.scrapPrefab = scrapPrefab;
                Save<PlayerController>(go, "PF_Player");
            }
            // Robot (our wrapper around the Robot Sphere model; the model itself is never edited)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(RobotSource);
                var go = new GameObject("PF_Robot");
                go.tag = "Robot";
                go.layer = 8;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform);
                model.name = "Model";
                foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null && m.GetType().Name == "RobotFreeAnim").ToArray())
                {
                    try { Object.DestroyImmediate(mb); }
                    catch { mb.enabled = false; }
                }
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                var b = Bounds(model);
                float targetHeight = 1.3f;
                float k = targetHeight / Mathf.Max(0.01f, b.size.y);
                model.transform.localScale = model.transform.localScale * k;
                b = Bounds(model);
                model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                b = Bounds(model);
                log.AppendLine("robot model scale x" + k.ToString("0.000") + " -> bounds " + b.size);

                var agent = go.AddComponent<NavMeshAgent>();
                agent.radius = 0.45f;
                agent.height = 1.4f;
                agent.speed = 1.5f;
                agent.angularSpeed = 300f;
                agent.acceleration = 10f;
                agent.stoppingDistance = 0.3f;
                agent.autoBraking = true;

                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.6f;
                trigger.center = new Vector3(0, 0.65f, 0);

                var eyeGo = new GameObject("EyeLight");
                eyeGo.transform.SetParent(go.transform, false);
                eyeGo.transform.localPosition = new Vector3(0, b.max.y * 0.85f, 0.35f);
                var eye = eyeGo.AddComponent<Light>();
                eye.type = LightType.Point;
                eye.range = 3.5f;
                eye.intensity = 2.5f;
                eye.shadows = LightShadows.None;

                var iconGo = new GameObject("StateIcon");
                iconGo.transform.SetParent(go.transform, false);
                iconGo.transform.localPosition = new Vector3(0, b.max.y + 0.45f, 0);
                var tm = iconGo.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.font = font;
                tm.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                tm.fontSize = 96;
                tm.characterSize = 0.05f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.fontStyle = FontStyle.Bold;
                tm.text = "?";
                iconGo.SetActive(false);

                var motor = go.AddComponent<AudioSource>();
                motor.loop = true;
                motor.spatialBlend = 1f;
                motor.playOnAwake = true;
                motor.maxDistance = 15f;

                go.AddComponent<RobotBrain>();
                var vis = go.AddComponent<RobotStateVisuals>();
                vis.eyeLight = eye;
                vis.stateIcon = tm;
                vis.motorAudio = motor;
                vis.eyeRenderers = model.GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.name == "l_eye" || r.name == "r_eye" || r.name == "eyeDome1").ToArray();
                var anim = go.AddComponent<RobotAnimatorBridge>();
                anim.animator = model.GetComponentInChildren<Animator>();
                anim.model = model.transform;
                Save<RobotBrain>(go, "PF_Robot");
            }
            log.AppendLine("prefabs ok");
        }

        public const string SfxDir = Root + "/Audio/SFX";

        public static AudioClip Clip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/" + name + ".wav");
        }

        // Puts the generated sounds on our prefabs. Missing clips are simply skipped.
        static void AssignAudio(StringBuilder log)
        {
            int n = 0;
            Edit<MetalPiece>("PF_Scrap", p => { p.impactClip = Clip("sfx_scrap_impact"); n++; });
            Edit<PowerCell>("PF_PowerCell", p => { p.pickupClip = Clip("sfx_cell_pickup"); n++; });
            Edit<PressurePlate>("PF_PressurePlate", p => { p.clickClip = Clip("sfx_plate_click"); n++; });
            Edit<Door>("PF_Door", d => { d.openClip = Clip("sfx_door_slide"); if (d.audioSource != null) { d.audioSource.volume = 0.8f; d.audioSource.maxDistance = 20f; } n++; });
            Edit<RobotBrain>("PF_Robot", b =>
            {
                var vis = b.GetComponent<RobotStateVisuals>();
                if (vis != null && vis.motorAudio != null)
                {
                    vis.motorAudio.clip = Clip("sfx_robot_motor_loop");
                    vis.motorAudio.volume = 0.35f;
                    vis.motorAudio.minDistance = 1.5f;
                    vis.motorAudio.maxDistance = 14f;
                    vis.motorAudio.rolloffMode = AudioRolloffMode.Linear;
                    n++;
                }
            });
            Edit<PlayerController>("PF_Player", pc =>
            {
                var src = pc.GetComponent<AudioSource>();
                if (src == null) src = pc.gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = 0.35f;
                pc.footstepSource = src;
                pc.footstepClips = new[] { Clip("sfx_footstep_1"), Clip("sfx_footstep_2"), Clip("sfx_footstep_3") }
                    .Where(c => c != null).ToArray();
                // 19 Dec: metal grate steps (Room 4); the team's footstep pack below is not touched
                pc.grateClips = new[] { Clip("sfx_grate_step_1"), Clip("sfx_grate_step_2"), Clip("sfx_grate_step_3") }
                    .Where(c => c != null).ToArray();
                n++;
            });
            log.AppendLine("audio assigned on " + n + " prefabs");
            // the team's 17 Dec sound pack replaces the generated placeholders above (19 Dec: rebuilding must keep it)
            ApplySoundPack.ApplyPrefabs(log);
            AudioMixerRouting.RoutePrefabsQuiet(log);
        }

        static void Edit<T>(string prefabName, System.Action<T> change) where T : Component
        {
            string path = PrefabDir + "/" + prefabName + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var c = root.GetComponent<T>();
                if (c != null) change(c);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void CreateVolumeProfile(StringBuilder log)
        {
            string path = SettingsDir + "/VP_Lab.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.8f);
            bloom.threshold.Override(1.0f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.32f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.3f);
            color.saturation.Override(-8f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            log.AppendLine("volume profile " + path);
        }
    }
}

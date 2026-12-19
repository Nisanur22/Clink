// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
// Editor-only helper that lets the build agent drive the Editor through files.
// The agent drops a JSON command into <project>/AgentBridge/cmd/, this class runs it
// on the main thread and writes the answer to <project>/AgentBridge/out/<id>.json.
// It also keeps AgentBridge/status.json, console.log and compile.log up to date.
// Nothing here ships in a build (Editor-only assembly). Safe to delete after the project is done.
// AI-assisted: Claude (Anthropic), 2026-12-19 (security review): off unless enabled on this PC (BridgeSettings);
// 'invoke' only reaches public static methods of our own Clink.* types, 'menu' only Clink/ items, and paths
// must stay inside the project. Before, any static method of any loaded assembly could be called from a file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Clink.AgentBridge
{
    [Serializable]
    public class BridgeCommand
    {
        public string id;
        public string type;
        public string a;
        public string b;
        public string c;
    }

    [InitializeOnLoad]
    public static class AgentBridge
    {
        public static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AgentBridge"));
        static readonly string CmdDir = Path.Combine(Root, "cmd");
        static readonly string OutDir = Path.Combine(Root, "out");
        static readonly string StatusPath = Path.Combine(Root, "status.json");
        static readonly string ConsolePath = Path.Combine(Root, "console.log");
        static readonly string CompilePath = Path.Combine(Root, "compile.log");
        static readonly object logLock = new object();

        static double nextPoll;
        static double nextStatus;
        static int lastCompileErrors;
        static TestRunnerApi testApi;
        static TestCallbacks testCallbacks;

        static AgentBridge()
        {
            if (!BridgeSettings.Enabled) return; // off by default: see BridgeSettings
            Directory.CreateDirectory(CmdDir);
            Directory.CreateDirectory(OutDir);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.compilationStarted -= OnCompileStarted;
            CompilationPipeline.compilationStarted += OnCompileStarted;
            CompilationPipeline.assemblyCompilationFinished -= OnAssemblyCompiled;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            lastCompileErrors = SessionState.GetInt("AgentBridge.compileErrors", 0);

            testApi = ScriptableObject.CreateInstance<TestRunnerApi>();
            testCallbacks = new TestCallbacks();
            testApi.RegisterCallbacks(testCallbacks);

            AppendConsole("BRIDGE", "AgentBridge loaded (" + Application.unityVersion + ")");
            WriteStatus();
        }

        // ---------- logging ----------
        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log && message.StartsWith("[AgentBridge]")) return;
            string extra = (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                ? "\n    " + (stack ?? "").Replace("\n", "\n    ").TrimEnd()
                : "";
            AppendConsole(type.ToString().ToUpperInvariant(), message + extra);
        }

        static void AppendConsole(string kind, string text)
        {
            try
            {
                lock (logLock)
                {
                    var fi = new FileInfo(ConsolePath);
                    if (fi.Exists && fi.Length > 2_000_000) File.WriteAllText(ConsolePath, "(log rotated)\n");
                    File.AppendAllText(ConsolePath, DateTime.Now.ToString("HH:mm:ss") + " [" + kind + "] " + text + "\n");
                }
            }
            catch { }
        }

        static void OnCompileStarted(object ctx)
        {
            lastCompileErrors = 0;
            SessionState.SetInt("AgentBridge.compileErrors", 0);
            try { File.WriteAllText(CompilePath, DateTime.Now.ToString("HH:mm:ss") + " compilation started\n"); } catch { }
        }

        static void OnAssemblyCompiled(string assembly, CompilerMessage[] messages)
        {
            var sb = new StringBuilder();
            foreach (var m in messages)
            {
                if (m.type == CompilerMessageType.Error) lastCompileErrors++;
                if (m.type == CompilerMessageType.Error || m.type == CompilerMessageType.Warning)
                    sb.Append(m.type).Append(" ").Append(m.file).Append("(").Append(m.line).Append("): ").Append(m.message).Append("\n");
            }
            SessionState.SetInt("AgentBridge.compileErrors", lastCompileErrors);
            try { File.AppendAllText(CompilePath, "== " + Path.GetFileName(assembly) + "\n" + sb); } catch { }
        }

        // ---------- main loop ----------
        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now >= nextStatus)
            {
                nextStatus = now + 1.0;
                WriteStatus();
            }
            if (now < nextPoll) return;
            nextPoll = now + 0.3;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            string[] files;
            try { files = Directory.GetFiles(CmdDir, "*.json"); } catch { return; }
            if (files.Length == 0) return;
            Array.Sort(files, StringComparer.Ordinal);
            string file = files[0];
            BridgeCommand cmd;
            try
            {
                cmd = JsonUtility.FromJson<BridgeCommand>(File.ReadAllText(file));
                File.Delete(file);
            }
            catch (Exception e)
            {
                try { File.Delete(file); } catch { }
                WriteOut(Path.GetFileNameWithoutExtension(file), false, "", "bad command file: " + e.Message);
                return;
            }
            if (string.IsNullOrEmpty(cmd.id)) cmd.id = Path.GetFileNameWithoutExtension(file);
            Run(cmd);
        }

        static void Run(BridgeCommand cmd)
        {
            try
            {
                string result = Execute(cmd);
                if (result != null) WriteOut(cmd.id, true, result, "");
            }
            catch (TargetInvocationException tie)
            {
                var e = tie.InnerException ?? tie;
                WriteOut(cmd.id, false, "", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            catch (Exception e)
            {
                WriteOut(cmd.id, false, "", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }

        // Returns null when the answer is written later (async commands).
        static string Execute(BridgeCommand cmd)
        {
            switch (cmd.type)
            {
                case "ping":
                    return StatusJson();
                case "refresh":
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    return "refresh requested; watch status.json (compiling) and compile.log";
                case "import":
                    // force-import a file or a whole folder (the file watcher can miss edits made by other programs)
                    RequireAssetPath(cmd.a);
                    AssetDatabase.ImportAsset(cmd.a, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
                    CompilationPipeline.RequestScriptCompilation();
                    return "imported " + cmd.a + "; compilation requested";
                case "invoke":
                    return Invoke(cmd.a, cmd.b, cmd.c);
                case "menu":
                    if (cmd.a == null || !cmd.a.StartsWith("Clink/", StringComparison.Ordinal))
                        throw new ArgumentException("only Clink/ menu items can be run from the bridge");
                    return EditorApplication.ExecuteMenuItem(cmd.a) ? "ok" : "menu item not found: " + cmd.a;
                case "openScene":
                    RequireAssetPath(cmd.a);
                    EditorSceneManager.OpenScene(cmd.a, OpenSceneMode.Single);
                    return "opened " + cmd.a;
                case "saveScene":
                    EditorSceneManager.SaveOpenScenes();
                    return "saved";
                case "play":
                    EditorApplication.isPlaying = true;
                    return "entering play mode";
                case "stop":
                    EditorApplication.isPlaying = false;
                    return "leaving play mode";
                case "clearLog":
                    lock (logLock) { File.WriteAllText(ConsolePath, ""); }
                    return "cleared";
                case "shotGame":
                    {
                        string path = AbsPath(cmd.a);
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        ScreenCapture.CaptureScreenshot(path, 1);
                        return "game view capture requested: " + path + " (written at end of frame; needs play mode or visible Game view)";
                    }
                case "shotCam":
                    return ShotCam(cmd.a, cmd.b, cmd.c);
                case "tests":
                    RunTests(cmd.id, cmd.a, cmd.b);
                    return null;
                case "hierarchy":
                    return Hierarchy(cmd.a);
                case "prefabBounds":
                    return PrefabBounds(cmd.a);
                case "findAssets":
                    {
                        var guids = AssetDatabase.FindAssets(cmd.a ?? "", string.IsNullOrEmpty(cmd.b) ? null : new[] { cmd.b });
                        return string.Join("\n", guids.Select(AssetDatabase.GUIDToAssetPath).Distinct());
                    }
                default:
                    throw new ArgumentException("unknown command type: " + cmd.type);
            }
        }

        // ---------- commands ----------
        static string Invoke(string typeName, string method, string arg)
        {
            Type t = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(typeName, false);
                if (t != null) break;
            }
            if (t == null) throw new ArgumentException("type not found: " + typeName + " (did it compile?)");
            // only our own code: a Clink.* type in a Clink.* assembly (no System.IO, no Process.Start, ...)
            string asmName = t.Assembly.GetName().Name;
            if (t.FullName == null || !t.FullName.StartsWith("Clink.", StringComparison.Ordinal) || !asmName.StartsWith("Clink.", StringComparison.Ordinal))
                throw new ArgumentException("the bridge only invokes Clink.* types from Clink.* assemblies: " + typeName);
            var flags = BindingFlags.Public | BindingFlags.Static;
            MethodInfo mi = string.IsNullOrEmpty(arg)
                ? (t.GetMethod(method, flags, null, Type.EmptyTypes, null) ?? t.GetMethod(method, flags, null, new[] { typeof(string) }, null))
                : t.GetMethod(method, flags, null, new[] { typeof(string) }, null);
            if (mi == null) throw new ArgumentException("static method not found: " + typeName + "." + method);
            object r = mi.GetParameters().Length == 0 ? mi.Invoke(null, null) : mi.Invoke(null, new object[] { arg ?? "" });
            return r == null ? "ok" : r.ToString();
        }

        // a = output path (relative to project), b = "px,py,pz|lx,ly,lz|fov|ortho" , c = "w,h"
        static string ShotCam(string outPath, string view, string size)
        {
            string path = AbsPath(outPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var parts = (view ?? "0,20,0|0,0,0|60|0").Split('|');
            Vector3 pos = ParseV3(parts[0]);
            Vector3 look = parts.Length > 1 ? ParseV3(parts[1]) : Vector3.zero;
            float fov = parts.Length > 2 ? float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) : 60f;
            float ortho = parts.Length > 3 ? float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) : 0f;
            int w = 1280, h = 720;
            if (!string.IsNullOrEmpty(size))
            {
                var s = size.Split(',');
                w = int.Parse(s[0]); h = int.Parse(s[1]);
            }
            var go = new GameObject("AgentBridge_TempCamera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.transform.position = pos;
                var dir = look - pos;
                cam.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude < 1e-6f ? Vector3.forward : dir,
                    Mathf.Abs(Vector3.Dot(dir.normalized, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up);
                cam.fieldOfView = fov;
                if (ortho > 0f) { cam.orthographic = true; cam.orthographicSize = ortho; }
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 500f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                return "saved " + path;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        static string Hierarchy(string rootFilter)
        {
            var sb = new StringBuilder();
            var scene = SceneManager.GetActiveScene();
            sb.Append("scene: ").Append(scene.path).Append("\n");
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!string.IsNullOrEmpty(rootFilter) && root.name != rootFilter) continue;
                Dump(root.transform, 0, sb);
            }
            return sb.ToString();
        }

        static void Dump(Transform t, int depth, StringBuilder sb)
        {
            if (depth > 6) return;
            sb.Append(new string(' ', depth * 2)).Append(t.name);
            sb.Append(" @").Append(V(t.position));
            sb.Append(" rotY=").Append(t.eulerAngles.y.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
            if (t.localScale != Vector3.one) sb.Append(" scale=").Append(V(t.localScale));
            var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            if (src != null && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                sb.Append(" prefab=").Append(AssetDatabase.GetAssetPath(src));
            var comps = t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
            sb.Append(" [").Append(string.Join(",", comps)).Append("]");
            if (!t.gameObject.activeSelf) sb.Append(" (inactive)");
            sb.Append("\n");
            bool isPrefabRoot = PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
            if (isPrefabRoot && depth > 0) return; // do not expand prefab internals below the top level
            for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, sb);
        }

        static string PrefabBounds(string folder)
        {
            var sb = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var rends = root.GetComponentsInChildren<Renderer>();
                    var cols = root.GetComponentsInChildren<Collider>();
                    Bounds b = new Bounds(root.transform.position, Vector3.zero);
                    bool any = false;
                    foreach (var r in rends) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                    sb.Append(path).Append(" | center=").Append(V(b.center)).Append(" size=").Append(V(b.size))
                      .Append(" | renderers=").Append(rends.Length).Append(" colliders=").Append(cols.Length)
                      .Append(" children=").Append(root.transform.childCount).Append("\n");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return sb.ToString();
        }

        static void RunTests(string id, string mode, string filter)
        {
            SessionState.SetString("AgentBridge.testId", id);
            var tm = mode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode;
            var f = new Filter { testMode = tm };
            if (!string.IsNullOrEmpty(filter)) f.groupNames = new[] { filter };
            testApi.Execute(new ExecutionSettings(f));
            AppendConsole("BRIDGE", "tests started: " + tm + " id=" + id);
        }

        class TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                string id = SessionState.GetString("AgentBridge.testId", "tests_" + DateTime.Now.Ticks);
                var sb = new StringBuilder();
                sb.Append("passed=").Append(result.PassCount).Append(" failed=").Append(result.FailCount)
                  .Append(" skipped=").Append(result.SkipCount).Append(" inconclusive=").Append(result.InconclusiveCount)
                  .Append(" duration=").Append(result.Duration.ToString("0.0")).Append("s\n");
                Collect(result, sb);
                File.WriteAllText(Path.Combine(Root, "last_tests.txt"), sb.ToString());
                WriteOut(id, result.FailCount == 0, sb.ToString(), result.FailCount == 0 ? "" : "some tests failed");
            }

            static void Collect(ITestResultAdaptor r, StringBuilder sb)
            {
                if (!r.HasChildren)
                {
                    sb.Append(r.TestStatus).Append("  ").Append(r.Test.FullName);
                    if (r.TestStatus == TestStatus.Failed)
                        sb.Append("\n    ").Append((r.Message ?? "").Replace("\n", "\n    ")).Append("\n    ")
                          .Append((r.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains(".cs")) ?? "");
                    sb.Append("\n");
                    return;
                }
                foreach (var c in r.Children) Collect(c, sb);
            }
        }

        // ---------- helpers ----------
        static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // output files must stay inside the project folder (no absolute paths, no ../ escapes)
        static string AbsPath(string p)
        {
            if (string.IsNullOrEmpty(p)) p = "AgentBridge/shots/shot.png";
            if (Path.IsPathRooted(p)) throw new ArgumentException("use a path relative to the project: " + p);
            string full = Path.GetFullPath(Path.Combine(ProjectRoot, p));
            if (!full.StartsWith(ProjectRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("path leaves the project folder: " + p);
            return full;
        }

        static void RequireAssetPath(string p)
        {
            if (string.IsNullOrEmpty(p) || p.Contains("..") || !(p.StartsWith("Assets/", StringComparison.Ordinal) || p.StartsWith("Packages/", StringComparison.Ordinal)))
                throw new ArgumentException("expected a project asset path (Assets/... or Packages/...): " + p);
        }

        static Vector3 ParseV3(string s)
        {
            var c = s.Split(',');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return new Vector3(float.Parse(c[0], ci), float.Parse(c[1], ci), float.Parse(c[2], ci));
        }

        static string V(Vector3 v)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return "(" + v.x.ToString("0.###", ci) + "," + v.y.ToString("0.###", ci) + "," + v.z.ToString("0.###", ci) + ")";
        }

        static string StatusJson()
        {
            var sb = new StringBuilder("{");
            sb.Append("\"time\":\"").Append(DateTime.Now.ToString("HH:mm:ss")).Append("\",");
            sb.Append("\"unity\":\"").Append(Application.unityVersion).Append("\",");
            sb.Append("\"compiling\":").Append(EditorApplication.isCompiling ? "true" : "false").Append(",");
            sb.Append("\"updating\":").Append(EditorApplication.isUpdating ? "true" : "false").Append(",");
            sb.Append("\"playing\":").Append(EditorApplication.isPlaying ? "true" : "false").Append(",");
            sb.Append("\"compileErrors\":").Append(lastCompileErrors).Append(",");
            sb.Append("\"scene\":\"").Append(Esc(SceneManager.GetActiveScene().path)).Append("\"");
            sb.Append("}");
            return sb.ToString();
        }

        static void WriteStatus()
        {
            try { File.WriteAllText(StatusPath, StatusJson()); } catch { }
        }

        public static void WriteOut(string id, bool ok, string result, string error)
        {
            try
            {
                var json = "{\"id\":\"" + Esc(id) + "\",\"ok\":" + (ok ? "true" : "false") +
                           ",\"result\":\"" + Esc(result) + "\",\"error\":\"" + Esc(error) + "\"}";
                File.WriteAllText(Path.Combine(OutDir, id + ".json"), json);
            }
            catch (Exception e) { Debug.LogWarning("[AgentBridge] could not write output: " + e.Message); }
        }

        static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 16);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}

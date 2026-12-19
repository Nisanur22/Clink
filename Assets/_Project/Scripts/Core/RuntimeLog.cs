// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// A small log file for playtests. Warnings, errors and exceptions (also in a player build, where the Unity console
// is not visible) go to <persistentDataPath>/Logs/clink_log.txt with the time and scene, so a tester can send it.
// The same message repeating every frame is written once with a count. The file stops growing at 2 MB; nothing is
// ever deleted. Plain logs (Debug.Log) are not written.
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Clink.Core
{
    public static class RuntimeLog
    {
        public const long MaxBytes = 2_000_000;
        public static string FilePath { get; private set; }
        static readonly object gate = new object();
        static readonly LogCollapser collapser = new LogCollapser();
        static long written;
        static bool full;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "Logs");
                Directory.CreateDirectory(dir);
                FilePath = Path.Combine(dir, "clink_log.txt");
                written = File.Exists(FilePath) ? new FileInfo(FilePath).Length : 0;
                full = written >= MaxBytes;
                Append("\n=== session " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " · Clink " + Application.version +
                       " · Unity " + Application.unityVersion + " · " + SystemInfo.operatingSystem + " ===\n");
                Application.logMessageReceivedThreaded -= OnLog;
                Application.logMessageReceivedThreaded += OnLog;
            }
            catch (Exception)
            {
                // a log that cannot be written must never break the game
                FilePath = null;
            }
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || FilePath == null) return;
            string line;
            lock (gate) { line = collapser.Next(LogFormatter.Line(DateTime.Now, SafeScene(), type, message, stack)); }
            if (line != null) Append(line);
        }

        static string SafeScene()
        {
            try { return SceneManager.GetActiveScene().name; } catch { return "?"; } // not allowed off the main thread
        }

        static void Append(string text)
        {
            if (full || FilePath == null) return;
            lock (gate)
            {
                try
                {
                    if (written + text.Length > MaxBytes)
                    {
                        text = "(log limit of " + MaxBytes / 1_000_000 + " MB reached; later messages are not written)\n";
                        full = true;
                    }
                    File.AppendAllText(FilePath, text, Encoding.UTF8);
                    written += text.Length;
                }
                catch (Exception) { }
            }
        }
    }

    /// <summary>Formats one log entry. Pure, for tests.</summary>
    public static class LogFormatter
    {
        public static string Line(DateTime time, string scene, LogType type, string message, string stack)
        {
            var sb = new StringBuilder();
            sb.Append(time.ToString("HH:mm:ss")).Append(" [").Append(type.ToString().ToUpperInvariant()).Append("] (")
              .Append(string.IsNullOrEmpty(scene) ? "?" : scene).Append(") ").Append((message ?? "").TrimEnd()).Append('\n');
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !string.IsNullOrEmpty(stack))
                sb.Append("    ").Append(stack.TrimEnd().Replace("\n", "\n    ")).Append('\n');
            return sb.ToString();
        }
    }

    /// <summary>Writes a repeated line once and then "(repeated N times)". Pure, for tests.</summary>
    public class LogCollapser
    {
        string last;
        int repeats;

        /// <summary>Text to write for this line, or null when it only repeats the previous one.</summary>
        public string Next(string line)
        {
            string body = Body(line);
            if (last != null && body == Body(last)) { repeats++; return null; }
            string prefix = repeats > 0 ? "    (previous message repeated " + repeats + " more times)\n" : "";
            last = line;
            repeats = 0;
            return prefix + line;
        }

        public int PendingRepeats => repeats;

        // ignore the time stamp when comparing
        static string Body(string line) => line.Length > 9 ? line.Substring(9) : line;
    }
}

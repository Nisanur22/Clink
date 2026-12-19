// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Records training data for the robot hunch model (off unless a data-collection test switches it on).
// One row per search: the 12 model inputs when the robot reaches a noise, and where the player really was
// when the robot finished looking around there (the label). Written as CSV for Tools/hunch/train_hunch.py.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Clink.Robot
{
    public static class HunchRecorder
    {
        public static bool Enabled;
        public static int Rows => rows.Count;
        static readonly List<string> rows = new List<string>();

        public static string Header()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < HunchFeatures.InputSize; i++) sb.Append("f").Append(i).Append(',');
            sb.Append("label_x,label_z,room,seed");
            return sb.ToString();
        }

        public static void Add(float[] features, Vector3 noisePoint, Vector3 playerPos, int room, int seed)
        {
            if (!Enabled) return;
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            for (int i = 0; i < HunchFeatures.InputSize; i++) sb.Append(features[i].ToString("F4", c)).Append(',');
            sb.Append(((playerPos.x - noisePoint.x) / HunchFeatures.Scale).ToString("F4", c)).Append(',');
            sb.Append(((playerPos.z - noisePoint.z) / HunchFeatures.Scale).ToString("F4", c)).Append(',');
            sb.Append(room).Append(',').Append(seed);
            rows.Add(sb.ToString());
        }

        public static int CurrentSeed;

        /// <summary>Appends the rows to a CSV file (creates it with a header). Never deletes earlier data.</summary>
        public static void AppendTo(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool fresh = !File.Exists(path);
            using (var w = new StreamWriter(path, true))
            {
                if (fresh) w.WriteLine(Header());
                foreach (var r in rows) w.WriteLine(r);
            }
            rows.Clear();
        }

        public static void Clear() { rows.Clear(); }
    }
}

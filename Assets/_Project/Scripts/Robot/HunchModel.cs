// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Runs the robot hunch neural network (Resources/AI/robot_hunch.onnx, trained by us, see Tools/hunch/)
// with Unity Sentis (package com.unity.ai.inference) on the CPU, while the game is running.
// One request at a time, never blocking a frame: Schedule() then await ReadbackAndCloneAsync().
// Anything that goes wrong (no file, load error, bad answer) returns null and the robot uses HunchFeatures.Fallback.
using System;
using System.Diagnostics;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace Clink.Robot
{
    public static class HunchModel
    {
        public const string ResourcePath = "AI/robot_hunch";

        /// <summary>Tests and data recording can switch the model off (the robot then uses the fallback rule, or nothing).</summary>
        public static bool Enabled = true;
        /// <summary>Data recording turns hunches off completely so the robots behave like before.</summary>
        public static bool HunchesEnabled = true;

        // ---- measurements (requirement A7), shown in the F1 overlay and written to the log ----
        public static int Requests { get; private set; }
        public static int Answers { get; private set; }
        public static int Failures { get; private set; }
        public static double LastMs { get; private set; }
        public static double MaxMs { get; private set; }
        public static double TotalMs { get; private set; }
        public static double AverageMs => Answers > 0 ? TotalMs / Answers : 0.0;
        public static double LoadMs { get; private set; }
        public static long ModelBytes { get; private set; }
        public static long WorkerHeapBytes { get; private set; }
        public static bool Loaded => worker != null;
        public static bool LoadFailed { get; private set; }

        static Worker worker;
        static Tensor<float> input;
        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Dispose();
            Enabled = true; HunchesEnabled = true;
            Requests = Answers = Failures = 0;
            LastMs = MaxMs = TotalMs = LoadMs = 0;
            ModelBytes = WorkerHeapBytes = 0;
            LoadFailed = false;
            busy = false;
        }

        /// <summary>Loads the model once. Safe to call many times. Returns false if there is no usable model.</summary>
        public static bool EnsureLoaded()
        {
            if (worker != null) return true;
            if (LoadFailed) return false;
            try
            {
                var sw = Stopwatch.StartNew();
                long before = Profiler.GetMonoUsedSizeLong();
                var asset = Resources.Load<ModelAsset>(ResourcePath);
                if (asset == null) throw new Exception("model file Resources/" + ResourcePath + ".onnx is missing");
                ModelBytes = Profiler.GetRuntimeMemorySizeLong(asset);
                var model = ModelLoader.Load(asset);
                worker = new Worker(model, BackendType.CPU);
                input = new Tensor<float>(new TensorShape(1, HunchFeatures.InputSize));
                sw.Stop();
                LoadMs = sw.Elapsed.TotalMilliseconds;
                WorkerHeapBytes = Math.Max(0, Profiler.GetMonoUsedSizeLong() - before);
                Application.quitting -= Dispose;
                Application.quitting += Dispose;
                Debug.Log("[Hunch] model loaded in " + LoadMs.ToString("F1") + " ms, asset " + (ModelBytes / 1024f).ToString("F1") + " KB");
                return true;
            }
            catch (Exception e)
            {
                LoadFailed = true;
                Debug.LogWarning("[Hunch] model not available, robots use the simple rule instead: " + e.Message);
                Dispose();
                return false;
            }
        }

        /// <summary>
        /// Asks the network for a hunch. Calls back on the main thread with the 2 raw outputs, or null when there is no
        /// answer (model off/missing, busy too long, error). Never blocks the frame.
        /// </summary>
        public static async void Predict(float[] features, Action<float[]> done)
        {
            Requests++;
            if (!Enabled || !EnsureLoaded()) { done?.Invoke(null); return; }
            float[] result = null;
            try
            {
                float waited = 0f;
                while (busy && waited < 1f) { await Awaitable.NextFrameAsync(); waited += Time.unscaledDeltaTime; }
                if (busy || worker == null) { Failures++; done?.Invoke(null); return; }
                busy = true;
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < HunchFeatures.InputSize; i++) input[0, i] = features[i];
                worker.Schedule(input);
                var output = worker.PeekOutput() as Tensor<float>;
                using (var cpu = await output.ReadbackAndCloneAsync())
                {
                    sw.Stop();
                    if (cpu.shape.length >= HunchFeatures.OutputSize) result = new[] { cpu[0, 0], cpu[0, 1] };
                }
                LastMs = sw.Elapsed.TotalMilliseconds;
                TotalMs += LastMs;
                MaxMs = Math.Max(MaxMs, LastMs);
                Answers++;
            }
            catch (Exception e)
            {
                Failures++;
                Debug.LogWarning("[Hunch] inference failed, using the simple rule: " + e.Message);
                result = null;
            }
            finally
            {
                busy = false;
            }
            done?.Invoke(result);
        }

        /// <summary>
        /// For the measurement test only: runs the network and waits for the result on the spot (blocking), so the
        /// pure compute time can be told apart from the one-frame wait of the asynchronous path the game uses.
        /// </summary>
        public static double MeasureComputeMs(float[] features)
        {
            if (!EnsureLoaded() || busy) return -1;
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < HunchFeatures.InputSize; i++) input[0, i] = features[i];
            worker.Schedule(input);
            using (var cpu = (worker.PeekOutput() as Tensor<float>).ReadbackAndClone()) { }
            sw.Stop();
            return sw.Elapsed.TotalMilliseconds;
        }

        public static string Summary()
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "hunch model: {0}, {1} requests, {2} answers, {3} failures, avg {4:F2} ms, max {5:F2} ms, load {6:F1} ms, asset {7:F1} KB, managed heap +{8:F1} KB",
                Loaded ? "loaded" : (LoadFailed ? "missing" : "not loaded"), Requests, Answers, Failures, AverageMs, MaxMs, LoadMs,
                ModelBytes / 1024f, WorkerHeapBytes / 1024f);
        }

        public static void Dispose()
        {
            input?.Dispose(); input = null;
            worker?.Dispose(); worker = null;
        }
    }
}

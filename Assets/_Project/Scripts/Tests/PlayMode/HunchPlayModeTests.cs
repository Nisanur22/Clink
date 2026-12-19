// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Robot hunch (AI feature) in the real Scene_Game:
//  A1/A2 the model runs during play, triggered by the player's noise, and sends the robot somewhere new
//  A3    with the model switched off the game goes on (fallback rule), nothing freezes
//  A5    the call never holds up a frame; the robot shows "?.." while it waits
//  A7    response time and memory are measured and written to AgentBridge/shots/hunch_metrics.txt
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using Clink.Player;
using Clink.Robot;
using Clink.Sound;
using Clink.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Clink.Tests
{
    public class HunchPlayModeTests
    {
        static string ShotDir => Path.Combine(Directory.GetCurrentDirectory(), "AgentBridge", "shots");

        [UnitySetUp]
        public IEnumerator Load()
        {
            HunchModel.Enabled = true;
            HunchModel.HunchesEnabled = true;
            PlayerNoiseMemory.Clear();
            SceneManager.LoadScene("Scene_Game");
            yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            HunchModel.Enabled = true;
            HunchModel.HunchesEnabled = true;
            Time.timeScale = 1f;
            yield return FullRunThroughTest.FreshEmptyScene();
        }

        /// <summary>Room 1 robot alone; the player far away (so it is never caught); returns the robot.</summary>
        static RobotBrain Setup(out Vector3 noise, out Vector3 clue)
        {
            var robot = RobotBrain.All.First(r => r.name == "Robot_Room1");
            foreach (var r in RobotBrain.All.ToArray()) if (r != robot) r.gameObject.SetActive(false);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulatedInput = true;
            pc.Teleport(new Vector3(0f, 0.05f, 40f), Quaternion.identity); // Room 3, far from the Room 1 robot
            // a noise 4 m from the robot, and the player's (silent to robots) footsteps 4 m further on
            Vector3 r0 = robot.transform.position;
            NavMesh.SamplePosition(r0 + new Vector3(0f, 0f, 3.5f), out var a, 3f, NavMesh.AllAreas);
            noise = a.position;
            NavMesh.SamplePosition(noise + new Vector3(4f, 0f, 0f), out var b, 3f, NavMesh.AllAreas);
            clue = b.position;
            return robot;
        }

        static IEnumerator MakeClueThenLure(Vector3 noise, Vector3 clue)
        {
            // tiny radius: the robot cannot hear these steps, but they are the player's last known noises
            SoundEventBus.Emit(clue + new Vector3(-1.5f, 0f, 0f), 0.01f, SoundType.Footstep);
            yield return new WaitForSeconds(0.7f);
            SoundEventBus.Emit(clue, 0.01f, SoundType.Footstep);
            yield return new WaitForSeconds(0.2f);
            SoundEventBus.Emit(noise, 10f, SoundType.ScrapImpact);
        }

        static IEnumerator WaitFor(System.Func<bool> cond, float timeout, string what)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(cond(), "timed out waiting for: " + what);
        }

        [UnityTest]
        public IEnumerator RobotChecksTheModelsHunchAfterAnEmptySearch()
        {
            var robot = Setup(out var noise, out var clue);
            int answersBefore = HunchModel.Answers;
            float worstFrame = 0f;
            bool sawThinking = false;
            yield return MakeClueThenLure(noise, clue);
            yield return WaitFor(() => robot.State == RobotState.Investigate, 2f, "robot hears the scrap");
            var visuals = robot.GetComponent<RobotStateVisuals>();
            float t = 0f;
            while (robot.State == RobotState.Investigate && t < 12f)
            {
                if (robot.IsThinking) sawThinking = true;
                worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(HunchModel.Loaded, "the hunch model (Resources/AI/robot_hunch.onnx) is loaded");
            Assert.Greater(HunchModel.Answers, answersBefore, "the model answered during play (A1)");
            Assert.AreEqual(RobotState.Hunch, robot.State, "after the empty search the robot goes to its hunch (A2)");
            Assert.AreEqual(HunchSource.Model, robot.LastHunchSource, "the model's answer was accepted by the checks");
            Assert.IsTrue(visuals.HunchRing != null && visuals.HunchRing.gameObject.activeSelf, "purple ring shows the hunch spot");
            var hud = Object.FindAnyObjectByType<HUDController>();
            yield return null;
            StringAssert.Contains("hunch", hud.HunchLine);
            // look at it: camera above the hunch spot
            yield return Shot(robot.LastHunchPoint, "hunch_ring");
            yield return WaitFor(() => robot.State == RobotState.ReturnToPatrol || robot.State == RobotState.Patrol, 12f, "robot gives up and returns");
            yield return null;
            Assert.IsFalse(visuals.HunchRing.gameObject.activeSelf, "ring hidden again");
            Assert.Less(worstFrame, 0.25f, "no frozen frame while the model ran (A5)");
            WriteMetrics("play: hunch at " + Flat(robot.LastHunchPoint, noise).ToString("F1", CultureInfo.InvariantCulture) +
                         " m from the noise, clue was " + Flat(clue, noise).ToString("F1", CultureInfo.InvariantCulture) + " m away; saw thinking state: " + sawThinking +
                         "; worst frame " + (worstFrame * 1000f).ToString("F0", CultureInfo.InvariantCulture) + " ms");
        }

        [UnityTest]
        public IEnumerator WithoutTheModelTheGameGoesOnWithTheSimpleRule()
        {
            HunchModel.Enabled = false; // like a missing model file or a model error
            var robot = Setup(out var noise, out var clue);
            yield return MakeClueThenLure(noise, clue);
            yield return WaitFor(() => robot.State == RobotState.Investigate, 2f, "robot hears the scrap");
            yield return WaitFor(() => robot.State != RobotState.Investigate, 12f, "search ends");
            Assert.AreEqual(RobotState.Hunch, robot.State, "the fallback rule still gives a hunch");
            Assert.AreEqual(HunchSource.Fallback, robot.LastHunchSource);
            Assert.Less(Flat(robot.LastHunchPoint, clue), 2.1f, "fallback = the player's newest noise");
            yield return WaitFor(() => robot.State == RobotState.ReturnToPatrol || robot.State == RobotState.Patrol, 12f, "robot returns");
        }

        [UnityTest]
        public IEnumerator HunchesOffMeansTheOldBehaviour()
        {
            HunchModel.HunchesEnabled = false;
            var robot = Setup(out var noise, out var clue);
            yield return MakeClueThenLure(noise, clue);
            yield return WaitFor(() => robot.State == RobotState.Investigate, 2f, "robot hears the scrap");
            yield return WaitFor(() => robot.State != RobotState.Investigate, 12f, "search ends");
            Assert.AreEqual(RobotState.ReturnToPatrol, robot.State);
        }

        [UnityTest]
        public IEnumerator ModelResponseTimeAndMemory()
        {
            Assert.IsTrue(HunchModel.EnsureLoaded(), "model loads");
            var rng = new System.Random(7);
            int n = 200, answered = 0;
            double sum = 0, max = 0;
            var f = new float[HunchFeatures.InputSize];
            long gcBefore = System.GC.GetTotalMemory(false);
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < f.Length; k++) f[k] = (float)(rng.NextDouble() * 2 - 1);
                bool done = false;
                float[] ans = null;
                HunchModel.Predict(f, a => { ans = a; done = true; });
                while (!done) yield return null;
                if (ans != null && !float.IsNaN(ans[0])) { answered++; sum += HunchModel.LastMs; max = System.Math.Max(max, HunchModel.LastMs); }
            }
            long gcAfter = System.GC.GetTotalMemory(false);
            Assert.AreEqual(n, answered, "every call answered with numbers");
            double avg = sum / answered;
            // pure compute time (blocking call, measurement only)
            double csum = 0, cmax = 0;
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < f.Length; k++) f[k] = (float)(rng.NextDouble() * 2 - 1);
                double ms = HunchModel.MeasureComputeMs(f);
                csum += ms; cmax = System.Math.Max(cmax, ms);
            }
            double cavg = csum / n;
            Assert.Less(cavg, 2.0, "the network itself takes well under a frame");
            Assert.Less(avg, 100.0, "the asynchronous answer arrives within a few frames");
            WriteMetrics(string.Format(CultureInfo.InvariantCulture,
                "bench: {0} calls; answer time in game (async, until the next frame) avg {1:F2} ms, max {2:F2} ms; " +
                "network compute only avg {8:F3} ms, max {9:F3} ms; load {3:F1} ms; model asset {4:F1} KB; " +
                "managed heap at load +{5:F1} KB; managed heap over {0} calls {6:+0.0;-0.0} KB; total allocated by Unity {7:F1} MB",
                n, avg, max, HunchModel.LoadMs, HunchModel.ModelBytes / 1024f, HunchModel.WorkerHeapBytes / 1024f,
                (gcAfter - gcBefore) / 1024f, UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f), cavg, cmax));
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        static void WriteMetrics(string line)
        {
            Directory.CreateDirectory(ShotDir);
            File.AppendAllText(Path.Combine(ShotDir, "hunch_metrics.txt"), System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\n");
        }

        static IEnumerator Shot(Vector3 at, string name)
        {
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.Teleport(at + new Vector3(-3.5f, 0.05f, -3.5f), Quaternion.identity);
            pc.LookAt(at);
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(ShotDir);
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}

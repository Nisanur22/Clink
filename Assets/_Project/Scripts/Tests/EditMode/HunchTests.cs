// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// Robot hunch (AI feature): the plain C# parts. The model inputs, the checks on its answer (requirement A4),
// the fallback rule (A3) and the Hunch state of the robot FSM.
using System.Collections.Generic;
using Clink.Robot;
using Clink.Sound;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class HunchTests
    {
        static readonly Vector3 N = new Vector3(10f, 0f, 20f);

        [Test]
        public void FeaturesAreRelativeToTheNoiseAndNewestFirst()
        {
            var recent = new List<PlayerNoise> { new PlayerNoise(N + new Vector3(3f, 0f, 0f), 9f), new PlayerNoise(N + new Vector3(0f, 0f, -5f), 7f) };
            var f = new float[HunchFeatures.InputSize];
            HunchFeatures.Build(N, N + new Vector3(0f, 0f, 8f), false, recent, 10f, f);
            Assert.AreEqual(0.3f, f[0], 1e-5f); Assert.AreEqual(0f, f[1], 1e-5f); Assert.AreEqual(1f / 15f, f[2], 1e-5f);
            Assert.AreEqual(0f, f[3], 1e-5f); Assert.AreEqual(-0.5f, f[4], 1e-5f); Assert.AreEqual(3f / 15f, f[5], 1e-5f);
            // third noise missing
            Assert.AreEqual(0f, f[6]); Assert.AreEqual(0f, f[7]); Assert.AreEqual(1f, f[8]);
            Assert.AreEqual(0f, f[9], "a scrap lure, not the player");
            Assert.AreEqual(0f, f[10], 1e-5f); Assert.AreEqual(1f, f[11], 1e-5f);
        }

        [Test]
        public void OldOrFarNoisesAreIgnored()
        {
            var recent = new List<PlayerNoise> { new PlayerNoise(N + new Vector3(2f, 0f, 0f), 0f), new PlayerNoise(N + new Vector3(40f, 0f, 0f), 19f) };
            var f = new float[HunchFeatures.InputSize];
            HunchFeatures.Build(N, N, true, recent, 20f, f);
            for (int k = 0; k < 3; k++) Assert.AreEqual(1f, f[k * 3 + 2], "noise " + k + " counts as not heard");
            Assert.AreEqual(1f, f[9]);
        }

        [Test]
        public void CodeRefusesBadModelAnswers()
        {
            Assert.IsFalse(HunchFeatures.Check(N, float.NaN, 0f, out _, out var why1)); StringAssert.Contains("number", why1);
            Assert.IsFalse(HunchFeatures.Check(N, float.PositiveInfinity, 0f, out _, out _));
            Assert.IsFalse(HunchFeatures.Check(N, 2f, 0f, out _, out var why2), "20 m is too far"); StringAssert.Contains("far", why2);
            Assert.IsFalse(HunchFeatures.Check(N, 0.05f, 0f, out _, out _), "0.5 m is not worth walking to");
            Assert.IsTrue(HunchFeatures.Check(N, 0.4f, -0.3f, out var p, out _));
            Assert.AreEqual(N + new Vector3(4f, 0f, -3f), p);
        }

        [Test]
        public void FallbackGoesToTheNewestRecentPlayerNoise()
        {
            var recent = new List<PlayerNoise> { new PlayerNoise(N + new Vector3(0.5f, 0f, 0f), 9.5f), new PlayerNoise(N + new Vector3(5f, 0f, 1f), 9f) };
            Assert.IsTrue(HunchFeatures.Fallback(N, recent, 10f, out var p), "the 0.5 m one is too close, the next one is used");
            Assert.AreEqual(N.x + 5f, p.x, 1e-4f);
            Assert.IsFalse(HunchFeatures.Fallback(N, recent, 30f, out _), "nothing in the last 6 s: no hunch");
        }

        [Test]
        public void PlayerNoiseMemoryKeepsOnlyPlayerSounds()
        {
            PlayerNoiseMemory.Clear();
            PlayerNoiseMemory.Record(new SoundEvent(Vector3.one, 10f, SoundType.ScrapImpact, 1f));
            PlayerNoiseMemory.Record(new SoundEvent(Vector3.one, 4f, SoundType.Footstep, 2f));
            PlayerNoiseMemory.Record(new SoundEvent(Vector3.zero, 4f, SoundType.Footstep, 2.2f)); // same step burst: replaces
            PlayerNoiseMemory.Record(new SoundEvent(Vector3.right, 8f, SoundType.Lever, 3f));
            Assert.AreEqual(2, PlayerNoiseMemory.Recent.Count);
            Assert.AreEqual(Vector3.right, PlayerNoiseMemory.Recent[0].position);
            Assert.AreEqual(Vector3.zero, PlayerNoiseMemory.Recent[1].position);
            PlayerNoiseMemory.Clear();
        }

        // ---- Hunch state in the robot FSM ----

        static RobotStateMachine M() => new RobotStateMachine { reactionDelay = 0.5f, searchWait = 3.5f, stuckTimeout = 3f, hunchWait = 2f };

        static RobotStateMachine Searching(out int started)
        {
            var m = M();
            int s = 0;
            m.SearchStarted += () => s++;
            m.HearSound(new SoundEvent(N, 10f, SoundType.ScrapImpact, 0f), 0f);
            m.Tick(0.5f, 0.1f, false, true);
            m.Tick(1.0f, 0.1f, true, true); // arrived: search starts
            started = s;
            return m;
        }

        [Test]
        public void EmptySearchWithAHunchGoesToTheHunchThenReturns()
        {
            var m = Searching(out int started);
            Assert.AreEqual(1, started, "SearchStarted fires once on arrival");
            var spot = N + new Vector3(4f, 0f, 0f);
            Assert.IsTrue(m.OfferHunch(spot));
            m.Tick(4.6f, 0.1f, true, true);
            Assert.AreEqual(RobotState.Hunch, m.State);
            Assert.AreEqual(spot, m.InvestigateTarget);
            m.Tick(4.7f, 0.1f, false, true);
            m.Tick(5.5f, 0.1f, true, true);  // reached the hunch spot
            m.Tick(7.4f, 0.1f, true, true);
            Assert.AreEqual(RobotState.Hunch, m.State, "still looking around (2 s)");
            m.Tick(7.6f, 0.1f, true, true);
            Assert.AreEqual(RobotState.ReturnToPatrol, m.State, "only one hunch per noise");
        }

        [Test]
        public void WithoutAHunchTheRobotReturnsAsBefore()
        {
            var m = Searching(out _);
            m.Tick(4.6f, 0.1f, true, true);
            Assert.AreEqual(RobotState.ReturnToPatrol, m.State);
        }

        [Test]
        public void ANewNoiseCancelsTheHunch()
        {
            var m = Searching(out _);
            m.OfferHunch(N + new Vector3(4f, 0f, 0f));
            m.HearSound(new SoundEvent(new Vector3(0f, 0f, 0f), 10f, SoundType.ScrapImpact, 2f), 2f);
            m.Tick(2.5f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Investigate, m.State);
            Assert.IsFalse(m.HasHunch);
            Assert.AreEqual(Vector3.zero, m.InvestigateTarget);
        }

        [Test]
        public void HunchIsOnlyAcceptedWhileInvestigating()
        {
            var m = M();
            Assert.IsFalse(m.OfferHunch(N), "patrolling robots ignore hunches");
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk.
using Clink.Robot;
using Clink.Sound;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class RobotStateMachineTests
    {
        RobotStateMachine M() => new RobotStateMachine { reactionDelay = 0.5f, searchWait = 3.5f, stuckTimeout = 3f };
        static SoundEvent S(Vector3 p, float r, float t) => new SoundEvent(p, r, SoundType.ScrapImpact, t);

        [Test]
        public void StartsInPatrol() { Assert.AreEqual(RobotState.Patrol, M().State); }

        [Test]
        public void HearingWaitsForReactionDelay()
        {
            var m = M();
            m.HearSound(S(Vector3.one, 10, 0), 0f);
            m.Tick(0.4f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Patrol, m.State, "should still be patrolling before 0.5 s");
            m.Tick(0.5f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Investigate, m.State);
            Assert.AreEqual(Vector3.one, m.InvestigateTarget);
        }

        [Test]
        public void LoudestSoundWinsWhenSeveralArriveTogether()
        {
            var m = M();
            m.HearSound(new SoundEvent(new Vector3(1, 0, 0), 3, SoundType.Footstep, 0f), 0f);
            m.HearSound(new SoundEvent(new Vector3(5, 0, 0), 10, SoundType.ScrapImpact, 0.1f), 0.1f);
            m.HearSound(new SoundEvent(new Vector3(9, 0, 0), 4, SoundType.CellPickup, 0.2f), 0.2f);
            m.Tick(0.6f, 0.1f, false, true);
            Assert.AreEqual(new Vector3(5, 0, 0), m.InvestigateTarget);
        }

        [Test]
        public void EqualLoudnessPicksMostRecent()
        {
            var m = M();
            m.HearSound(S(new Vector3(1, 0, 0), 10, 0f), 0f);
            m.HearSound(S(new Vector3(2, 0, 0), 10, 0.2f), 0.2f);
            m.Tick(0.6f, 0.1f, false, true);
            Assert.AreEqual(new Vector3(2, 0, 0), m.InvestigateTarget);
        }

        [Test]
        public void NewSoundWhileInvestigatingRetargets()
        {
            var m = M();
            m.HearSound(S(new Vector3(1, 0, 0), 10, 0f), 0f);
            m.Tick(0.5f, 0.1f, false, true);
            m.HearSound(S(new Vector3(7, 0, 0), 10, 1f), 1f);
            m.Tick(1.5f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Investigate, m.State);
            Assert.AreEqual(new Vector3(7, 0, 0), m.InvestigateTarget);
        }

        [Test]
        public void SearchWaitThenReturnThenPatrol()
        {
            var m = M();
            m.HearSound(S(Vector3.zero, 10, 0f), 0f);
            m.Tick(0.5f, 0.1f, false, true);
            m.Tick(2f, 0.1f, true, true);
            Assert.IsTrue(m.IsSearching);
            m.Tick(5.4f, 0.1f, true, true);
            Assert.AreEqual(RobotState.Investigate, m.State, "3.5 s search not over yet");
            m.Tick(5.6f, 0.1f, true, true);
            Assert.AreEqual(RobotState.ReturnToPatrol, m.State);
            m.Tick(6f, 0.1f, true, true);
            Assert.AreEqual(RobotState.Patrol, m.State);
        }

        [Test]
        public void StuckForThreeSecondsReturnsToPatrol()
        {
            var m = M();
            m.HearSound(S(Vector3.zero, 10, 0f), 0f);
            m.Tick(0.5f, 0.1f, false, true);
            float t = 0.5f;
            for (int i = 0; i < 29; i++) { t += 0.1f; m.Tick(t, 0.1f, false, false); }
            Assert.AreEqual(RobotState.Investigate, m.State);
            for (int i = 0; i < 3; i++) { t += 0.1f; m.Tick(t, 0.1f, false, false); }
            Assert.AreEqual(RobotState.ReturnToPatrol, m.State);
        }

        [Test]
        public void NewSoundDuringReturnGoesBackToInvestigate()
        {
            var m = M();
            m.HearSound(S(Vector3.zero, 10, 0f), 0f);
            m.Tick(0.5f, 0.1f, true, true);
            m.Tick(0.6f, 0.1f, true, true);
            m.Tick(4.2f, 0.1f, true, true);
            Assert.AreEqual(RobotState.ReturnToPatrol, m.State);
            m.HearSound(S(Vector3.one, 10, 5f), 5f);
            m.Tick(5.5f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Investigate, m.State);
        }

        [Test]
        public void TouchingPlayerCapturesFromAnyState()
        {
            var m = M();
            m.TouchPlayer();
            Assert.AreEqual(RobotState.Capture, m.State);
            m.HearSound(S(Vector3.one, 10, 1f), 1f);
            m.Tick(3f, 0.1f, false, true);
            Assert.AreEqual(RobotState.Capture, m.State, "capture ignores sounds until reset");
            m.Reset();
            Assert.AreEqual(RobotState.Patrol, m.State);
        }

        [Test]
        public void StateChangedEventFires()
        {
            var m = M();
            RobotState seen = RobotState.Patrol;
            m.StateChanged += (a, b) => seen = b;
            m.TouchPlayer();
            Assert.AreEqual(RobotState.Capture, seen);
        }
    }
}

// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Berk, Özge.
using Clink.Core;
using Clink.Player;
using Clink.Sound;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class SoundAndTuningTests
    {
        [Test]
        public void CanHearInsideRadiusOnly()
        {
            var e = new SoundEvent(Vector3.zero, 10f, SoundType.ScrapImpact, 0f);
            Assert.IsTrue(SoundMath.CanHear(new Vector3(8, 0, 0), e));
            Assert.IsTrue(SoundMath.CanHear(new Vector3(10, 0, 0), e));
            Assert.IsFalse(SoundMath.CanHear(new Vector3(12, 0, 0), e));
        }

        [Test]
        public void ZeroRadiusIsNeverHeard()
        {
            var e = new SoundEvent(Vector3.zero, 0f, SoundType.Footstep, 0f);
            Assert.IsFalse(SoundMath.CanHear(Vector3.zero, e));
        }

        [Test]
        public void BusDoesNotEmitSilentSounds()
        {
            int count = 0;
            System.Action<SoundEvent> h = _ => count++;
            SoundEventBus.OnSound += h;
            SoundEventBus.Emit(Vector3.zero, 0f, SoundType.Footstep);
            SoundEventBus.Emit(Vector3.zero, 3f, SoundType.Footstep);
            SoundEventBus.OnSound -= h;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void TuningAssetMatchesGdd()
        {
            var t = Resources.Load<GameTuning>("SO_GameTuning");
            Assert.IsNotNull(t, "Assets/_Project/Resources/SO_GameTuning.asset is missing");
            Assert.AreEqual(3.5f, t.walkSpeed);
            Assert.AreEqual(1.5f, t.sneakSpeed);
            Assert.AreEqual(3, t.maxScrapsCarried);
            Assert.AreEqual(12f, t.throwMaxRange);
            Assert.AreEqual(0.5f, t.throwCooldown);
            Assert.AreEqual(3f, t.walkingRadius);
            Assert.AreEqual(0f, t.sneakingRadius);
            Assert.AreEqual(10f, t.scrapImpactRadius);
            Assert.AreEqual(4f, t.cellPickupRadius);
            Assert.AreEqual(6f, t.plateClickRadius);
            Assert.AreEqual(1.5f, t.patrolSpeed);
            Assert.AreEqual(3.0f, t.investigateSpeed);
            Assert.AreEqual(0.5f, t.reactionDelay);
            Assert.AreEqual(3.5f, t.searchWait);
            Assert.AreEqual(0.2f, t.plateTriggerDelay);
            Assert.AreEqual(8f, t.doorStaysOpen);
            Assert.AreEqual(1f, t.doorOpenTime);
        }

        [Test]
        public void RobotIsAlwaysSlowerThanWalkingPlayer()
        {
            var t = GameTuning.Get();
            Assert.Less(t.investigateSpeed, t.walkSpeed);
            Assert.Less(t.patrolSpeed, t.walkSpeed);
        }

        [TestCase(4f)]
        [TestCase(12f)]
        public void ThrowSpeedLandsAtRange(float range)
        {
            float v = ThrowMath.SpeedForRange(range, -9.81f);
            float landed = ThrowMath.RangeFor(v, 45f, -9.81f);
            Assert.AreEqual(range, landed, 1f);
        }
    }
}

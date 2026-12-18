// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Berk.
// Small rules behind the bigger lab: grate radii, the grate box, and how many cells the exit needs.
using Clink.Core;
using Clink.Sound;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class ExpansionTests
    {
        [Test]
        public void GrateIsLouderThanTheFloorEvenWhenSneaking()
        {
            var go = new GameObject("Grate");
            try
            {
                var f = go.AddComponent<NoisyFloor>();
                var t = ScriptableObject.CreateInstance<GameTuning>();
                Assert.Greater(f.RadiusFor(false), t.walkingRadius, "walking on a grate carries further");
                Assert.Greater(f.RadiusFor(true), t.sneakingRadius, "sneaking on a grate is not silent");
                Assert.Less(f.RadiusFor(true), f.RadiusFor(false), "sneaking is still quieter than walking");
                Object.DestroyImmediate(t);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void GrateBoxContainsFeetOnItOnly()
        {
            var go = new GameObject("Grate");
            try
            {
                go.transform.position = new Vector3(0f, 0f, 64f);
                var f = go.AddComponent<NoisyFloor>();
                f.size = new Vector3(6f, 1.5f, 10f);
                Assert.IsTrue(f.Contains(new Vector3(2.9f, 0.3f, 60f)));
                Assert.IsFalse(f.Contains(new Vector3(3.1f, 0.3f, 60f)));
                Assert.IsFalse(f.Contains(new Vector3(0f, 0.3f, 69.2f)));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void CellsNeededComesFromTheLevel()
        {
            Assert.AreEqual(GameManager.DefaultCellsNeeded, GameManager.CellsNeeded, "no level loaded: default");
            Assert.AreEqual(3, GameManager.DefaultCellsNeeded);
        }
    }
}

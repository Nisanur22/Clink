// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.
// The playtest log file: line format, repeat collapsing, and the tuning fallback warning.
using System;
using Clink.Core;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class RuntimeLogTests
    {
        [Test]
        public void ErrorsCarryTimeSceneAndStack()
        {
            var line = LogFormatter.Line(new DateTime(2026, 12, 19, 13, 5, 9), "Scene_Game", LogType.Exception, "NullReferenceException: x ", "A.B()\nC.D()");
            StringAssert.StartsWith("13:05:09 [EXCEPTION] (Scene_Game) NullReferenceException: x\n", line);
            StringAssert.Contains("    A.B()\n    C.D()", line);
        }

        [Test]
        public void WarningsHaveNoStack()
        {
            var line = LogFormatter.Line(DateTime.Now, "", LogType.Warning, "careful", "A.B()");
            StringAssert.Contains("[WARNING] (?) careful", line);
            StringAssert.DoesNotContain("A.B()", line);
        }

        [Test]
        public void SameMessageEveryFrameIsWrittenOnceWithACount()
        {
            var c = new LogCollapser();
            Assert.IsNotNull(c.Next("13:00:01 [WARNING] (S) spam\n"));
            Assert.IsNull(c.Next("13:00:02 [WARNING] (S) spam\n"), "only the time differs: collapsed");
            Assert.IsNull(c.Next("13:00:03 [WARNING] (S) spam\n"));
            string next = c.Next("13:00:04 [ERROR] (S) other\n");
            StringAssert.StartsWith("    (previous message repeated 2 more times)\n", next);
            StringAssert.EndsWith("[ERROR] (S) other\n", next);
        }

        [Test]
        public void MissingTuningAssetFallsBackToDefaultsWithAWarning()
        {
            GameTuning.ResetCacheForTests();
            GameTuning.ResourceNameForTests = "SO_DoesNotExist";
            try
            {
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("SO_DoesNotExist"));
                var t = GameTuning.Get();
                Assert.IsNotNull(t);
                Assert.Greater(t.walkingRadius, 0f, "defaults are usable");
            }
            finally
            {
                GameTuning.ResourceNameForTests = null;
                GameTuning.ResetCacheForTests();
            }
        }
    }
}

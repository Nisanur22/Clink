// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Özge Ceren.
using Clink.Core;
using Clink.UI;
using NUnit.Framework;
using UnityEngine;

namespace Clink.Tests
{
    public class SettingsTests
    {
        [Test]
        public void SliderValuesBecomeMixerDecibels()
        {
            Assert.AreEqual(0f, GameSettings.ToDecibels(1f), 0.001f);
            Assert.AreEqual(-80f, GameSettings.ToDecibels(0f), 0.001f);
            Assert.AreEqual(-6.02f, GameSettings.ToDecibels(0.5f), 0.01f);
            Assert.AreEqual(-20f, GameSettings.ToDecibels(0.1f), 0.01f);
        }

        [Test]
        public void MouseSensitivityStaysInRange()
        {
            float old = GameSettings.MouseSensitivity;
            try
            {
                GameSettings.MouseSensitivity = 10f;
                Assert.AreEqual(2.5f, GameSettings.MouseSensitivity, 0.001f);
                GameSettings.MouseSensitivity = 0f;
                Assert.AreEqual(0.25f, GameSettings.MouseSensitivity, 0.001f);
            }
            finally { GameSettings.MouseSensitivity = old; }
        }

        [Test]
        public void BestTimeKeepsTheFastestEscape()
        {
            bool had = PlayerPrefs.HasKey(EndScreen.BestTimeKey);
            float saved = PlayerPrefs.GetFloat(EndScreen.BestTimeKey, -1f);
            try
            {
                PlayerPrefs.DeleteKey(EndScreen.BestTimeKey);
                StringAssert.StartsWith("First escape", EndScreen.BestTimeLine(200f));
                StringAssert.StartsWith("Best time: 3:20.0", EndScreen.BestTimeLine(250f));
                StringAssert.StartsWith("New best time", EndScreen.BestTimeLine(150f));
                Assert.AreEqual(150f, PlayerPrefs.GetFloat(EndScreen.BestTimeKey), 0.001f);
            }
            finally
            {
                if (had) PlayerPrefs.SetFloat(EndScreen.BestTimeKey, saved); else PlayerPrefs.DeleteKey(EndScreen.BestTimeKey);
            }
        }
    }
}

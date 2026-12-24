// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (look), Özge Ceren (audio).
// AI-assisted: Claude (Anthropic), 2026-12-25 (sound while a slider moves). Reviewed by: Özge Ceren.
// The Settings page, shared by the main menu and the pause menu: four volume sliders, mouse sensitivity and
// invert mouse Y. Changes apply at once and are saved when the page closes.
using System;
using Clink.Core;
using Clink.Sound;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace Clink.UI
{
    public class SettingsPanel
    {
        public GameObject Root { get; private set; }
        public Selectable First { get; private set; }
        public bool IsOpen => Root != null && Root.activeSelf;

        Button invertRow;
        AudioSource sliderSource;
        float nextSliderSound;
        const float SliderSoundGap = 0.17f; // the clip lasts 0.19 s, so a longer drag sounds continuous

        /// <summary>Builds the page (hidden). It sits in the same place as the main menu's info pages.</summary>
        public static SettingsPanel Build(Transform canvas, Action onBack)
        {
            var p = new SettingsPanel();
            var panel = UIFactory.Panel(canvas, "Settings", Palette.Steel.A(0.95f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            panel.pivot = new Vector2(0f, 1f);
            panel.offsetMin = new Vector2(760f, 90f);
            panel.offsetMax = new Vector2(760f + 1060f, -120f);
            var edge = UIFactory.Panel(panel, "Edge", Palette.Hazard, new Vector2(0f, 0f), new Vector2(0f, 1f));
            edge.sizeDelta = new Vector2(4f, 0f);
            edge.pivot = new Vector2(0f, 0.5f);
            UIFactory.Text(panel, "Heading", "Settings", 50, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(52f, -36f), new Vector2(960f, 66f), true);

            var col = UIFactory.Column(panel, "Rows", new Vector2(52f, -120f), 900f);
            var master = UIFactory.SliderRow(col, "Master volume", 0f, 1f, GameSettings.Master, v => { GameSettings.Master = v; p.PlaySlider(AudioGroups.Ui); }, Percent);
            var music = UIFactory.SliderRow(col, "Music", 0f, 1f, GameSettings.Music, v => { GameSettings.Music = v; p.PlaySlider(AudioGroups.Music); }, Percent);
            var fx = UIFactory.SliderRow(col, "Sound effects", 0f, 1f, GameSettings.Effects, v => { GameSettings.Effects = v; p.PlaySlider(AudioGroups.Ui); }, Percent);
            var amb = UIFactory.SliderRow(col, "Ambience", 0f, 1f, GameSettings.Ambience, v => { GameSettings.Ambience = v; p.PlaySlider(AudioGroups.Ambience); }, Percent);
            var mouse = UIFactory.SliderRow(col, "Mouse sensitivity", 0.25f, 2.5f, GameSettings.MouseSensitivity,
                v => { GameSettings.MouseSensitivity = v; p.PlaySlider(AudioGroups.Ui); }, v => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x");
            p.invertRow = UIFactory.MenuItem(col, InvertLabel(), () =>
            {
                GameSettings.InvertY = !GameSettings.InvertY;
                p.invertRow.GetComponentInChildren<Text>().text = InvertLabel();
            }, 30);
            var back = UIFactory.MenuItem(col, "Back", () => { GameSettings.Save(); onBack?.Invoke(); }, 30);
            UIFactory.LinkVertical(master, music, fx, amb, mouse, p.invertRow, back);

            p.Root = panel.gameObject;
            p.sliderSource = p.Root.AddComponent<AudioSource>();
            p.sliderSource.playOnAwake = false;
            p.sliderSource.spatialBlend = 0f;
            p.sliderSource.ignoreListenerPause = true; // the pause menu pauses every other sound
            p.sliderSource.outputAudioMixerGroup = AudioGroups.Ui;
            p.First = master;
            p.Root.SetActive(false);
            return p;
        }

        /// <summary>
        /// Plays through the mixer group the slider controls, so the sound itself gets louder or quieter with it.
        /// </summary>
        void PlaySlider(AudioMixerGroup group)
        {
            var groups = AudioGroups.Get();
            if (groups == null || groups.sliderClip == null || Time.unscaledTime < nextSliderSound) return;
            nextSliderSound = Time.unscaledTime + SliderSoundGap;
            sliderSource.outputAudioMixerGroup = group;
            sliderSource.PlayOneShot(groups.sliderClip, groups.sliderVolume);
        }

        public void Open()
        {
            Root.SetActive(true);
            UIFactory.Select(First);
        }

        public void Close()
        {
            GameSettings.Save();
            Root.SetActive(false);
        }

        static string Percent(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }
        static string InvertLabel() { return "Invert mouse Y: " + (GameSettings.InvertY ? "On" : "Off"); }
    }
}

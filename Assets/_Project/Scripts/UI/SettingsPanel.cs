// AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (look), Özge Ceren (audio).
// The Settings page, shared by the main menu and the pause menu: four volume sliders, mouse sensitivity and
// invert mouse Y. Changes apply at once and are saved when the page closes.
using System;
using Clink.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Clink.UI
{
    public class SettingsPanel
    {
        public GameObject Root { get; private set; }
        public Selectable First { get; private set; }
        public bool IsOpen => Root != null && Root.activeSelf;

        Button invertRow;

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
            var master = UIFactory.SliderRow(col, "Master volume", 0f, 1f, GameSettings.Master, v => GameSettings.Master = v, Percent);
            var music = UIFactory.SliderRow(col, "Music", 0f, 1f, GameSettings.Music, v => GameSettings.Music = v, Percent);
            var fx = UIFactory.SliderRow(col, "Sound effects", 0f, 1f, GameSettings.Effects, v => GameSettings.Effects = v, Percent);
            var amb = UIFactory.SliderRow(col, "Ambience", 0f, 1f, GameSettings.Ambience, v => GameSettings.Ambience = v, Percent);
            var mouse = UIFactory.SliderRow(col, "Mouse sensitivity", 0.25f, 2.5f, GameSettings.MouseSensitivity,
                v => GameSettings.MouseSensitivity = v, v => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x");
            p.invertRow = UIFactory.MenuItem(col, InvertLabel(), () =>
            {
                GameSettings.InvertY = !GameSettings.InvertY;
                p.invertRow.GetComponentInChildren<Text>().text = InvertLabel();
            }, 30);
            var back = UIFactory.MenuItem(col, "Back", () => { GameSettings.Save(); onBack?.Invoke(); }, 30);
            UIFactory.LinkVertical(master, music, fx, amb, mouse, p.invertRow, back);

            p.Root = panel.gameObject;
            p.First = master;
            p.Root.SetActive(false);
            return p;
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

// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// AI-assisted: Claude (Anthropic), 2026-12-19 (best time, saved in PlayerPrefs). Reviewed by: Nisanur.
using System.Globalization;
using Clink.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Clink.UI
{
    public class EndScreen : MonoBehaviour
    {
        GameObject root;
        Text timeText, bestText;
        // 19 Dec: new key for the five-room lab, so a best time from the short three-room level is not compared
        public const string BestTimeKey = "clink.bestTime.fiveRooms";
        public string BestLine => bestText != null ? bestText.text : "";
        Button again;

        void Awake()
        {
            var canvas = UIFactory.Canvas("EndScreen", 60).transform;
            canvas.SetParent(transform, false);
            root = UIFactory.Panel(canvas, "Bg", Palette.Steel.A(0.9f), Vector2.zero, Vector2.one).gameObject;
            UIFactory.Text(root.transform, "Title", "You got out.", 120, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(112f, -230f), new Vector2(1400f, 150f), true);
            timeText = UIFactory.Text(root.transform, "Time", "", 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(120f, -390f), new Vector2(1400f, 60f));
            timeText.color = Palette.Hazard;
            bestText = UIFactory.Text(root.transform, "Best", "", 30, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(120f, -450f), new Vector2(1400f, 50f));
            bestText.color = Palette.Muted;
            var col = UIFactory.Column(root.transform, "Rows", new Vector2(110f, -540f), 640f);
            again = UIFactory.MenuItem(col, "Play again", () => GameManager.Instance?.ReloadLevel());
            var menu = UIFactory.MenuItem(col, "Main menu", () => GameManager.Instance?.GoToMainMenu());
            UIFactory.LinkVertical(again, menu);
            root.SetActive(false);
        }

        void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnWin += Show;
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnWin -= Show;
        }

        public bool IsShown => root != null && root.activeSelf;

        static string Clock(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            return m + ":" + (t - m * 60f).ToString("00.0", CultureInfo.InvariantCulture); // same on every PC, also Turkish Windows
        }

        /// <summary>Compares with the saved best escape time and stores the new one if it is faster.</summary>
        public static string BestTimeLine(float t)
        {
            float best = PlayerPrefs.GetFloat(BestTimeKey, -1f);
            if (best < 0f || t < best)
            {
                PlayerPrefs.SetFloat(BestTimeKey, t);
                PlayerPrefs.Save();
                return best < 0f ? "First escape. Your time is saved as the best." : "New best time! (before: " + Clock(best) + ")";
            }
            return "Best time: " + Clock(best);
        }

        void Show()
        {
            float t = GameManager.Instance.ElapsedTime;
            int caught = GameManager.Instance.Captures;
            timeText.text = "Escaped in " + Clock(t) + ", " +
                (caught == 0 ? "without being caught once." : "caught " + caught + (caught == 1 ? " time." : " times."));
            bestText.text = BestTimeLine(t);
            root.SetActive(true);
            UIFactory.Select(again);
        }
    }
}

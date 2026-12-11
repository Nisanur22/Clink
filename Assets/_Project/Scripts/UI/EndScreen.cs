// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
using Clink.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Clink.UI
{
    public class EndScreen : MonoBehaviour
    {
        GameObject root;
        Text timeText;
        Button again;

        void Awake()
        {
            var canvas = UIFactory.Canvas("EndScreen", 60).transform;
            canvas.SetParent(transform, false);
            root = UIFactory.Panel(canvas, "Bg", Palette.Steel.A(0.9f), Vector2.zero, Vector2.one).gameObject;
            UIFactory.Text(root.transform, "Title", "You got out.", 120, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(112f, -230f), new Vector2(1400f, 150f), true);
            timeText = UIFactory.Text(root.transform, "Time", "", 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(120f, -390f), new Vector2(1400f, 60f));
            timeText.color = Palette.Hazard;
            var col = UIFactory.Column(root.transform, "Rows", new Vector2(110f, -510f), 640f);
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

        void Show()
        {
            float t = GameManager.Instance.ElapsedTime;
            int m = Mathf.FloorToInt(t / 60f);
            float s = t - m * 60f;
            int caught = GameManager.Instance.Captures;
            timeText.text = "Escaped in " + m + ":" + s.ToString("00.0") + ", " +
                (caught == 0 ? "without being caught once." : "caught " + caught + (caught == 1 ? " time." : " times."));
            root.SetActive(true);
            UIFactory.Select(again);
        }
    }
}

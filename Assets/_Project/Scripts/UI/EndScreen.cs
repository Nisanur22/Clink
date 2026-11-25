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

        void Awake()
        {
            var canvas = UIFactory.Canvas("EndScreen", 60).transform;
            canvas.SetParent(transform, false);
            root = UIFactory.Panel(canvas, "Bg", new Color(0.02f, 0.04f, 0.05f, 0.88f), Vector2.zero, Vector2.one).gameObject;
            UIFactory.Text(root.transform, "Title", "You escaped!", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1200, 140));
            timeText = UIFactory.Text(root.transform, "Time", "", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1200, 80));
            UIFactory.Button(root.transform, "Play again", new Vector2(0, -20), () => GameManager.Instance?.ReloadLevel());
            UIFactory.Button(root.transform, "Main menu", new Vector2(0, -110), () => GameManager.Instance?.GoToMainMenu());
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
            timeText.text = "Time  " + m + ":" + s.ToString("00.0") + "     Captures  " + GameManager.Instance.Captures;
            root.SetActive(true);
        }
    }
}

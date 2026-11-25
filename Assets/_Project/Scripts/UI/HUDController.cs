// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// HUD from the GDD: Cells x/3, Scraps x/3, interaction prompt, capture flash.
using Clink.Core;
using Clink.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Clink.UI
{
    public class HUDController : MonoBehaviour
    {
        public PlayerInventory inventory;
        public PlayerInteractor interactor;

        public string CellsText => cellsText != null ? cellsText.text : "";
        public string ScrapsText => scrapsText != null ? scrapsText.text : "";
        public string PromptText => promptText != null ? promptText.text : "";

        Text cellsText, scrapsText, promptText, caughtText;
        Image flash;
        RectTransform crosshair;
        float flashUntil;

        void Awake()
        {
            if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            var canvas = UIFactory.Canvas("HUD", 10).transform;
            canvas.SetParent(transform, false);
            cellsText = UIFactory.Text(canvas, "Cells", "", 40, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 60));
            scrapsText = UIFactory.Text(canvas, "Scraps", "", 40, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(400, 60));
            promptText = UIFactory.Text(canvas, "Prompt", "", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 60));
            crosshair = UIFactory.Panel(canvas, "Crosshair", new Color(1, 1, 1, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            crosshair.sizeDelta = new Vector2(6, 6);
            flash = UIFactory.Panel(canvas, "CaptureFlash", new Color(0.8f, 0.05f, 0.02f, 0f), Vector2.zero, Vector2.one).GetComponent<Image>();
            flash.raycastTarget = false;
            caughtText = UIFactory.Text(canvas, "Caught", "", 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1200, 100));
        }

        void OnEnable()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnCaught += OnCaught;
        }

        void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCaught -= OnCaught;
                GameManager.Instance.OnCaught += OnCaught;
            }
        }

        void OnDisable()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnCaught -= OnCaught;
        }

        void OnCaught()
        {
            flashUntil = Time.unscaledTime + 1.0f;
        }

        void Update()
        {
            int cells = inventory != null ? inventory.Cells : 0;
            int inserted = GameManager.Instance != null ? GameManager.Instance.CellsInserted : 0;
            cellsText.text = "Cells " + (cells + inserted) + "/" + GameManager.CellsNeeded;
            scrapsText.text = "Scraps: " + (inventory != null ? inventory.Scraps : 0) + "/" + (inventory != null ? inventory.MaxScraps : 3);
            promptText.text = interactor != null ? interactor.CurrentPrompt : "";

            float a = Mathf.Clamp01((flashUntil - Time.unscaledTime) / 1.0f);
            flash.color = new Color(0.8f, 0.05f, 0.02f, a * 0.45f);
            caughtText.text = a > 0f ? "The Listener caught you!" : "";
            bool hide = GameManager.Instance != null && GameManager.Instance.HasWon;
            cellsText.enabled = scrapsText.enabled = promptText.enabled = !hide;
            crosshair.gameObject.SetActive(!hide);
        }
    }
}

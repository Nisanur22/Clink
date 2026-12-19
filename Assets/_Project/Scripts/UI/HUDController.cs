// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// HUD from the GDD: Cells x/3, Scraps x/3, interaction prompt, capture flash.
// AI-assisted: Claude (Anthropic), 2026-12-19 (noise indicator: walking is heard, sneaking is silent). Reviewed by: Nisanur.
// AI-assisted: Claude (Anthropic), 2026-12-19 (five rooms: room title card, vault countdown, grate warning). Reviewed by: Nisanur.
// AI-assisted: Claude (Anthropic), 2026-12-19 (performance: counters are only re-formatted when they change). Reviewed by: Nisanur.
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch line: tells the player a robot is checking a hunch). Reviewed by: Bünyamin.
using Clink.Core;
using Clink.Player;
using Clink.Puzzle;
using Clink.Robot;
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
        public string ObjectiveLine => objectiveText != null ? objectiveText.text : "";
        public string NoiseLine => noiseText != null ? noiseText.text : "";
        public string RoomTitle => roomTitle != null ? roomTitle.text : "";
        public string VaultLine => vaultText != null ? vaultText.text : "";

        /// <summary>Room names shown when the player reaches a new room.</summary>
        public static readonly string[] RoomNames = { "", "Supply Room", "Test Chamber", "Archive Hall", "Server Hall", "Reactor Control" };

        Text cellsText, scrapsText, promptText, caughtText, objectiveText, controlsText, noiseText;
        PlayerController player;
        Door closet2, closet3, vault;
        NoiseLever lever;
        Text roomTitle, vaultText, hunchText;
        public string HunchLine => hunchText != null ? hunchText.text : "";
        int shownRoom;
        int shownCells = -1, shownNeeded = -1, shownScraps = -1, shownMaxScraps = -1;
        float roomShownAt = -99f;
        Image controlsBar;
        float objectiveChangedAt;
        const float ControlsHintSeconds = 20f;
        const string ControlsLine =
            "<color=#FFC23A>WASD</color> walk      <color=#FFC23A>Shift</color> sneak silently      <color=#FFC23A>E</color> pick up / use      " +
            "<color=#FFC23A>Left mouse</color> throw scrap      <color=#FFC23A>R</color> restart room      <color=#FFC23A>Esc</color> pause";
        Image flash;
        RectTransform crosshair;
        float flashUntil;

        void Awake()
        {
            if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            player = FindAnyObjectByType<PlayerController>();
            var canvas = UIFactory.Canvas("HUD", 10).transform;
            canvas.SetParent(transform, false);
            cellsText = UIFactory.Text(canvas, "Cells", "", 40, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 60));
            scrapsText = UIFactory.Text(canvas, "Scraps", "", 40, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(400, 60));
            promptText = UIFactory.Text(canvas, "Prompt", "", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 60));
            crosshair = UIFactory.Panel(canvas, "Crosshair", new Color(1, 1, 1, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            crosshair.sizeDelta = new Vector2(6, 6);
            flash = UIFactory.Panel(canvas, "CaptureFlash", new Color(0.8f, 0.05f, 0.02f, 0f), Vector2.zero, Vector2.one).GetComponent<Image>();
            flash.raycastTarget = false;
            caughtText = UIFactory.Text(canvas, "Caught", "", 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1200, 100), true);
            objectiveText = UIFactory.Text(canvas, "Objective", "", 30, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -90), new Vector2(1100, 50));
            controlsBar = UIFactory.Panel(canvas, "ControlsBar", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 0f), new Vector2(1f, 0f)).GetComponent<Image>();
            controlsBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            controlsBar.rectTransform.sizeDelta = new Vector2(0f, 64f);
            controlsBar.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            controlsBar.raycastTarget = false;
            controlsText = UIFactory.Text(canvas, "Controls", ControlsLine,
                28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(1800, 40));
            // just above the crosshair area's bottom: tells the player whether the robots can hear them right now
            noiseText = UIFactory.Text(canvas, "Noise", "", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 104), new Vector2(900, 40), true);
            // "Room 4/5 – Server Hall" fades in at the top when a new room is reached
            roomTitle = UIFactory.Text(canvas, "RoomTitle", "", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1200, 70), true);
            vaultText = UIFactory.Text(canvas, "VaultTimer", "", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(900, 60), true);
            // purple line while a robot is about to check / is checking its hunch (robot hunch AI feature)
            hunchText = UIFactory.Text(canvas, "HunchLine", "", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(1400, 50), true);
            lever = FindAnyObjectByType<NoiseLever>();
            foreach (var d in FindObjectsByType<Door>())
            {
                if (d.name == "Door_Room2") closet2 = d;
                if (d.name == "Door_Room3") closet3 = d;
                if (d.name == "Door_Vault") vault = d;
            }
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
            // build the counter strings only when a number changes (this ran every frame and made garbage)
            int needed = GameManager.CellsNeeded;
            if (cells + inserted != shownCells || needed != shownNeeded)
            {
                shownCells = cells + inserted; shownNeeded = needed;
                cellsText.text = "Cells " + shownCells + "/" + shownNeeded;
            }
            int scraps = inventory != null ? inventory.Scraps : 0, maxScraps = inventory != null ? inventory.MaxScraps : 3;
            if (scraps != shownScraps || maxScraps != shownMaxScraps)
            {
                shownScraps = scraps; shownMaxScraps = maxScraps;
                scrapsText.text = "Scraps: " + scraps + "/" + maxScraps;
            }
            promptText.text = interactor != null ? interactor.CurrentPrompt : "";

            float a = Mathf.Clamp01((flashUntil - Time.unscaledTime) / 1.0f);
            flash.color = new Color(0.8f, 0.05f, 0.02f, a * 0.45f);
            caughtText.text = a > 0f ? "The Listener caught you!" : "";

            int room = CheckpointManager.Instance != null ? CheckpointManager.Instance.CurrentRoom : 1;
            Door closet = room == 2 ? closet2 : room == 3 ? closet3 : room == 5 ? vault : null;
            string obj = ObjectiveText.For(room, cells + inserted, inserted, inventory != null ? inventory.Scraps : 0, closet != null && closet.IsOpen, GameManager.CellsNeeded);
            UpdateRoomTitle(room);
            UpdateVault();
            if (obj != objectiveText.text) { objectiveText.text = obj; objectiveChangedAt = Time.unscaledTime; }
            // a new objective pulses yellow for a moment so the player notices it
            float pulse = Mathf.Clamp01(1f - (Time.unscaledTime - objectiveChangedAt) / 2f);
            objectiveText.color = Color.Lerp(new Color(0.85f, 0.9f, 1f, 0.9f), new Color(1f, 0.85f, 0.2f, 1f), pulse);
            float since = Time.timeSinceLevelLoad;
            float hintAlpha = Mathf.Clamp01((ControlsHintSeconds - since) / 3f);
            controlsText.color = new Color(1f, 1f, 1f, hintAlpha);
            // rich-text colour tags ignore the Text alpha, so the key names get the fade written into their tag
            string keyAlpha = ((int)(255 * hintAlpha)).ToString("X2");
            if (hintAlpha > 0f || controlsText.text.Length > 0)
                controlsText.text = hintAlpha > 0f ? ControlsLine.Replace("#FFC23A>", "#FFC23A" + keyAlpha + ">") : "";
            controlsBar.color = new Color(0f, 0f, 0f, 0.55f * hintAlpha);
            bool hide = GameManager.Instance != null && GameManager.Instance.HasWon;
            UpdateNoise(hide);
            UpdateHunch(hide);
            cellsText.enabled = scrapsText.enabled = promptText.enabled = objectiveText.enabled = controlsText.enabled = controlsBar.enabled = !hide;
            crosshair.gameObject.SetActive(!hide);
        }

        void UpdateRoomTitle(int room)
        {
            if (room != shownRoom)
            {
                shownRoom = room;
                roomShownAt = Time.unscaledTime;
                int total = CheckpointManager.Instance != null ? Mathf.Max(room, CheckpointManager.Instance.RoomCount) : room;
                string name = room >= 0 && room < RoomNames.Length ? RoomNames[room] : "";
                roomTitle.text = "Room " + room + "/" + total + (name.Length > 0 ? "  –  " + name : "");
            }
            // in for 0.4 s, hold, out by 3.5 s
            float t = Time.unscaledTime - roomShownAt;
            float a = t < 0.4f ? t / 0.4f : Mathf.Clamp01((3.5f - t) / 1f);
            roomTitle.color = Palette.Hazard.A(a);
        }

        void UpdateVault()
        {
            if (lever == null || !lever.TimerRunning || (GameManager.Instance != null && GameManager.Instance.HasWon)) { vaultText.text = ""; return; }
            int s = Mathf.CeilToInt(lever.SecondsLeft);
            vaultText.text = "Vault closes in " + s + " s";
            vaultText.color = s <= 4 ? Palette.Hazard.A(Mathf.Sin(Time.unscaledTime * 12f) > 0f ? 1f : 0.45f) : Palette.Hazard.A(0.9f);
        }

        void UpdateHunch(bool hide)
        {
            RobotBrain who = null;
            bool checking = false;
            if (!hide)
            {
                foreach (var r in RobotBrain.All)
                {
                    if (r == null) continue;
                    if (r.State == RobotState.Hunch) { who = r; checking = true; break; }
                    if (r.State == RobotState.Investigate && r.Machine.HasHunch) who = r;
                }
            }
            if (who == null) { if (hunchText.text.Length > 0) hunchText.text = ""; return; }
            string line = checking ? "A robot is checking its hunch: stay out of the purple ring"
                                   : "A robot has a hunch where you went: see the purple ring";
            if (hunchText.text != line) hunchText.text = line;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f);
            hunchText.color = new Color(0.82f, 0.5f, 1f, pulse);
        }

        void UpdateNoise(bool hide)
        {
            if (hide || player == null || !player.IsMoving || !player.controlsEnabled) { noiseText.text = ""; return; }
            if (player.OnGrate)
            {
                // the metal grate gives the player away even when sneaking
                float b = Mathf.Exp(-(Time.time - player.LastNoiseTime) * 4f);
                noiseText.text = player.IsSneaking ? "Metal grate: even sneaking is heard here" : "Metal grate: every step clangs";
                noiseText.color = Palette.Hazard.A(0.55f + 0.45f * b);
                return;
            }
            if (player.IsSneaking)
            {
                noiseText.text = "Sneaking: silent";
                noiseText.color = Palette.Listener.A(0.85f);
                return;
            }
            // bright on every footstep, then fades: the beat of the player's own noise
            float beat = Mathf.Exp(-(Time.time - player.LastNoiseTime) * 4f);
            noiseText.text = "Walking: robots nearby can hear you";
            noiseText.color = Palette.Hazard.A(0.45f + 0.55f * beat);
        }
    }
}

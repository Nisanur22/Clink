// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
// AI-assisted: Claude (Anthropic), 2026-12-17 (sound credits, UI mixer group). Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (Settings page, menu music with fade-out). Reviewed by: Özge Ceren.
// AI-assisted: Claude (Anthropic), 2026-12-19 (robot hunch in How to play and Credits). Reviewed by: Bünyamin.
// Main menu scene. A still of our own lab is the background; a dark steel column on the left holds the title and
// the menu rows. Selecting a row plays a small "clink" and sends a sound ring out of the title, the way the robots
// hear the world. Mouse and keyboard (arrows / W S, Enter, Esc) both work.
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Clink.UI
{
    public class MainMenu : MonoBehaviour
    {
        public string gameScene = "Scene_Game";
        [Tooltip("Short sound when a row gets selected.")]
        public AudioClip selectClip;
        [Tooltip("Sound when a row is pressed.")]
        public AudioClip confirmClip;
        [Tooltip("Looping menu music (Music mixer group). Fades out when the game starts.")]
        public AudioClip musicClip;
        [Range(0f, 1f)] public float musicVolume = 0.45f;
        public float musicFadeTime = 0.8f;

        public const string Credits =
            "<b>Clink</b> is made by the Clinkers team:\n" +
            "Bünyamin Aslan, Yusuf Berk Şahan, Özge Ceren Tekatlı, Nisanur Yılmaz\n\n" +
            "<color=#9AA8B4>Art</color>\n" +
            "Laboratory_Pack and \"Robot Sphere\" by Razgrizzz Demon, from the Unity Asset Store (Standard EULA)\n\n" +
            "<color=#9AA8B4>Sound</color>\n" +
            "Pixabay (see README), own recording by Özge Ceren Tekatlı, our own script\n\n" +
            "<color=#9AA8B4>Font</color>\n" +
            "Chakra Petch by Cadson Demak, SIL Open Font License\n\n" +
            "<color=#9AA8B4>AI in the game</color>\n" +
            "Robot hunch: our own small neural network, trained for Clink on recorded play data (scikit-learn), run in the game with Unity Sentis\n\n" +
            "<color=#9AA8B4>AI use</color>\n" +
            "Built with help from Claude (Anthropic). Every prompt is in our prompt log.";

        public const string HowToPlay =
            "You are Clink, a small maintenance robot locked in the lab. Find the five power cells " +
            "and put them in the exit panel to get out.\n\n" +
            "The guard robots are blind. They hunt by <color=#74E0F5>sound</color>.\n\n" +
            "<color=#FFC23A>WASD</color>  walk. Every step can be heard.\n" +
            "<color=#FFC23A>Shift</color>  sneak. Slow, but silent.\n" +
            "<color=#FFC23A>E</color>  pick up scrap, take a cell, use the exit panel.\n" +
            "<color=#FFC23A>Left mouse</color>  throw scrap. The robot runs to the noise.\n" +
            "Two cells are in locked closets: throw scrap onto the glowing plate so a robot stands on it, then run.\n" +
            "<color=#74E0F5>Metal grates</color> clang even when you sneak. The <color=#74E0F5>vault lever</color> is loud too.\n" +
            "A robot that finds nothing gets a <color=#C77DFF>hunch</color>: a neural network guesses where you went. Keep out of the purple ring.\n" +
            "Caught? You start the room again.  <color=#FFC23A>R</color> restarts the room, <color=#FFC23A>Esc</color> pauses.";

        GameObject menuRoot, howRoot, creditsRoot;
        SettingsPanel settings;
        AudioSource musicSource;
        public AudioSource MusicSource => musicSource;
        Button firstMenuItem, howBack, creditsBack;
        SoundRingUI rings;
        AudioSource audioSource;
        bool loading;

        void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.outputAudioMixerGroup = Clink.Sound.AudioGroups.Ui;
            if (musicClip != null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = musicClip;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
                musicSource.volume = musicVolume;
                musicSource.outputAudioMixerGroup = Clink.Sound.AudioGroups.Music;
                musicSource.Play();
            }

            var canvas = UIFactory.Canvas("MainMenu", 0).transform;
            canvas.SetParent(transform, false);
            BuildBackground(canvas);

            // the sound rings sit behind the text, centred on the "C" of the title
            var ringHolder = new GameObject("TitleRings", typeof(RectTransform));
            ringHolder.transform.SetParent(canvas, false);
            var rh = ringHolder.GetComponent<RectTransform>();
            rh.anchorMin = rh.anchorMax = new Vector2(0f, 1f);
            rh.anchoredPosition = new Vector2(190f, -250f);
            rings = ringHolder.AddComponent<SoundRingUI>();

            var title = UIFactory.Text(canvas, "Title", "CLINK", 210, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(112f, -110f), new Vector2(1000f, 240f), true);
            title.color = Palette.Paper;
            var tag = UIFactory.Text(canvas, "Tagline", "Every sound is a choice.", 36, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(124f, -360f), new Vector2(900f, 50f));
            tag.color = Palette.Hazard;
            var foot = UIFactory.Text(canvas, "Footer", "A Clinkers game, 2026", 22, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(124f, 48f), new Vector2(1200f, 30f));
            foot.color = Palette.Muted;

            // main rows
            menuRoot = Layer(canvas, "Menu");
            var col = UIFactory.Column(menuRoot.transform, "Rows", new Vector2(110f, -470f), 640f);
            firstMenuItem = UIFactory.MenuItem(col, "Start game", () => Confirm(StartGame));
            var how = UIFactory.MenuItem(col, "How to play", () => Confirm(() => Show(howRoot, howBack)));
            var set = UIFactory.MenuItem(col, "Settings", () => Confirm(OpenSettings));
            var cred = UIFactory.MenuItem(col, "Credits", () => Confirm(() => Show(creditsRoot, creditsBack)));
            var quit = UIFactory.MenuItem(col, "Quit", () => Confirm(Quit));
            UIFactory.LinkVertical(firstMenuItem, how, set, cred, quit);

            howRoot = InfoPage(canvas, "How to play", HowToPlay, out howBack);
            creditsRoot = InfoPage(canvas, "Credits", Credits, out creditsBack);
            settings = SettingsPanel.Build(canvas, () => Confirm(CloseInfo));

            MenuItemFx.Selected += OnRowSelected;
        }

        void Start() { Show(menuRoot, firstMenuItem, silent: true); }

        void OnDestroy() { MenuItemFx.Selected -= OnRowSelected; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && (howRoot.activeSelf || creditsRoot.activeSelf || settings.IsOpen)) CloseInfo();
        }

        void BuildBackground(Transform canvas)
        {
            var bgTex = Resources.Load<Texture2D>("UI/menu_bg");
            var bg = new GameObject("Background", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            bg.transform.SetParent(canvas, false);
            var ri = bg.GetComponent<RawImage>();
            ri.raycastTarget = false;
            if (bgTex != null)
            {
                ri.texture = bgTex;
                var fit = bg.GetComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = (float)bgTex.width / bgTex.height;
            }
            else ri.color = Palette.Steel;
            // steel column on the left fading into the picture; a light veil over the rest
            UIFactory.Gradient(canvas, "Column", Palette.Steel.A(0.97f), Palette.Steel.A(0f), new Vector2(0f, 0f), new Vector2(0.72f, 1f));
            var veil = UIFactory.Panel(canvas, "Veil", Palette.Steel.A(0.25f), Vector2.zero, Vector2.one);
            veil.SetAsFirstSibling();
            bg.transform.SetAsFirstSibling();
        }

        GameObject Layer(Transform canvas, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go;
        }

        // Info pages open in a panel to the right of the menu, over the lab picture; the menu stays visible.
        GameObject InfoPage(Transform canvas, string heading, string body, out Button back)
        {
            // stretches with the screen height: top 120 px, bottom 90 px; Back sits at the panel's bottom edge
            var panel = UIFactory.Panel(canvas, heading, Palette.Steel.A(0.93f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            panel.pivot = new Vector2(0f, 1f);
            panel.offsetMin = new Vector2(760f, 90f);
            panel.offsetMax = new Vector2(760f + 1060f, -120f);
            var edge = UIFactory.Panel(panel, "Edge", Palette.Hazard, new Vector2(0f, 0f), new Vector2(0f, 1f));
            edge.sizeDelta = new Vector2(4f, 0f);
            edge.pivot = new Vector2(0f, 0.5f);
            var h = UIFactory.Text(panel, "Heading", heading, 50, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(52f, -36f), new Vector2(960f, 66f), true);
            h.color = Palette.Paper;
            var t = UIFactory.Text(panel, "Body", body, 26, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(52f, -118f), new Vector2(960f, 560f));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.lineSpacing = 1.08f;
            t.color = Palette.Paper.A(0.92f);
            var col = UIFactory.Column(panel, "Rows", new Vector2(40f, 0f), 400f);
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0f, 0f);
            col.anchoredPosition = new Vector2(40f, 92f); // rows hang down from the column top
            back = UIFactory.MenuItem(col, "Back", () => Confirm(CloseInfo), 34);
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        Button openedFrom;

        void Show(GameObject page, Button select, bool silent = false)
        {
            if (page != menuRoot) openedFrom = EventSystemSelected();
            howRoot.SetActive(page == howRoot);
            creditsRoot.SetActive(page == creditsRoot);
            if (settings != null && settings.IsOpen) settings.Close();
            muteNextSelect = silent;
            UIFactory.Select(select);
        }

        void CloseInfo() { Show(menuRoot, openedFrom != null ? openedFrom : firstMenuItem); }

        void OpenSettings()
        {
            openedFrom = EventSystemSelected();
            howRoot.SetActive(false);
            creditsRoot.SetActive(false);
            muteNextSelect = true;
            settings.Open();
        }

        static Button EventSystemSelected()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            return es != null && es.currentSelectedGameObject != null ? es.currentSelectedGameObject.GetComponent<Button>() : null;
        }

        bool muteNextSelect;

        void OnRowSelected(MenuItemFx row)
        {
            if (muteNextSelect) { muteNextSelect = false; return; }
            rings.Pulse(1f);
            if (selectClip != null) audioSource.PlayOneShot(selectClip, 0.35f);
        }

        void Confirm(System.Action action)
        {
            if (loading) return;
            if (confirmClip != null) audioSource.PlayOneShot(confirmClip, 0.6f);
            rings.Pulse(1.4f);
            action();
        }

        void StartGame()
        {
            loading = true;
            StartCoroutine(FadeOutAndLoad());
        }

        IEnumerator FadeOutAndLoad()
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                float start = musicSource.volume;
                for (float t = 0f; t < musicFadeTime; t += Time.unscaledDeltaTime)
                {
                    musicSource.volume = Mathf.Lerp(start, 0f, t / musicFadeTime);
                    yield return null;
                }
                musicSource.Stop();
            }
            SceneManager.LoadScene(gameScene);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

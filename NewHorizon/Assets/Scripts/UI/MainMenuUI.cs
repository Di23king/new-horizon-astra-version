using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NewHorizon.Core;

namespace NewHorizon.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject modeSelectPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Home Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Mode Selection")]
        [SerializeField] private Button creativeButton;
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Button modeBackButton;
        [SerializeField] private Text modeDescriptionText;

        [Header("Settings Controls")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Button settingsBackButton;

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            EnsureRuntimeUI();
        }

        private void EnsureRuntimeUI()
        {
            if (homePanel != null && modeSelectPanel != null && settingsPanel != null) return;

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                var cGo = new GameObject("MainMenuCanvas");
                canvas = cGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = cGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                cGo.AddComponent<GraphicRaycaster>();
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            homePanel = MakePanel(canvas.transform, "HomePanel", new Vector2(460f, 440f), new Color(0.05f, 0.10f, 0.16f, 0.86f));
            MakeLabel(homePanel.transform, "Title", "NEW HORIZON", 42, FontStyle.Bold, new Vector2(0f, 145f), new Vector2(400f, 60f), new Color(0.92f, 0.97f, 1f), font);
            MakeLabel(homePanel.transform, "Subtitle", "OCEAN SURVIVAL", 15, FontStyle.Normal, new Vector2(0f, 102f), new Vector2(360f, 28f), new Color(0.58f, 0.80f, 0.92f), font);
            playButton = MakeButton(homePanel.transform, "PlayButton", "NEW VOYAGE", new Vector2(0f, 45f), new Vector2(280f, 48f), font);
            if (SaveSystem.HasSaveFile())
            {
                var contBtn = MakeButton(homePanel.transform, "ContinueButton", "CONTINUE VOYAGE", new Vector2(0f, -15f), new Vector2(280f, 48f), font);
                contBtn.onClick.AddListener(() => GameManager.Instance?.ContinueSavedGame());
                settingsButton = MakeButton(homePanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -75f), new Vector2(280f, 48f), font);
                quitButton = MakeButton(homePanel.transform, "QuitButton", "QUIT TO DESKTOP", new Vector2(0f, -135f), new Vector2(280f, 48f), font);
            }
            else
            {
                settingsButton = MakeButton(homePanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -20f), new Vector2(280f, 48f), font);
                quitButton = MakeButton(homePanel.transform, "QuitButton", "QUIT TO DESKTOP", new Vector2(0f, -85f), new Vector2(280f, 48f), font);
            }

            modeSelectPanel = MakePanel(canvas.transform, "ModeSelectPanel", new Vector2(540f, 500f), new Color(0.05f, 0.10f, 0.16f, 0.90f));
            MakeLabel(modeSelectPanel.transform, "ModeHeader", "SELECT GAME MODE", 28, FontStyle.Bold, new Vector2(0f, 195f), new Vector2(460f, 44f), Color.white, font);
            creativeButton = MakeButton(modeSelectPanel.transform, "CreativeBtn", "CREATIVE MODE", new Vector2(0f, 115f), new Vector2(360f, 48f), font);
            easyButton = MakeButton(modeSelectPanel.transform, "EasyBtn", "EASY SURVIVAL", new Vector2(0f, 52f), new Vector2(360f, 48f), font);
            normalButton = MakeButton(modeSelectPanel.transform, "NormalBtn", "NORMAL SURVIVAL", new Vector2(0f, -11f), new Vector2(360f, 48f), font);
            hardButton = MakeButton(modeSelectPanel.transform, "HardBtn", "HARD SURVIVAL", new Vector2(0f, -74f), new Vector2(360f, 48f), font);
            modeDescriptionText = MakeLabel(modeSelectPanel.transform, "ModeDesc", "Choose your voyage difficulty.", 14, FontStyle.Italic, new Vector2(0f, -135f), new Vector2(440f, 40f), new Color(0.75f, 0.88f, 0.96f), font);
            modeBackButton = MakeButton(modeSelectPanel.transform, "ModeBackBtn", "BACK", new Vector2(0f, -195f), new Vector2(180f, 42f), font);

            settingsPanel = MakePanel(canvas.transform, "SettingsPanel", new Vector2(500f, 380f), new Color(0.05f, 0.10f, 0.16f, 0.90f));
            MakeLabel(settingsPanel.transform, "SettingsHeader", "SETTINGS", 28, FontStyle.Bold, new Vector2(0f, 135f), new Vector2(400f, 42f), Color.white, font);
            sensitivitySlider = MakeSlider(settingsPanel.transform, "Sensitivity", new Vector2(0f, 50f), font, out sensitivityValueText);
            volumeSlider = MakeSlider(settingsPanel.transform, "Master Volume", new Vector2(0f, -20f), font, out volumeValueText);
            settingsBackButton = MakeButton(settingsPanel.transform, "SettingsBackBtn", "BACK", new Vector2(0f, -120f), new Vector2(180f, 44f), font);
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.sizeDelta = size;
            return go;
        }

        private static Text MakeLabel(Transform parent, string name, string text, int size, FontStyle style, Vector2 pos, Vector2 box, Color color, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.rectTransform.anchoredPosition = pos;
            txt.rectTransform.sizeDelta = box;
            return txt;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.34f, 0.48f, 1f);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            var btn = go.AddComponent<Button>();
            MakeLabel(go.transform, "Label", label, 17, FontStyle.Bold, Vector2.zero, size, Color.white, font);
            return btn;
        }

        private static Slider MakeSlider(Transform parent, string label, Vector2 pos, Font font, out Text valText)
        {
            var row = new GameObject(label + "Row");
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420f, 44f);
            var l = MakeLabel(row.transform, "Lbl", label, 16, FontStyle.Normal, new Vector2(-120f, 0f), new Vector2(160f, 36f), Color.white, font);
            l.alignment = TextAnchor.MiddleLeft;
            valText = MakeLabel(row.transform, "Val", "1.0", 15, FontStyle.Bold, new Vector2(170f, 0f), new Vector2(65f, 36f), new Color(0.7f, 0.9f, 1f), font);

            var sGo = new GameObject("Slider");
            sGo.transform.SetParent(row.transform, false);
            var sRt = sGo.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(30f, 0f);
            sRt.sizeDelta = new Vector2(180f, 20f);
            var bg = new GameObject("Bg");
            bg.transform.SetParent(sGo.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.16f, 0.22f);
            bgImg.rectTransform.anchorMin = Vector2.zero;
            bgImg.rectTransform.anchorMax = Vector2.one;
            bgImg.rectTransform.sizeDelta = Vector2.zero;
            var fill = new GameObject("Fill");
            fill.transform.SetParent(sGo.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.24f, 0.62f, 0.84f);
            fillImg.rectTransform.sizeDelta = Vector2.zero;
            var slider = sGo.AddComponent<Slider>();
            slider.fillRect = fillImg.rectTransform;
            slider.targetGraphic = bgImg;
            return slider;
        }

        private void Start()
        {
            BindButtons();
            InitializeSettingsControls();
            ShowHomePanel();
        }

        private void BindButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(ShowModeSelectPanel);
            if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettingsPanel);
            if (quitButton != null) quitButton.onClick.AddListener(() => GameManager.Instance?.QuitGame());

            if (creativeButton != null) creativeButton.onClick.AddListener(() => StartMode(GameModeType.Creative));
            if (easyButton != null) easyButton.onClick.AddListener(() => StartMode(GameModeType.EasySurvival));
            if (normalButton != null) normalButton.onClick.AddListener(() => StartMode(GameModeType.NormalSurvival));
            if (hardButton != null) hardButton.onClick.AddListener(() => StartMode(GameModeType.HardSurvival));
            if (modeBackButton != null) modeBackButton.onClick.AddListener(ShowHomePanel);

            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowHomePanel);
        }

        private void InitializeSettingsControls()
        {
            float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 1.0f;
            float vol = AudioListener.volume;

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.25f;
                sensitivitySlider.maxValue = 3.0f;
                sensitivitySlider.SetValueWithoutNotify(sens);
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
                UpdateSensitivityLabel(sens);
            }

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.SetValueWithoutNotify(vol);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
                UpdateVolumeLabel(vol);
            }

            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                var options = new List<string>(QualitySettings.names);
                qualityDropdown.AddOptions(options);
                qualityDropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());
                qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
            }
        }

        public void ShowHomePanel()
        {
            SetPanels(true, false, false);
        }

        public void ShowModeSelectPanel()
        {
            SetPanels(false, true, false);
            if (modeDescriptionText != null)
            {
                modeDescriptionText.text = GameModeSettings.ForMode(GameModeType.NormalSurvival).description;
            }
        }

        public void ShowSettingsPanel()
        {
            SetPanels(false, false, true);
        }

        private void SetPanels(bool home, bool modes, bool settings)
        {
            if (homePanel != null) homePanel.SetActive(home);
            if (modeSelectPanel != null) modeSelectPanel.SetActive(modes);
            if (settingsPanel != null) settingsPanel.SetActive(settings);
        }

        private void StartMode(GameModeType mode)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewGame(mode);
            }
        }

        private void OnSensitivityChanged(float value)
        {
            GameManager.Instance?.SetMouseSensitivity(value);
            UpdateSensitivityLabel(value);
        }

        private void OnVolumeChanged(float value)
        {
            GameManager.Instance?.SetMasterVolume(value);
            UpdateVolumeLabel(value);
        }

        private void OnQualityChanged(int index)
        {
            GameManager.Instance?.SetQualityLevel(index);
        }

        private void UpdateSensitivityLabel(float value)
        {
            if (sensitivityValueText != null) sensitivityValueText.text = $"{value:0.00}x";
        }

        private void UpdateVolumeLabel(float value)
        {
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}

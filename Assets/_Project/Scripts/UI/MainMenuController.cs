using NewHorizon.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NewHorizon.UI
{
    /// <summary>
    /// Главное меню NEW HORIZON: NEW VOYAGE / CONTINUE / SETTINGS / QUIT TO DESKTOP.
    /// Строится полностью в коде в стиле современного минимализма (тёмный океанский).
    /// Пункты — по ТЗ; смена сцен подключается к GameManager.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        const string OceanTestScene = "01_OceanTest";

        GameObject _settingsPanel;
        Text _sensitivityValue;
        Text _statusText;
        Button _newVoyageButton;
        Button _continueButton;
        bool _loading;

        void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureEventSystem();
            BuildUi();
        }

        void OnEnable() => EventBus.Subscribe<SceneLoadStarted>(OnSceneLoadStarted);
        void OnDisable() => EventBus.Unsubscribe<SceneLoadStarted>(OnSceneLoadStarted);

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        void BuildUi()
        {
            var settings = GameManager.Instance != null ? GameManager.Instance.Settings : new GameSettings();

            var canvas = UiFactory.CreateCanvas("MainMenuCanvas");
            var root = canvas.transform;

            // --- фон ---
            var bg = UiFactory.CreatePanel(root, "Background", UiFactory.BackgroundDeep);
            UiFactory.SetRect(bg, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // --- заголовок ---
            var title = UiFactory.CreateText(root, "Title", "NEW HORIZON", 76, UiFactory.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.SetRect(title, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -90f), new Vector2(900f, 100f));

            var accentLine = UiFactory.CreatePanel(root, "AccentLine", UiFactory.Accent);
            UiFactory.SetRect(accentLine, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(114f, -196f), new Vector2(340f, 3f));

            var subtitle = UiFactory.CreateText(root, "Subtitle", "SURVIVE  ·  EXPLORE  ·  REBUILD", 18, UiFactory.TextSecondary, TextAnchor.MiddleLeft);
            UiFactory.SetRect(subtitle, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(114f, -218f), new Vector2(700f, 30f));

            // --- кнопки меню ---
            string[] labels = { "NEW VOYAGE", "CONTINUE", "SETTINGS", "QUIT TO DESKTOP" };
            Button[] buttons = new Button[labels.Length];

            for (int i = 0; i < labels.Length; i++)
            {
                buttons[i] = UiFactory.CreateButton(root, $"Btn_{labels[i].Replace(' ', '_')}", labels[i], null, 20);
                UiFactory.SetRect(buttons[i],
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(110f, 90f - i * 68f), new Vector2(360f, 56f));
            }

            _newVoyageButton = buttons[0];
            _continueButton = buttons[1];

            _newVoyageButton.onClick.AddListener(OnNewVoyage);
            _continueButton.interactable = false; // сейвов пока нет — появится на Этапе 4
            buttons[2].onClick.AddListener(OpenSettings);
            buttons[3].onClick.AddListener(OnQuit);

            // --- статус (загрузка) ---
            _statusText = UiFactory.CreateText(root, "Status", string.Empty, 16, UiFactory.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetRect(_statusText, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(600f, 30f));

            // --- подвал ---
            var footer = UiFactory.CreateText(root, "Footer", "STAGE 1 · TECHNICAL FOUNDATION", 14, UiFactory.TextMuted, TextAnchor.MiddleLeft);
            UiFactory.SetRect(footer, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(114f, 34f), new Vector2(600f, 24f));

            // --- панель настроек ---
            BuildSettingsPanel(root, settings);
            _settingsPanel.SetActive(false);
        }

        void BuildSettingsPanel(Transform root, GameSettings settings)
        {
            var panel = UiFactory.CreatePanel(root, "SettingsPanel", UiFactory.PanelDark);
            panel.raycastTarget = true; // панель перехватывает клики и не даёт пробиться кнопкам позади
            _settingsPanel = panel.gameObject;
            UiFactory.SetRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 470f));

            var bar = UiFactory.CreatePanel(panel.transform, "AccentBar", UiFactory.Accent);
            UiFactory.SetRect(bar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));

            var header = UiFactory.CreateText(panel.transform, "Header", "SETTINGS", 26, UiFactory.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.SetRect(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -44f), new Vector2(400f, 44f));

            var close = UiFactory.CreateButton(panel.transform, "Btn_Close", "X", CloseSettings, 16);
            UiFactory.SetRect(close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-52f, -52f), new Vector2(44f, 44f));

            // --- чувствительность мыши ---
            var sensLabel = UiFactory.CreateText(panel.transform, "SensLabel", "MOUSE SENSITIVITY", 18, UiFactory.TextSecondary, TextAnchor.MiddleLeft);
            UiFactory.SetRect(sensLabel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -108f), new Vector2(400f, 44f));

            var minus = UiFactory.CreateButton(panel.transform, "Btn_SensMinus", "−", () => ChangeSensitivity(-0.1f), 22);
            UiFactory.SetRect(minus, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -108f), new Vector2(44f, 44f));

            _sensitivityValue = UiFactory.CreateText(panel.transform, "SensValue", settings.mouseSensitivity.ToString("F2"), 18, UiFactory.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.SetRect(_sensitivityValue, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-114f, -108f), new Vector2(80f, 44f));

            var plus = UiFactory.CreateButton(panel.transform, "Btn_SensPlus", "+", () => ChangeSensitivity(+0.1f), 22);
            UiFactory.SetRect(plus, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-62f, -108f), new Vector2(44f, 44f));

            // --- инверсия Y ---
            var invertLabel = UiFactory.CreateText(panel.transform, "InvertLabel", "INVERT Y AXIS", 18, UiFactory.TextSecondary, TextAnchor.MiddleLeft);
            UiFactory.SetRect(invertLabel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -188f), new Vector2(400f, 44f));

            var invertButton = UiFactory.CreateToggleSwitch(panel.transform, "Btn_InvertY", settings.invertY, on =>
            {
                settings.invertY = on;
                settings.Save();
            }, out _);
            UiFactory.SetRect(invertButton, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-90f, -188f), new Vector2(100f, 44f));

            // --- качество графики ---
            var qualityLabel = UiFactory.CreateText(panel.transform, "QualityLabel", "GRAPHIC QUALITY", 18, UiFactory.TextSecondary, TextAnchor.MiddleLeft);
            UiFactory.SetRect(qualityLabel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -268f), new Vector2(400f, 44f));

            var segments = UiFactory.CreateSegmentedControl(panel.transform, "Btn_Quality",
                new[] { "LOW", "MEDIUM", "HIGH" }, Mathf.Clamp(settings.qualityLevel, 0, 2), index =>
                {
                    settings.qualityLevel = index;
                    settings.ApplyQuality();
                    settings.Save();
                });

            Vector2[] segmentPos = { new Vector2(-273f, -268f), new Vector2(-179f, -268f), new Vector2(-85f, -268f) };
            for (int i = 0; i < segments.Length; i++)
            {
                UiFactory.SetRect(segments[i],
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    segmentPos[i], new Vector2(90f, 44f));
            }

            // --- назад ---
            var back = UiFactory.CreateButton(panel.transform, "Btn_Back", "BACK", CloseSettings, 18);
            UiFactory.SetRect(back, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(220f, 52f));
        }

        GameSettings Settings => GameManager.Instance != null ? GameManager.Instance.Settings : null;

        void ChangeSensitivity(float delta)
        {
            var s = Settings;
            if (s == null) return;
            s.mouseSensitivity = Mathf.Clamp(Mathf.Round((s.mouseSensitivity + delta) * 10f) / 10f,
                GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
            s.Save();
            if (_sensitivityValue != null) _sensitivityValue.text = s.mouseSensitivity.ToString("F2");
        }

        void OpenSettings()
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(true);
        }

        void CloseSettings()
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
        }

        void OnNewVoyage()
        {
            if (_loading) return;
            SceneLoader.Load(OceanTestScene);
        }

        void OnSceneLoadStarted(SceneLoadStarted evt)
        {
            if (evt.SceneName != OceanTestScene) return;
            _loading = true;
            if (_newVoyageButton != null) _newVoyageButton.interactable = false;
            if (_statusText != null) _statusText.text = "LOADING…";
        }

        void OnQuit()
        {
            GameManager.Instance?.Settings?.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

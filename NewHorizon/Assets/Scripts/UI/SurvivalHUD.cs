using UnityEngine;
using UnityEngine.UI;
using NewHorizon.Core;
using NewHorizon.Player;
using NewHorizon.Survival;

namespace NewHorizon.UI
{
    public class SurvivalHUD : MonoBehaviour
    {
        [Header("Vital Bars")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Text healthText;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Text hungerText;
        [SerializeField] private Image thirstFill;
        [SerializeField] private Text thirstText;
        [SerializeField] private Image staminaFill;
        [SerializeField] private Text staminaText;

        [Header("World Info")]
        [SerializeField] private Text dayTimeText;
        [SerializeField] private Text modeBadgeText;
        [SerializeField] private Text statusHintText;

        [Header("Overlays")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        [SerializeField] private GameObject deathPanel;
        [SerializeField] private Button deathRestartButton;
        [SerializeField] private Button deathMenuButton;

        [Header("Scene References")]
        [SerializeField] private SurvivalStats playerStats;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private DayNightCycle dayNightCycle;

        private void Start()
        {
            EnsureRuntimeHUD();

            if (playerStats == null) playerStats = FindFirstObjectByType<SurvivalStats>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (dayNightCycle == null) dayNightCycle = FindFirstObjectByType<DayNightCycle>();

            if (playerStats != null)
            {
                playerStats.OnStatsChanged += RefreshVitals;
                playerStats.OnPlayerDied += HandlePlayerDied;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPauseChanged += HandlePauseChanged;
            }

            BindButtons();
            RefreshModeBadge();
            RefreshVitals();

            if (pausePanel != null) pausePanel.SetActive(false);
            if (deathPanel != null) deathPanel.SetActive(false);
        }

        private void EnsureRuntimeHUD()
        {
            if (healthFill != null && pausePanel != null) return;

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                var cGo = new GameObject("SurvivalHUDCanvas");
                canvas = cGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = cGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                cGo.AddComponent<GraphicRaycaster>();
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var ch = new GameObject("Crosshair");
            ch.transform.SetParent(canvas.transform, false);
            var chImg = ch.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.rectTransform.sizeDelta = new Vector2(6f, 6f);

            dayTimeText = MakeHudText(canvas.transform, "DayTimeText", "DAY 1  ·  08:10", 18, FontStyle.Bold, new Vector2(-24f, -20f), new Vector2(260f, 32f), Color.white, font, true);
            modeBadgeText = MakeHudText(canvas.transform, "ModeBadge", "NORMAL SURVIVAL", 13, FontStyle.Bold, new Vector2(-24f, -48f), new Vector2(260f, 24f), new Color(0.6f, 0.86f, 0.98f), font, true);

            healthFill = MakeVitalBar(canvas.transform, "HealthBar", "HEALTH", new Vector2(24f, 126f), new Color(0.84f, 0.24f, 0.24f), font, out healthText);
            hungerFill = MakeVitalBar(canvas.transform, "HungerBar", "HUNGER", new Vector2(24f, 92f), new Color(0.88f, 0.56f, 0.18f), font, out hungerText);
            thirstFill = MakeVitalBar(canvas.transform, "ThirstBar", "THIRST", new Vector2(24f, 58f), new Color(0.20f, 0.68f, 0.92f), font, out thirstText);
            staminaFill = MakeVitalBar(canvas.transform, "StaminaBar", "STAMINA", new Vector2(24f, 24f), new Color(0.32f, 0.80f, 0.44f), font, out staminaText);

            var hintGo = new GameObject("StatusHint");
            hintGo.transform.SetParent(canvas.transform, false);
            statusHintText = hintGo.AddComponent<Text>();
            statusHintText.font = font;
            statusHintText.fontSize = 14;
            statusHintText.alignment = TextAnchor.MiddleCenter;
            statusHintText.color = new Color(0.92f, 0.96f, 1f, 0.85f);
            statusHintText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            statusHintText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            statusHintText.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            statusHintText.rectTransform.sizeDelta = new Vector2(680f, 28f);

            pausePanel = MakeHudPanel(canvas.transform, "PausePanel", new Vector2(360f, 420f), new Color(0.04f, 0.08f, 0.14f, 0.90f));
            MakeCenterText(pausePanel.transform, "PauseTitle", "PAUSED", 28, new Vector2(0f, 160f), font);
            resumeButton = MakeHudButton(pausePanel.transform, "ResumeBtn", "RESUME", new Vector2(0f, 95f), font);
            var saveBtn = MakeHudButton(pausePanel.transform, "SaveBtn", "SAVE VOYAGE", new Vector2(0f, 35f), font);
            saveBtn.onClick.AddListener(() => { SaveSystem.SaveCurrentGame(); });
            restartButton = MakeHudButton(pausePanel.transform, "RestartBtn", "RESTART", new Vector2(0f, -25f), font);
            mainMenuButton = MakeHudButton(pausePanel.transform, "MenuBtn", "MAIN MENU", new Vector2(0f, -85f), font);
            quitButton = MakeHudButton(pausePanel.transform, "QuitBtn", "QUIT", new Vector2(0f, -145f), font);

            deathPanel = MakeHudPanel(canvas.transform, "DeathPanel", new Vector2(380f, 260f), new Color(0.18f, 0.03f, 0.04f, 0.92f));
            MakeCenterText(deathPanel.transform, "DeathTitle", "YOU PERISHED AT SEA", 22, new Vector2(0f, 75f), font);
            deathRestartButton = MakeHudButton(deathPanel.transform, "DeathRestartBtn", "TRY AGAIN", new Vector2(0f, 0f), font);
            deathMenuButton = MakeHudButton(deathPanel.transform, "DeathMenuBtn", "MAIN MENU", new Vector2(0f, -60f), font);
        }

        private static GameObject MakeHudPanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.sizeDelta = size;
            return go;
        }

        private static Text MakeHudText(Transform parent, string name, string text, int size, FontStyle style, Vector2 pos, Vector2 box, Color color, Font font, bool topRight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = topRight ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            if (topRight)
            {
                txt.rectTransform.anchorMin = Vector2.one;
                txt.rectTransform.anchorMax = Vector2.one;
                txt.rectTransform.pivot = Vector2.one;
            }
            txt.rectTransform.anchoredPosition = pos;
            txt.rectTransform.sizeDelta = box;
            return txt;
        }

        private static void MakeCenterText(Transform parent, string name, string text, int size, Vector2 pos, Font font)
        {
            MakeHudText(parent, name, text, size, FontStyle.Bold, pos, new Vector2(320f, 40f), Color.white, font, false);
        }

        private static Button MakeHudButton(Transform parent, string name, string label, Vector2 pos, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.34f, 0.48f, 1f);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = new Vector2(240f, 44f);
            var btn = go.AddComponent<Button>();
            MakeHudText(go.transform, "Label", label, 16, FontStyle.Bold, Vector2.zero, new Vector2(240f, 44f), Color.white, font, false);
            return btn;
        }

        private static Image MakeVitalBar(Transform parent, string name, string title, Vector2 bottomLeftPos, Color fillColor, Font font, out Text valueText)
        {
            var container = new GameObject(name);
            container.transform.SetParent(parent, false);
            var crt = container.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.zero;
            crt.pivot = Vector2.zero;
            crt.anchoredPosition = bottomLeftPos;
            crt.sizeDelta = new Vector2(250f, 26f);
            container.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f, 0.78f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(container.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = new Vector2(3f, 3f);
            fillImg.rectTransform.offsetMax = new Vector2(-3f, -3f);

            var lbl = MakeHudText(container.transform, "Title", title, 12, FontStyle.Bold, new Vector2(-52f, 0f), new Vector2(120f, 22f), Color.white, font, false);
            lbl.alignment = TextAnchor.MiddleLeft;
            valueText = MakeHudText(container.transform, "Value", "100", 12, FontStyle.Bold, new Vector2(92f, 0f), new Vector2(48f, 22f), Color.white, font, false);
            valueText.alignment = TextAnchor.MiddleRight;
            return fillImg;
        }

        private void OnDestroy()
        {
            if (playerStats != null)
            {
                playerStats.OnStatsChanged -= RefreshVitals;
                playerStats.OnPlayerDied -= HandlePlayerDied;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
            }
        }

        private void BindButtons()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.SetPaused(false));
            if (restartButton != null) restartButton.onClick.AddListener(() => GameManager.Instance?.RestartCurrentSession());
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMainMenu());
            if (quitButton != null) quitButton.onClick.AddListener(() => GameManager.Instance?.QuitGame());

            if (deathRestartButton != null) deathRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartCurrentSession());
            if (deathMenuButton != null) deathMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMainMenu());
        }

        private void Update()
        {
            if (dayTimeText != null && dayNightCycle != null)
            {
                dayTimeText.text = $"DAY {dayNightCycle.CurrentDay}  ·  {dayNightCycle.FormattedClock}";
            }

            if (statusHintText != null && playerController != null)
            {
                if (playerController.IsSwimming)
                {
                    statusHintText.text = "Swimming · Press SPACE near raft to climb";
                }
                else if (playerController.IsOnRaft)
                {
                    statusHintText.text = "WASD Move · LMB Use/Hook · E Interact · TAB Pack/Craft · B Build · J Story · ESC Pause";
                }
                else
                {
                    statusHintText.text = "WASD Move · LMB Harvest · E Interact · TAB Pack · J Story";
                }
            }
        }

        private void RefreshModeBadge()
        {
            if (modeBadgeText == null) return;
            string modeName = GameManager.Instance != null
                ? GameManager.Instance.ModeSettings.displayName.ToUpperInvariant()
                : "NORMAL SURVIVAL";
            modeBadgeText.text = modeName;
        }

        private void RefreshVitals()
        {
            if (playerStats == null) return;

            UpdateBar(healthFill, healthText, playerStats.Health, playerStats.MaxHealth);
            UpdateBar(hungerFill, hungerText, playerStats.Hunger, playerStats.MaxHunger);
            UpdateBar(thirstFill, thirstText, playerStats.Thirst, playerStats.MaxThirst);
            UpdateBar(staminaFill, staminaText, playerStats.Stamina, playerStats.MaxStamina);
        }

        private static void UpdateBar(Image fill, Text label, float current, float max)
        {
            float pct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (fill != null) fill.fillAmount = pct;
            if (label != null) label.text = $"{Mathf.CeilToInt(current)}";
        }

        private void HandlePauseChanged(bool paused)
        {
            if (pausePanel != null) pausePanel.SetActive(paused);
        }

        private void HandlePlayerDied()
        {
            if (deathPanel != null) deathPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}

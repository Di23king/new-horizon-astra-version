using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NewHorizon.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Names")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string gameplaySceneName = "OceanTest";

        [Header("Current Session")]
        [SerializeField] private GameModeType currentMode = GameModeType.NormalSurvival;

        public GameModeType CurrentMode => currentMode;
        public GameModeSettings ModeSettings => GameModeSettings.ForMode(currentMode);
        public bool IsPaused { get; private set; }
        public bool IsOverlayOpen { get; private set; }
        public float MouseSensitivity { get; private set; } = 1.0f;

        public event Action<bool> OnPauseChanged;
        public event Action<GameModeType> OnGameModeChanged;

        private const string PrefSensitivity = "NH_MouseSensitivity";
        private const string PrefVolume = "NH_MasterVolume";
        private const string PrefQuality = "NH_QualityLevel";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstanceOnBoot()
        {
            if (Instance != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadUserSettings();
        }

        public void LoadUserSettings()
        {
            MouseSensitivity = PlayerPrefs.GetFloat(PrefSensitivity, 1.0f);
            float volume = PlayerPrefs.GetFloat(PrefVolume, 0.85f);
            AudioListener.volume = Mathf.Clamp01(volume);

            if (PlayerPrefs.HasKey(PrefQuality))
            {
                int q = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality), 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(q, true);
            }
        }

        public void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.1f, 5.0f);
            PlayerPrefs.SetFloat(PrefSensitivity, MouseSensitivity);
            PlayerPrefs.Save();
        }

        public void SetMasterVolume(float value)
        {
            float clamped = Mathf.Clamp01(value);
            AudioListener.volume = clamped;
            PlayerPrefs.SetFloat(PrefVolume, clamped);
            PlayerPrefs.Save();
        }

        public void SetQualityLevel(int index)
        {
            int clamped = Mathf.Clamp(index, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(clamped, true);
            PlayerPrefs.SetInt(PrefQuality, clamped);
            PlayerPrefs.Save();
        }

        public void SetGameMode(GameModeType mode)
        {
            currentMode = mode;
            OnGameModeChanged?.Invoke(mode);
        }

        private GameSaveData _pendingSaveToLoad;

        public void StartNewGame(GameModeType mode)
        {
            _pendingSaveToLoad = null;
            SetGameMode(mode);
            SetPaused(false);
            SetOverlayOpen(false);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void ContinueSavedGame()
        {
            GameSaveData data = SaveSystem.LoadSaveData();
            if (data == null)
            {
                StartNewGame(currentMode);
                return;
            }
            _pendingSaveToLoad = data;
            SetGameMode((GameModeType)data.gameMode);
            SetPaused(false);
            SetOverlayOpen(false);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public GameSaveData ConsumePendingSaveData()
        {
            GameSaveData d = _pendingSaveToLoad;
            _pendingSaveToLoad = null;
            return d;
        }

        public void RestartCurrentSession()
        {
            SetPaused(false);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void ReturnToMainMenu()
        {
            SetPaused(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;

            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (SceneManager.GetActiveScene().name != mainMenuSceneName)
            {
                Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = paused;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            OnPauseChanged?.Invoke(IsPaused);
        }

        public void SetOverlayOpen(bool open)
        {
            IsOverlayOpen = open;
            if (!IsPaused && SceneManager.GetActiveScene().name != mainMenuSceneName)
            {
                Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = open;
            }
        }

        public void TogglePause()
        {
            if (IsOverlayOpen && !IsPaused)
            {
                SetOverlayOpen(false);
                return;
            }
            SetPaused(!IsPaused);
        }

        public void QuitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

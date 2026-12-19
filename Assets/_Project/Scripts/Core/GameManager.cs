using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NewHorizon.Core
{
    /// <summary>
    /// Глобальный менеджер игры: состояние (меню/загрузка/игра), настройки,
    /// асинхронная загрузка сцен. Создаётся автоматически при старте игры.
    /// </summary>
    // partial обязателен: AutoStaticsCleanup требует partial для генерации кода сброса (иначе UAL0012/CS0260).
    public partial class GameManager : MonoBehaviour
    {
        public enum GameState { Menu, Loading, Playing }

        // Session state (ссылка на Unity-объект): по классификации Unity 6.7 — Auto.
        // Сбрасывается в null при входе в Play Mode; Bootstrap() пересоздаёт менеджер.
        // Ручной сброс в ResetStatics() сохранён — функциональность не меняется.
        [AutoStaticsCleanup]
        public static GameManager Instance { get; private set; }

        public GameSettings Settings { get; private set; }
        public GameState State { get; private set; } = GameState.Menu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[GameManager]");
            go.AddComponent<GameManager>(); // Awake назначает Instance
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Settings = GameSettings.Load();
            Settings.ApplyQuality();
        }

        /// <summary>Асинхронная загрузка сцены с событиями для UI.</summary>
        public void LoadScene(string sceneName)
        {
            if (State == GameState.Loading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            State = GameState.Loading;
            EventBus.Raise(new SceneLoadStarted(sceneName));

            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return op;

            State = GameState.Playing;
            EventBus.Raise(new SceneLoadCompleted(sceneName));
        }

        void OnApplicationQuit() => Settings?.Save();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}

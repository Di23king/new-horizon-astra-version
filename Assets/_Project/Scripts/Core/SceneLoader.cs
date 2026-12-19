using UnityEngine.SceneManagement;

namespace NewHorizon.Core
{
    /// <summary>Тонкая обёртка загрузки сцен для любого модуля.</summary>
    public static class SceneLoader
    {
        public static void Load(string sceneName)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.LoadScene(sceneName);
            else
                SceneManager.LoadScene(sceneName);
        }
    }
}

namespace NewHorizon.Core
{
    /// <summary>События жизненного цикла сцены/игры.</summary>
    public readonly struct SceneLoadStarted
    {
        public readonly string SceneName;
        public SceneLoadStarted(string sceneName) => SceneName = sceneName;
    }

    public readonly struct SceneLoadCompleted
    {
        public readonly string SceneName;
        public SceneLoadCompleted(string sceneName) => SceneName = sceneName;
    }
}

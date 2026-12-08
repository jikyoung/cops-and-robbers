using UnityEngine.SceneManagement;

public static class CompleteGameMode
{
    public const string SceneName = "CompleteGameMvpV1";
    public static string StartupError { get; internal set; }
    private static int _sceneHandle = -1;
    private static bool _active;

    public static bool Active
    {
        get
        {
            var scene = SceneManager.GetActiveScene();
            if (_sceneHandle != scene.handle)
            {
                _sceneHandle = scene.handle;
                _active = scene.name == SceneName || scene.name == PursuitNeighborhood.SceneName;
            }
            return _active;
        }
    }
}

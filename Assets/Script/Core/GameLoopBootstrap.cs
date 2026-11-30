using UnityEngine;
using UnityEngine.SceneManagement;

// Поднимает менеджеры суточного цикла в игровой сцене.
// RuntimeInitializeOnLoadMethod вызывается только один раз при старте приложения,
// поэтому дополнительно подписываемся на загрузку сцен, чтобы переход из Menu работал.
public static class GameLoopBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Ensure(SceneManager.GetActiveScene().name);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Ensure(scene.name);
    }

    public static void Ensure(string sceneName)
    {
        if (sceneName != "Game") return;
        if (GameLoopManager.Instance != null) return;

        var root = new GameObject("GameLoop");
        root.AddComponent<EnergySystem>();
        root.AddComponent<GameLoopManager>();

        if (Object.FindFirstObjectByType<GameLoopUI>() == null)
            Debug.LogError("GameLoopUI: префаб интерфейса не найден в сцене Game.unity.");
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

// Автоматически поднимает менеджеры суточного цикла в игровой сцене.
public static class GameLoopBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (SceneManager.GetActiveScene().name != "Game") return;
        if (GameLoopManager.Instance != null) return;

        var root = new GameObject("GameLoop");
        root.AddComponent<EnergySystem>();
        root.AddComponent<GameLoopManager>();
        root.AddComponent<GameLoopUI>();
    }
}

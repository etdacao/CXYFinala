using UnityEngine;

/// <summary>
/// 若主场景未放置管理器与 HUD，则在首帧自动创建，避免界面无文字、逻辑不跑。
/// </summary>
static class GameSceneRuntimeBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureCoreObjects()
    {
        if (FindCount<GamePlayerSwitchManager>() == 0)
        {
            var go = new GameObject("GamePlayerSwitchManager");
            go.AddComponent<GamePlayerSwitchManager>();
        }

        if (FindCount<GameRuntimeHudAndReflection>() == 0)
        {
            var go = new GameObject("GameRuntimeHudAndReflection");
            go.AddComponent<GameRuntimeHudAndReflection>();
        }
    }

    static int FindCount<T>() where T : Object
    {
        var arr = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return arr != null ? arr.Length : 0;
    }
}

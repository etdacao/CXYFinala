using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 同时检测旧 Input Manager 与新 Input System 的空格键（避免只开新输入时 GetKey 无效）。
/// </summary>
public static class GameInputCompat
{
    public static bool SpaceHeld()
    {
        var k = Keyboard.current;
        if (k != null && k.spaceKey.isPressed)
            return true;
        return Input.GetKey(KeyCode.Space);
    }

    public static bool SpaceDown()
    {
        var k = Keyboard.current;
        if (k != null && k.spaceKey.wasPressedThisFrame)
            return true;
        return Input.GetKeyDown(KeyCode.Space);
    }
}

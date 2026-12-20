using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 新Input System / 旧Input Manager のどちらの設定でも動く入力ラッパー
public static class GInput
{
    public static float Sensitivity = 1f;

#if ENABLE_INPUT_SYSTEM
    static Keyboard K { get { return Keyboard.current; } }
    static Mouse M { get { return Mouse.current; } }

    public static Vector2 Move()
    {
        var k = K; if (k == null) return Vector2.zero;
        return new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                           (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
    }
    public static Vector2 Look() { var m = M; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f * Sensitivity; }
    public static bool JumpDown() { return K != null && K.spaceKey.wasPressedThisFrame; }
    public static bool Sprint() { return K != null && K.leftShiftKey.isPressed; }
    public static bool FireDown() { return M != null && M.leftButton.wasPressedThisFrame; }
    public static bool FireHeld() { return M != null && M.leftButton.isPressed; }
    public static bool AimHeld() { return M != null && M.rightButton.isPressed; }
    public static bool ReloadDown() { return K != null && K.rKey.wasPressedThisFrame; }
    public static bool ViewToggleDown() { return K != null && K.vKey.wasPressedThisFrame; }
    public static bool EscapeDown() { return K != null && K.escapeKey.wasPressedThisFrame; }
    public static bool InteractDown() { return K != null && K.eKey.wasPressedThisFrame; }
    public static bool CraftToggleDown() { return K != null && K.tabKey.wasPressedThisFrame; }
    public static bool BuildToggleDown() { return K != null && K.bKey.wasPressedThisFrame; }
    public static bool EatDown() { return K != null && K.fKey.wasPressedThisFrame; }
    public static bool DrinkDown() { return K != null && K.gKey.wasPressedThisFrame; }
    public static bool InteractHeld() { return K != null && K.eKey.isPressed; }
    public static bool CrouchDown() { return K != null && K.cKey.wasPressedThisFrame; }
    public static bool MapToggleDown() { return K != null && K.mKey.wasPressedThisFrame; }
    public static float Scroll() { return M != null ? M.scroll.ReadValue().y : 0f; }
    public static int SlotDown()
    {
        var k = K; if (k == null) return 0;
        if (k.digit1Key.wasPressedThisFrame) return 1;
        if (k.digit2Key.wasPressedThisFrame) return 2;
        if (k.digit3Key.wasPressedThisFrame) return 3;
        if (k.digit4Key.wasPressedThisFrame) return 4;
        if (k.digit5Key.wasPressedThisFrame) return 5;
        if (k.digit6Key.wasPressedThisFrame) return 6;
        return 0;
    }
#else
    public static Vector2 Move() { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
    public static Vector2 Look() { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 1.0f * Sensitivity; }
    public static bool JumpDown() { return Input.GetKeyDown(KeyCode.Space); }
    public static bool Sprint() { return Input.GetKey(KeyCode.LeftShift); }
    public static bool FireDown() { return Input.GetMouseButtonDown(0); }
    public static bool FireHeld() { return Input.GetMouseButton(0); }
    public static bool AimHeld() { return Input.GetMouseButton(1); }
    public static bool ReloadDown() { return Input.GetKeyDown(KeyCode.R); }
    public static bool ViewToggleDown() { return Input.GetKeyDown(KeyCode.V); }
    public static bool EscapeDown() { return Input.GetKeyDown(KeyCode.Escape); }
    public static bool InteractDown() { return Input.GetKeyDown(KeyCode.E); }
    public static bool CraftToggleDown() { return Input.GetKeyDown(KeyCode.Tab); }
    public static bool BuildToggleDown() { return Input.GetKeyDown(KeyCode.B); }
    public static bool EatDown() { return Input.GetKeyDown(KeyCode.F); }
    public static bool DrinkDown() { return Input.GetKeyDown(KeyCode.G); }
    public static bool InteractHeld() { return Input.GetKey(KeyCode.E); }
    public static bool CrouchDown() { return Input.GetKeyDown(KeyCode.C); }
    public static bool MapToggleDown() { return Input.GetKeyDown(KeyCode.M); }
    public static float Scroll() { return Input.mouseScrollDelta.y; }
    public static int SlotDown()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) return 3;
        if (Input.GetKeyDown(KeyCode.Alpha4)) return 4;
        if (Input.GetKeyDown(KeyCode.Alpha5)) return 5;
        if (Input.GetKeyDown(KeyCode.Alpha6)) return 6;
        return 0;
    }
#endif
}

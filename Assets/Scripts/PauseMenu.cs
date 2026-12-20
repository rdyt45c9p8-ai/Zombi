using UnityEngine;

// ゲーム中に Esc で開くメニュー。続ける、セーブ、設定、タイトルに戻る、ゲームをやめる
// 1人で遊んでいるときは時間を止める。ホストのときは止めない(試作4で仲間が入るため)
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    enum Page { Main, Settings, QuitToTitle, QuitGame }
    Page page;
    bool craftWasOpen;   // Esc でクラフト画面を閉じたフレームに、メニューまで開かないようにする

    void Update()
    {
        var pc = PlayerController.Instance;
        if (pc == null) return;
        if (GInput.EscapeDown() && !craftWasOpen)
        {
            if (!IsOpen) SetOpen(true);
            else if (page != Page.Main) page = Page.Main;
            else SetOpen(false);
        }
        if (IsOpen) pc.uiOpen = true;
    }

    void LateUpdate()
    {
        var pc = PlayerController.Instance;
        var craft = pc != null ? pc.GetComponent<Crafting>() : null;
        craftWasOpen = craft != null && craft.IsOpen;
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        page = Page.Main;
        var pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.uiOpen = open;
            if (!open) pc.SetCursorLock(true);
        }
        Time.timeScale = open && !Session.Host ? 0f : 1f;
    }

    void OnDestroy()
    {
        if (IsOpen) { IsOpen = false; Time.timeScale = 1f; }
    }

    void OnGUI()
    {
        if (!IsOpen) return;
        GUI.depth = -10;   // HUD より手前に出す
        float u = MenuUI.U;
        float W = Screen.width, H = Screen.height;
        MenuUI.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.6f));

        if (page == Page.Settings)
        {
            if (MenuUI.DrawSettings(W, H)) page = Page.Main;
            return;
        }

        float cx = W / 2f, bw = 520 * u, bh = 70 * u, gap = 16 * u;
        float y = 220 * u;
        var pc = PlayerController.Instance;
        var health = pc != null ? pc.GetComponent<Health>() : null;
        bool alive = health != null && !health.IsDead;

        if (page == Page.Main)
        {
            MenuUI.Label(new Rect(0, 100 * u, W, 100 * u), "PAUSED", 80 * u, Color.white, TextAnchor.MiddleCenter);
            if (Session.Host)
                MenuUI.Label(new Rect(0, 180 * u, W, 40 * u), "Hosting: the game keeps running", 24 * u, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleCenter);
            y += 30 * u;
            if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "RESUME")) SetOpen(false);
            y += bh + gap;
            if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "SAVE GAME (slot " + Session.Slot + ")", alive)) SaveSystem.Save(Session.Slot);
            y += bh + gap;
            if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "SETTINGS")) page = Page.Settings;
            y += bh + gap;
            if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "QUIT TO TITLE")) page = Page.QuitToTitle;
            y += bh + gap;
            if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "QUIT GAME")) page = Page.QuitGame;
            return;
        }

        // やめる前に、セーブするか聞く
        bool toTitle = page == Page.QuitToTitle;
        MenuUI.Label(new Rect(0, 140 * u, W, 120 * u), (toTitle ? "Quit to title?" : "Quit the game?") + (alive ? "\nUnsaved progress will be lost." : ""),
            40 * u, Color.white, TextAnchor.MiddleCenter);
        y += 80 * u;
        if (alive && MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "SAVE AND QUIT")) { SaveSystem.Save(Session.Slot); Leave(toTitle); }
        if (alive) y += bh + gap;
        if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "QUIT WITHOUT SAVING")) Leave(toTitle);
        y += bh + gap;
        if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "CANCEL")) page = Page.Main;
    }

    void Leave(bool toTitle)
    {
        IsOpen = false;
        Time.timeScale = 1f;
        if (toTitle) { GameBootstrap.QuitToTitle(); return; }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

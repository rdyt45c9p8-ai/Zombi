using UnityEngine;

// タイトル画面(ロビー)。シングルプレイ、マルチプレイ、ゲームをロード、設定を選ぶ
// マルチプレイは画面だけ先に作ってある。人が入れるようになるのは試作4(今はホストを選ぶと1人で始まる)
// 見た目は仮(暗い背景に字とボタン)
public class MainMenu : MonoBehaviour
{
    enum Screen { Main, Single, Multi, Host, Join, Load, NewGame, Settings, Confirm }

    Screen screen = Screen.Main;
    Screen confirmBack;
    string confirmText;
    System.Action confirmYes;
    string message;              // 画面の下に出す一言
    bool hosting;                // マルチプレイのホストとして始めるか
    SaveData[] slots = new SaveData[SaveSystem.Slots + 1];
    string joinAddress = "127.0.0.1", joinPort = "7777";

    public static MainMenu Show()
    {
        var go = new GameObject("[MainMenu]");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.1f);
        cam.cullingMask = 0;   // 何も映さない(背景の色だけ)
        return go.AddComponent<MainMenu>();
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 1; i <= SaveSystem.Slots; i++) slots[i] = SaveSystem.Peek(i);
    }

    void Go(Screen s)
    {
        screen = s;
        message = null;
        Refresh();
    }

    void Ask(string text, System.Action yes)
    {
        confirmBack = screen;
        confirmText = text;
        confirmYes = yes;
        screen = Screen.Confirm;
    }

    void Begin(int slot, SaveData data)
    {
        Session.Slot = slot;
        Session.Host = hosting;
        GameBootstrap.StartGame(data);
    }

    void OnGUI()
    {
        float u = MenuUI.U;
        float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
        float cx = W / 2f, bw = 560 * u, bh = 72 * u, gap = 18 * u;

        // 背景の飾り(仮)
        MenuUI.Fill(new Rect(0, H * 0.62f, W, H * 0.38f), new Color(0.12f, 0.06f, 0.05f, 0.6f));

        if (screen == Screen.Settings)
        {
            if (MenuUI.DrawSettings(W, H)) Go(Screen.Main);
            return;
        }

        MenuUI.Label(new Rect(0, 90 * u, W, 130 * u), "ZOMBIE SURVIVAL", 110 * u, new Color(0.85f, 0.15f, 0.1f), TextAnchor.MiddleCenter);
        MenuUI.Label(new Rect(0, 215 * u, W, 50 * u), "Prototype 2", 30 * u, new Color(0.8f, 0.8f, 0.8f), TextAnchor.MiddleCenter);

        float y = 330 * u;
        switch (screen)
        {
            case Screen.Main:
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "MULTIPLAYER")) Go(Screen.Multi);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "SINGLE PLAYER")) { hosting = false; Go(Screen.Single); }
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "LOAD GAME")) { hosting = false; Go(Screen.Load); }
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "SETTINGS")) Go(Screen.Settings);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "QUIT GAME")) Ask("Quit the game?", Quit);
                break;

            case Screen.Single:
            {
                int last = SaveSystem.LatestSlot();
                MenuUI.Label(new Rect(0, y, W, 50 * u), "SINGLE PLAYER", 40 * u, Color.white, TextAnchor.MiddleCenter);
                y += 70 * u;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "CONTINUE", last > 0)) Begin(last, slots[last]);
                if (last > 0)
                    MenuUI.Label(new Rect(0, y + bh, W, 40 * u), "Slot " + last + ":  " + SaveSystem.Describe(slots[last]), 22 * u, new Color(0.75f, 0.8f, 0.85f), TextAnchor.MiddleCenter);
                y += bh + gap + 40 * u;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "NEW GAME")) Go(Screen.NewGame);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "LOAD GAME")) Go(Screen.Load);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "BACK")) Go(Screen.Main);
                break;
            }

            case Screen.Multi:
                MenuUI.Label(new Rect(0, y, W, 50 * u), "MULTIPLAYER (CO-OP)", 40 * u, Color.white, TextAnchor.MiddleCenter);
                y += 70 * u;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "HOST GAME")) Go(Screen.Host);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "JOIN GAME")) Go(Screen.Join);
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "BACK")) Go(Screen.Main);
                y += bh + gap;
                MenuUI.Label(new Rect(cx - 500 * u, y, 1000 * u, 90 * u),
                    "Online co-op (2-4 players) is coming in Prototype 4.\nFor now, hosting starts the game with only you.", 24 * u, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleCenter);
                break;

            case Screen.Host:
            {
                MenuUI.Label(new Rect(0, y, W, 50 * u), "HOST GAME", 40 * u, Color.white, TextAnchor.MiddleCenter);
                y += 70 * u;
                float lw = 260 * u;
                MenuUI.Label(new Rect(cx - bw / 2f, y, lw, bh), "Name", 28 * u, Color.white);
                Settings.PlayerName = MenuUI.TextField(new Rect(cx - bw / 2f + lw, y + 10 * u, bw - lw, bh - 20 * u), Settings.PlayerName, 16);
                y += bh + gap;
                MenuUI.Label(new Rect(cx - bw / 2f, y, lw, bh), "Max players", 28 * u, Color.white);
                for (int n = 2; n <= 4; n++)
                {
                    Rect r = new Rect(cx - bw / 2f + lw + (n - 2) * 100 * u, y + 6 * u, 90 * u, bh - 12 * u);
                    if (MenuUI.Button(r, (Session.MaxPlayers == n ? "[" + n + "]" : n.ToString()))) Session.MaxPlayers = n;
                }
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "NEW GAME")) { hosting = true; Go(Screen.NewGame); }
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "LOAD GAME")) { hosting = true; Go(Screen.Load); }
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "BACK")) { Settings.Save(); Go(Screen.Multi); }
                break;
            }

            case Screen.Join:
            {
                MenuUI.Label(new Rect(0, y, W, 50 * u), "JOIN GAME", 40 * u, Color.white, TextAnchor.MiddleCenter);
                y += 70 * u;
                float lw = 260 * u;
                MenuUI.Label(new Rect(cx - bw / 2f, y, lw, bh), "Name", 28 * u, Color.white);
                Settings.PlayerName = MenuUI.TextField(new Rect(cx - bw / 2f + lw, y + 10 * u, bw - lw, bh - 20 * u), Settings.PlayerName, 16);
                y += bh + gap;
                MenuUI.Label(new Rect(cx - bw / 2f, y, lw, bh), "Address", 28 * u, Color.white);
                joinAddress = MenuUI.TextField(new Rect(cx - bw / 2f + lw, y + 10 * u, bw - lw, bh - 20 * u), joinAddress, 64);
                y += bh + gap;
                MenuUI.Label(new Rect(cx - bw / 2f, y, lw, bh), "Port", 28 * u, Color.white);
                joinPort = MenuUI.TextField(new Rect(cx - bw / 2f + lw, y + 10 * u, bw - lw, bh - 20 * u), joinPort, 5);
                y += bh + gap;
                // 仮: まだつなぐ仕組みがない(試作4で作る)
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "JOIN")) message = "Can't join yet: online play is not built yet (Prototype 4).";
                y += bh + gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "BACK")) { Settings.Save(); Go(Screen.Multi); }
                break;
            }

            case Screen.Load:
            case Screen.NewGame:
            {
                bool load = screen == Screen.Load;
                MenuUI.Label(new Rect(0, y, W, 50 * u), (load ? "LOAD GAME" : "NEW GAME - choose a slot") + (hosting ? "  (HOST)" : ""), 40 * u, Color.white, TextAnchor.MiddleCenter);
                y += 70 * u;
                float rw = Mathf.Min(W - 60 * u, 1300 * u), rx = cx - rw / 2f;
                for (int i = 1; i <= SaveSystem.Slots; i++)
                {
                    int slot = i;
                    SaveData d = slots[slot];
                    MenuUI.Fill(new Rect(rx, y, rw, bh + 20 * u), new Color(0f, 0f, 0f, 0.45f));
                    MenuUI.Label(new Rect(rx + 20 * u, y, 160 * u, bh + 20 * u), "SLOT " + slot, 32 * u, new Color(1f, 0.8f, 0.4f));
                    MenuUI.Label(new Rect(rx + 180 * u, y, rw - 600 * u, bh + 20 * u), SaveSystem.Describe(d), 24 * u, Color.white);
                    Rect b1 = new Rect(rx + rw - 410 * u, y + 10 * u, 190 * u, bh), b2 = new Rect(rx + rw - 210 * u, y + 10 * u, 190 * u, bh);
                    if (load)
                    {
                        if (MenuUI.Button(b1, "LOAD", d != null)) Begin(slot, d);
                        if (MenuUI.Button(b2, "DELETE", d != null))
                            Ask("Delete slot " + slot + "?", () => { SaveSystem.Delete(slot); Refresh(); });
                    }
                    else
                    {
                        if (d == null) { if (MenuUI.Button(b2, "START")) Begin(slot, null); }
                        else if (MenuUI.Button(b2, "OVERWRITE"))
                            Ask("Start a new game in slot " + slot + "?\nThe old save will be replaced when you save.", () => Begin(slot, null));
                    }
                    y += bh + 30 * u;
                }
                y += gap;
                if (MenuUI.Button(MenuUI.Row(cx, y, bw, bh), "BACK")) Go(hosting ? Screen.Host : Screen.Main);
                break;
            }

            case Screen.Confirm:
                MenuUI.Label(new Rect(0, y, W, 120 * u), confirmText, 36 * u, Color.white, TextAnchor.MiddleCenter);
                y += 150 * u;
                if (MenuUI.Button(new Rect(cx - bw / 2f, y, bw / 2f - 10 * u, bh), "YES"))
                {
                    var yes = confirmYes;
                    screen = confirmBack;
                    if (yes != null) yes();
                }
                if (MenuUI.Button(new Rect(cx + 10 * u, y, bw / 2f - 10 * u, bh), "NO")) screen = confirmBack;
                break;
        }

        if (!string.IsNullOrEmpty(message))
            MenuUI.Label(new Rect(0, H - 150 * u, W, 60 * u), message, 28 * u, new Color(1f, 0.6f, 0.4f), TextAnchor.MiddleCenter);
        MenuUI.Label(new Rect(20 * u, H - 50 * u, W, 40 * u), "Saves: " + Application.persistentDataPath, 18 * u, new Color(1f, 1f, 1f, 0.35f));
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

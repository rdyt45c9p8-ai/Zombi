using UnityEngine;

// メニュー画面の部品(ボタン、スライダーなど)と、設定画面。OnGUI の中から使う
// タイトル画面(MainMenu)と一時停止メニュー(PauseMenu)の両方で使う。見た目は仮
public static class MenuUI
{
    static GUIStyle btn, lbl, field;
    static Vector2 scroll;
    static Font jp;

    // 日本語の字が出るフォント(パソコンに入っているものを使う。仮)
    public static Font JpFont
    {
        get
        {
            if (jp == null) jp = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS UI Gothic", "MS Gothic" }, 32);
            return jp;
        }
    }

    // 画面の大きさと、設定の「字の大きさ」に合わせた倍率
    public static float U { get { return Screen.height / 1080f * Settings.UiScale; } }

    static void Ensure()
    {
        if (btn != null) return;
        btn = new GUIStyle(GUI.skin.button);
        btn.fontStyle = FontStyle.Bold;
        btn.font = JpFont;
        lbl = new GUIStyle(GUI.skin.label);
        lbl.fontStyle = FontStyle.Bold;
        lbl.wordWrap = true;
        lbl.font = JpFont;
        field = new GUIStyle(GUI.skin.textField);
        field.alignment = TextAnchor.MiddleLeft;
        field.font = JpFont;
    }

    public static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Label(Rect r, string text, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft)
    {
        Ensure();
        lbl.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
        lbl.alignment = a;
        lbl.normal.textColor = c;
        GUI.Label(r, text, lbl);
    }

    public static bool Button(Rect r, string text, bool enabled = true)
    {
        Ensure();
        btn.fontSize = Mathf.Max(8, Mathf.RoundToInt(28 * U));
        bool old = GUI.enabled;
        GUI.enabled = enabled;
        bool pressed = GUI.Button(r, text, btn);
        GUI.enabled = old;
        return pressed;
    }

    public static string TextField(Rect r, string text, int maxLen)
    {
        Ensure();
        field.fontSize = Mathf.Max(8, Mathf.RoundToInt(26 * U));
        return GUI.TextField(r, text ?? "", maxLen, field);
    }

    // 画面の真ん中に、縦に並んだボタンを置く場所
    public static Rect Row(float centerX, float y, float w, float h) { return new Rect(centerX - w / 2f, y, w, h); }

    // ---------------- 設定画面 ----------------

    // 設定画面を描く。「BACK」が押されたら true を返す
    public static bool DrawSettings(float W, float H)
    {
        float u = U;
        float pw = Mathf.Min(W - 40 * u, 1150 * u), ph = H - 120 * u;
        float px = (W - pw) / 2f, py = 60 * u;
        Fill(new Rect(px, py, pw, ph), new Color(0.05f, 0.06f, 0.07f, 0.92f));
        Label(new Rect(px, py + 10 * u, pw, 60 * u), "設定", 46 * u, Color.white, TextAnchor.MiddleCenter);

        float rowH = 56 * u;
        float contentH = 30 * rowH;
        Rect view = new Rect(px + 20 * u, py + 80 * u, pw - 40 * u, ph - 170 * u);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 24 * u, contentH));
        float w = view.width - 30 * u;
        float y = 0f;
        bool changed = false;

        Section(ref y, w, "音");
        changed |= Slider(ref y, w, "全体の音量", ref Settings.MasterVolume, 0f, 1f, Mathf.RoundToInt(Settings.MasterVolume * 100) + "%");
        changed |= Slider(ref y, w, "効果音の音量", ref Settings.EffectsVolume, 0f, 1f, Mathf.RoundToInt(Settings.EffectsVolume * 100) + "%");

        Section(ref y, w, "画面");
        changed |= Slider(ref y, w, "字の大きさ", ref Settings.UiScale, 0.8f, 1.3f, Mathf.RoundToInt(Settings.UiScale * 100) + "%");
        changed |= Slider(ref y, w, "視野の広さ", ref Settings.Fov, 60f, 100f, Mathf.RoundToInt(Settings.Fov).ToString());
        changed |= Slider(ref y, w, "見える距離", ref Settings.ViewDistance, 300f, 800f, Mathf.RoundToInt(Settings.ViewDistance) + " m");
        string[] q = QualitySettings.names;
        int qi = Settings.Quality >= 0 && Settings.Quality < q.Length ? Settings.Quality : QualitySettings.GetQualityLevel();
        int nqi = Choice(ref y, w, "画質", q, qi);
        if (nqi != qi) { Settings.Quality = nqi; changed = true; }
        changed |= Toggle(ref y, w, "フルスクリーン", ref Settings.Fullscreen);
        changed |= Toggle(ref y, w, "垂直同期(VSync)", ref Settings.VSync);
        string[] fpsNames = new string[Settings.FpsChoices.Length];
        int fi = 0;
        for (int i = 0; i < fpsNames.Length; i++)
        {
            fpsNames[i] = Settings.FpsChoices[i] == 0 ? "制限なし" : Settings.FpsChoices[i] + " FPS";
            if (Settings.FpsChoices[i] == Settings.FpsLimit) fi = i;
        }
        int nfi = Choice(ref y, w, "フレームレートの上限", fpsNames, fi);
        if (nfi != fi) { Settings.FpsLimit = Settings.FpsChoices[nfi]; changed = true; }
        changed |= Toggle(ref y, w, "FPSを表示", ref Settings.ShowFps);

        Section(ref y, w, "操作");
        changed |= Slider(ref y, w, "マウスの感度", ref Settings.MouseSensitivity, 0.2f, 3f, Settings.MouseSensitivity.ToString("0.00"));
        changed |= Slider(ref y, w, "覗いたときの感度", ref Settings.AimSensitivity, 0.3f, 1.5f, Mathf.RoundToInt(Settings.AimSensitivity * 100) + "%");
        changed |= Toggle(ref y, w, "上下を逆にする", ref Settings.InvertY);

        Section(ref y, w, "オンライン");
        Label(new Rect(0, y, w * 0.45f, rowH), "プレイヤーの名前", 26 * u, Color.white);
        string nm = TextField(new Rect(w * 0.47f, y + 8 * u, w * 0.45f, rowH - 16 * u), Settings.PlayerName, 16);
        if (nm != Settings.PlayerName) Settings.PlayerName = nm;
        y += rowH;

        Section(ref y, w, "キー");
        string[] keys =
        {
            "WASD 移動   Shift 走る   Space ジャンプ   C しゃがむ   V 一人称/三人称",
            "左クリック 撃つ   右クリック 覗く   R リロード   1~6 かホイール 武器",
            "E 拾う   E長押し 探す   F 食べる   G 飲む",
            "Tab クラフト   B 建築(1~4 で選ぶ、ホイールで回す)   M 地図   Esc メニュー",
        };
        foreach (var k in keys) { Label(new Rect(0, y, w, rowH * 0.8f), k, 22 * u, new Color(0.8f, 0.85f, 0.9f)); y += rowH * 0.8f; }

        GUI.EndScrollView();
        if (changed) Settings.Apply();

        float by = py + ph - 80 * u;
        if (Button(new Rect(px + 30 * u, by, 360 * u, 60 * u), "最初の設定に戻す")) Settings.ResetToDefaults();
        if (Button(new Rect(px + pw - 330 * u, by, 300 * u, 60 * u), "もどる"))
        {
            Settings.Save();
            return true;
        }
        return false;
    }

    static void Section(ref float y, float w, string name)
    {
        float u = U;
        y += 10 * u;
        Label(new Rect(0, y, w, 40 * u), name, 28 * u, new Color(1f, 0.8f, 0.4f));
        Fill(new Rect(0, y + 40 * u, w, 2 * u), new Color(1f, 0.8f, 0.4f, 0.5f));
        y += 48 * u;
    }

    static bool Slider(ref float y, float w, string name, ref float v, float min, float max, string valueText)
    {
        float u = U, h = 56 * u;
        Label(new Rect(0, y, w * 0.45f, h), name, 26 * u, Color.white);
        float nv = GUI.HorizontalSlider(new Rect(w * 0.47f, y + h / 2f - 6 * u, w * 0.38f, 20 * u), v, min, max);
        Label(new Rect(w * 0.87f, y, w * 0.13f, h), valueText, 24 * u, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleRight);
        y += h;
        if (Mathf.Abs(nv - v) < 0.0001f) return false;
        v = nv;
        return true;
    }

    static bool Toggle(ref float y, float w, string name, ref bool v)
    {
        float u = U, h = 56 * u;
        Label(new Rect(0, y, w * 0.45f, h), name, 26 * u, Color.white);
        bool pressed = Button(new Rect(w * 0.47f, y + 8 * u, 200 * u, h - 16 * u), v ? "オン" : "オフ");
        y += h;
        if (!pressed) return false;
        v = !v;
        return true;
    }

    // < と > で選ぶ
    static int Choice(ref float y, float w, string name, string[] options, int index)
    {
        float u = U, h = 56 * u;
        Label(new Rect(0, y, w * 0.45f, h), name, 26 * u, Color.white);
        if (options == null || options.Length == 0) { y += h; return index; }
        index = Mathf.Clamp(index, 0, options.Length - 1);
        if (Button(new Rect(w * 0.47f, y + 8 * u, 60 * u, h - 16 * u), "<")) index = (index + options.Length - 1) % options.Length;
        Label(new Rect(w * 0.47f + 70 * u, y, w * 0.3f, h), options[index], 24 * u, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleCenter);
        if (Button(new Rect(w * 0.47f + 80 * u + w * 0.3f, y + 8 * u, 60 * u, h - 16 * u), ">")) index = (index + 1) % options.Length;
        y += h;
        return index;
    }
}

using UnityEngine;

// 簡易HUD(OnGUI。どの描画パイプラインでも動く)
public class GameHUD : MonoBehaviour
{
    static string toast = "";
    static float toastEnd, hitEnd, dmgEnd;
    static bool hitHead;

    public static void Toast(string s, float duration = 2.5f) { toast = s; toastEnd = Time.time + duration; }
    public static void ShowHit(bool head) { hitEnd = Time.time + 0.15f; hitHead = head; }
    public static void DamageFlash() { dmgEnd = Time.time + 0.4f; }

    Health health;
    WeaponSystem ws;
    Inventory inv;
    Crafting craft;
    BuildSystem build;
    Survival sv;
    Looting loot;
    bool showMap;
    float fpsSmooth = 60f;
    Vector2 craftScroll;

    // 入力は Update で読む(OnGUI は1フレームに何回も呼ばれるため)
    void Update()
    {
        if (GInput.MapToggleDown() && !PauseMenu.IsOpen) showMap = !showMap;
    }
    GUIStyle style, buttonStyle;
    static Texture2D scopeTex;

    void OnGUI()
    {
        var pc = PlayerController.Instance;
        var gm = GameManager.I;
        if (pc == null || gm == null) return;
        if (health == null) health = pc.GetComponent<Health>();
        if (ws == null) ws = pc.GetComponent<WeaponSystem>();
        if (inv == null) inv = pc.GetComponent<Inventory>();
        if (craft == null) craft = pc.GetComponent<Crafting>();
        if (build == null) build = pc.GetComponent<BuildSystem>();
        if (sv == null) sv = pc.GetComponent<Survival>();
        if (loot == null) loot = pc.GetComponent<Looting>();
        if (health == null || ws == null || ws.weapons == null || inv == null || craft == null || build == null || sv == null || loot == null) return;

        float u = Screen.height / 1080f * Settings.UiScale;
        float W = Screen.width, H = Screen.height;
        if (style == null) { style = new GUIStyle(GUI.skin.label); style.fontStyle = FontStyle.Bold; style.font = MenuUI.JpFont; }

        // ダメージ時の赤フラッシュ
        if (Time.time < dmgEnd) Fill(new Rect(0, 0, W, H), new Color(0.8f, 0f, 0f, Mathf.Clamp01((dmgEnd - Time.time) / 0.4f) * 0.35f));

        // スコープを覗いているとき
        if (ws.Scoped && !health.IsDead) DrawScope(W, H, u);

        // 照準(覗いているときは照準器を使うので、小さな点だけにする。仮)
        bool aiming = ws.AimAmount > 0.6f;
        if (aiming && !ws.Scoped && pc.CursorLocked && !health.IsDead)
            Fill(new Rect(W / 2f - 2f * u, H / 2f - 2f * u, 4f * u, 4f * u), new Color(1f, 0.3f, 0.2f, 0.9f));
        if (!aiming && pc.CursorLocked && !health.IsDead)
        {
            Color c = Time.time < hitEnd ? (hitHead ? new Color(1f, 0.85f, 0.1f) : new Color(1f, 0.2f, 0.2f)) : new Color(1f, 1f, 1f, 0.85f);
            float gap = (Time.time < hitEnd ? 10f : 7f) * u, len = 11f * u, th = 2.5f * u;
            float cx = W / 2f, cy = H / 2f;
            Fill(new Rect(cx - gap - len, cy - th / 2, len, th), c);
            Fill(new Rect(cx + gap, cy - th / 2, len, th), c);
            Fill(new Rect(cx - th / 2, cy - gap - len, th, len), c);
            Fill(new Rect(cx - th / 2, cy + gap, th, len), c);
        }

        // 体力バー
        Fill(new Rect(40 * u, H - 90 * u, 400 * u, 34 * u), new Color(0, 0, 0, 0.6f));
        float frac = Mathf.Clamp01(health.current / health.max);
        Fill(new Rect(44 * u, H - 86 * u, 392 * u * frac, 26 * u), Color.Lerp(new Color(0.8f, 0.1f, 0.1f), new Color(0.2f, 0.8f, 0.2f), frac));
        Label(new Rect(40 * u, H - 135 * u, 400 * u, 40 * u), "HP " + Mathf.CeilToInt(health.current), Color.white, 30 * u, TextAnchor.MiddleLeft);

        // スタミナ(体力バーのすぐ下)、空腹とのどの渇き(上)、感染
        Fill(new Rect(44 * u, H - 52 * u, 392 * u, 8 * u), new Color(0, 0, 0, 0.6f));
        Fill(new Rect(44 * u, H - 52 * u, 392 * u * Mathf.Clamp01(sv.stamina / sv.max), 8 * u), sv.CanSprint ? new Color(0.95f, 0.85f, 0.3f) : new Color(0.6f, 0.5f, 0.3f));
        Bar(new Rect(40 * u, H - 175 * u, 195 * u, 28 * u), "食べ物", sv.hunger / sv.max, Inventory.Colors[(int)Res.Food], u);
        Bar(new Rect(245 * u, H - 175 * u, 195 * u, 28 * u), "水", sv.thirst / sv.max, Inventory.Colors[(int)Res.Water], u);
        float sx = 40f;
        if (sv.bleeding)
        {
            Label(new Rect(sx * u, H - 215 * u, 200 * u, 36 * u), "出血中", new Color(1f, 0.25f, 0.2f), 28 * u, TextAnchor.MiddleLeft);
            sx += 180f;
        }
        if (sv.infected)
            Label(new Rect(sx * u, H - 215 * u, 200 * u, 36 * u), "感染中", new Color(0.5f, 1f, 0.3f), 28 * u, TextAnchor.MiddleLeft);

        // 見つかっているか(歩き回るゾンビに追われていると SPOTTED)、しゃがんでいるか
        if (ZombieAI.RoamersHunting() > 0)
            Label(new Rect(40 * u, H - 255 * u, 400 * u, 36 * u), "見つかった!", new Color(1f, 0.3f, 0.2f), 28 * u, TextAnchor.MiddleLeft);
        else if (pc.IsCrouching)
            Label(new Rect(40 * u, H - 255 * u, 400 * u, 36 * u), "しゃがみ中(見つかりにくい)", new Color(0.7f, 0.85f, 0.75f), 24 * u, TextAnchor.MiddleLeft);

        // 武器・弾
        var w = ws.Current;
        Label(new Rect(W - 440 * u, H - 150 * u, 400 * u, 44 * u), w.name + "  [" + (ws.current + 1) + "]", Color.white, 32 * u, TextAnchor.MiddleRight);
        string atts = "";
        for (int k = 0; k < WeaponAttachments.Count; k++)
            if (w.att[k]) atts += (atts.Length > 0 ? " + " : "") + WeaponAttachments.Short[k];
        if (atts.Length > 0)
            Label(new Rect(W - 640 * u, H - 186 * u, 600 * u, 34 * u), atts, new Color(0.6f, 0.9f, 1f), 22 * u, TextAnchor.MiddleRight);
        string ammo = w.kind == WeaponSystem.Kind.Ranged ? w.ammoInMag + " / " + w.reserve : "-";
        if (ws.Reloading) ammo = "リロード中";
        Label(new Rect(W - 440 * u, H - 100 * u, 400 * u, 60 * u), ammo, new Color(1f, 0.9f, 0.5f), 48 * u, TextAnchor.MiddleRight);

        // ウェーブ情報
        string info = "ウェーブ " + gm.Wave + "    倒した数 " + gm.Kills;
        Label(new Rect(40 * u, 30 * u, 700 * u, 44 * u), info, Color.white, 32 * u, TextAnchor.MiddleLeft);
        string zs = gm.InBreak ? "次のウェーブまで " + Mathf.CeilToInt(gm.BreakRemaining) + "秒" : "残りのゾンビ: " + (ZombieAI.Alive + gm.ToSpawn);
        Label(new Rect(40 * u, 74 * u, 700 * u, 40 * u), zs, new Color(1f, 0.8f, 0.6f), 26 * u, TextAnchor.MiddleLeft);

        // いる場所(地区、座標、向いている方角)
        Vector3 pp = pc.transform.position;
        string[] dirs = { "北", "北東", "東", "南東", "南", "南西", "西", "北西" };
        string facing = dirs[Mathf.RoundToInt(Mathf.Repeat(pc.transform.eulerAngles.y, 360f) / 45f) % 8];
        Label(new Rect(40 * u, 112 * u, 900 * u, 36 * u),
            WorldGen.ZoneNames[(int)WorldGen.ZoneAt(pp)] + "   " + Mathf.RoundToInt(pp.x) + ", " + Mathf.RoundToInt(pp.z) + "   向き " + facing + "   [M] 地図",
            new Color(0.8f, 0.9f, 1f), 22 * u, TextAnchor.MiddleLeft);

        // 持っている資材
        for (int i = 0; i < Inventory.Count; i++)
        {
            Rect r = new Rect(W - (40 + 160 * (Inventory.Count - i)) * u, 30 * u, 150 * u, 40 * u);
            Fill(new Rect(r.x, r.y, 8 * u, r.height), Inventory.Colors[i]);
            Label(new Rect(r.x + 14 * u, r.y, r.width - 14 * u, r.height), Inventory.Names[i] + " " + inv.amounts[i], Color.white, 24 * u, TextAnchor.MiddleLeft);
        }

        // 拾えるものが近くにあるとき
        if (inv.Nearest != null && !craft.IsOpen && !health.IsDead)
            Label(new Rect(0, H / 2 + 50 * u, W, 40 * u),
                "[E] 拾う: " + Inventory.Names[(int)inv.Nearest.type] + " x" + inv.Nearest.amount,
                new Color(1f, 0.95f, 0.6f), 28 * u, TextAnchor.MiddleCenter);

        // 探せる場所(車や木箱)が近くにあるとき
        if (loot.Target != null && !craft.IsOpen && !health.IsDead)
        {
            Label(new Rect(0, H / 2 + 50 * u, W, 40 * u), "[E長押し] 探す: " + loot.Target.label,
                new Color(1f, 0.95f, 0.6f), 28 * u, TextAnchor.MiddleCenter);
            if (loot.Progress > 0f)
            {
                Rect pr = new Rect(W / 2f - 150 * u, H / 2 + 95 * u, 300 * u, 14 * u);
                Fill(pr, new Color(0, 0, 0, 0.6f));
                Fill(new Rect(pr.x + 2 * u, pr.y + 2 * u, (pr.width - 4 * u) * Mathf.Clamp01(loot.Progress), pr.height - 4 * u), new Color(1f, 0.85f, 0.3f));
            }
        }

        // 地図
        if (showMap && !health.IsDead) DrawMap(pc, u, W, H);

        // クラフト画面
        if (craft.IsOpen && !health.IsDead) DrawCraft(u, W, H);

        // 建築モード
        if (build.Active && !health.IsDead) DrawBuild(u, W, H);

        // お知らせ
        if (Time.time < toastEnd)
            Label(new Rect(0, 160 * u, W, 60 * u), toast, new Color(1f, 0.95f, 0.6f), 40 * u, TextAnchor.MiddleCenter);

        // 操作説明(最初の20秒)
        if (Time.time - gm.StartTime < 20f)
        {
            Label(new Rect(0, H - 78 * u, W, 34 * u),
                "WASD 移動 / Shift 走る / Space ジャンプ / 左クリック 攻撃 / 右クリック 覗く / R リロード / 1~6 かホイール 武器",
                new Color(1f, 1f, 1f, 0.8f), 22 * u, TextAnchor.MiddleCenter);
            Label(new Rect(0, H - 46 * u, W, 34 * u),
                "E 拾う / E長押し 探す / C しゃがむ / F 食べる / G 飲む / Tab クラフト / B 建築 / M 地図 / V 視点 / Esc メニュー",
                new Color(1f, 1f, 1f, 0.8f), 22 * u, TextAnchor.MiddleCenter);
        }

        // ゲームオーバー
        if (health.IsDead)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            Label(new Rect(0, H / 2 - 120 * u, W, 120 * u), "死んでしまった", new Color(0.9f, 0.1f, 0.1f), 100 * u, TextAnchor.MiddleCenter);
            Label(new Rect(0, H / 2, W, 60 * u), "ウェーブ " + gm.Wave + "   倒した数 " + gm.Kills, Color.white, 40 * u, TextAnchor.MiddleCenter);
            Label(new Rect(0, H / 2 + 70 * u, W, 60 * u), "R  新しいゲーム     Esc  メニュー", new Color(1f, 0.9f, 0.5f), 36 * u, TextAnchor.MiddleCenter);
        }

        // FPS(設定で出す)
        if (Settings.ShowFps)
        {
            fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            Label(new Rect(W - 220 * u, 8 * u, 200 * u, 30 * u), Mathf.RoundToInt(fpsSmooth) + " FPS", Color.yellow, 22 * u, TextAnchor.MiddleRight);
        }
    }

    // 地図(M): 地区の色と太い道。白い点が自分、短い線が向いている方向
    void DrawMap(PlayerController pc, float u, float W, float H)
    {
        float size = H * 0.78f;
        float x = (W - size) / 2f, y = (H - size) / 2f;
        Fill(new Rect(x - 12 * u, y - 52 * u, size + 24 * u, size + 64 * u), new Color(0f, 0f, 0f, 0.8f));
        Label(new Rect(x, y - 48 * u, size, 40 * u), "地図(4km × 4km。M で閉じる)", Color.white, 26 * u, TextAnchor.MiddleCenter);
        GUI.DrawTexture(new Rect(x, y, size, size), WorldGen.MapTexture());
        Vector3 p = pc.transform.position;
        float px = x + (p.x + WorldGen.Half) / (WorldGen.Half * 2f) * size;
        float py = y + (1f - (p.z + WorldGen.Half) / (WorldGen.Half * 2f)) * size;
        Vector3 f = pc.transform.forward;
        for (int i = 1; i <= 4; i++)
            Fill(new Rect(px + f.x * i * 4f * u - 2f * u, py - f.z * i * 4f * u - 2f * u, 4f * u, 4f * u), new Color(1f, 0.9f, 0.3f));
        Fill(new Rect(px - 5f * u, py - 5f * u, 10f * u, 10f * u), Color.white);
        // 地区の色の説明
        string[] names = WorldGen.ZoneNames;
        Color[] cols =
        {
            new Color(0.35f, 0.35f, 0.38f), new Color(0.48f, 0.48f, 0.5f), new Color(0.45f, 0.58f, 0.38f),
            new Color(0.75f, 0.62f, 0.35f), new Color(0.6f, 0.66f, 0.38f), new Color(0.2f, 0.38f, 0.18f),
        };
        for (int i = 0; i < names.Length; i++)
        {
            Rect r = new Rect(x + size + 24 * u, y + i * 34 * u, 200 * u, 30 * u);
            Fill(new Rect(r.x, r.y + 6 * u, 18 * u, 18 * u), cols[i]);
            Label(new Rect(r.x + 26 * u, r.y, r.width, r.height), names[i], Color.white, 20 * u, TextAnchor.MiddleLeft);
        }
    }

    // 小さな横長のバー(空腹、のどの渇きなど)。少なくなると赤くなる
    void Bar(Rect r, string name, float frac, Color c, float u)
    {
        frac = Mathf.Clamp01(frac);
        Fill(r, new Color(0, 0, 0, 0.6f));
        Color fill = frac < 0.25f ? new Color(0.85f, 0.2f, 0.15f) : c;
        Fill(new Rect(r.x + 3 * u, r.y + 3 * u, (r.width - 6 * u) * frac, r.height - 6 * u), fill);
        Label(new Rect(r.x + 8 * u, r.y, r.width - 8 * u, r.height), name + " " + Mathf.CeilToInt(frac * 100f), Color.white, 18 * u, TextAnchor.MiddleLeft);
    }

    // スコープの画面: 丸の外を黒くして、十字線を引く
    void DrawScope(float W, float H, float u)
    {
        if (scopeTex == null) scopeTex = MakeScopeTexture(256);
        float size = H;
        float x = (W - size) / 2f;
        GUI.DrawTexture(new Rect(x, 0, size, size), scopeTex);
        Fill(new Rect(0, 0, x + 1, H), Color.black);
        Fill(new Rect(x + size - 1, 0, W - x - size + 1, H), Color.black);
        Color line = new Color(0f, 0f, 0f, 0.9f);
        float th = Mathf.Max(1f, 2f * u);
        Fill(new Rect(x, H / 2f - th / 2f, size, th), line);
        Fill(new Rect(W / 2f - th / 2f, 0, th, H), line);
        Fill(new Rect(W / 2f - 3f * u, H / 2f - 3f * u, 6f * u, 6f * u), new Color(0.9f, 0.1f, 0.1f, 0.9f));
    }

    static Texture2D MakeScopeTexture(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        float c = (n - 1) / 2f, r = n * 0.48f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                byte a = (byte)(Mathf.Clamp01((d - r) / 2f) * 255f);   // 丸のふちを少しぼかす
                px[y * n + x] = new Color32(0, 0, 0, a);
            }
        t.SetPixels32(px);
        t.Apply();
        return t;
    }

    void DrawBuild(float u, float W, float H)
    {
        int n = build.pieces.Length;
        float rowH = 40 * u, pw = 620 * u, ph = (60 + n * 40 + 44) * u;
        float px = (W - pw) / 2f, py = H - ph - 100 * u;
        Fill(new Rect(px, py, pw, ph), new Color(0f, 0f, 0f, 0.6f));
        Label(new Rect(px, py + 8 * u, pw, 44 * u), "建築", Color.white, 32 * u, TextAnchor.MiddleCenter);
        for (int i = 0; i < n; i++)
        {
            var p = build.pieces[i];
            bool sel = i == build.Selected;
            bool can = build.CanAfford(i);
            float y = py + (60 + i * 40) * u;
            if (sel) Fill(new Rect(px + 10 * u, y, pw - 20 * u, rowH), new Color(1f, 0.85f, 0.3f, 0.25f));
            Color c = can ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            Label(new Rect(px + 24 * u, y, 280 * u, rowH), (i + 1) + "  " + p.name, c, 24 * u, TextAnchor.MiddleLeft);
            Label(new Rect(px + 300 * u, y, 300 * u, rowH), BuildSystem.CostText(p),
                can ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.4f, 0.7f), 20 * u, TextAnchor.MiddleLeft);
        }
        Label(new Rect(px, py + ph - 40 * u, pw, 34 * u), "1~4 選ぶ / 左クリック 置く / ホイール 回す / B 終わる",
            new Color(1f, 1f, 1f, 0.7f), 20 * u, TextAnchor.MiddleCenter);
    }

    void DrawCraft(float u, float W, float H)
    {
        int n = craft.recipes.Length;
        float rowH = 56 * u, pw = Mathf.Min(1020 * u, W - 20 * u);
        float listH = n * rowH;
        float ph = Mathf.Min((110 + 30) * u + listH, H - 40 * u);
        float px = (W - pw) / 2f, py = (H - ph) / 2f;
        Fill(new Rect(px, py, pw, ph), new Color(0f, 0f, 0f, 0.78f));
        Label(new Rect(px, py + 15 * u, pw, 50 * u), "クラフト", Color.white, 40 * u, TextAnchor.MiddleCenter);
        Label(new Rect(px, py + 62 * u, pw, 30 * u), "Tab で閉じる", new Color(1f, 1f, 1f, 0.6f), 20 * u, TextAnchor.MiddleCenter);

        if (buttonStyle == null) { buttonStyle = new GUIStyle(GUI.skin.button); buttonStyle.fontStyle = FontStyle.Bold; buttonStyle.font = MenuUI.JpFont; }
        buttonStyle.fontSize = Mathf.Max(10, (int)(24 * u));

        // 入りきらないときは、ホイールでスクロールできる
        Rect view = new Rect(px, py + 110 * u, pw, ph - 140 * u);
        craftScroll = GUI.BeginScrollView(view, craftScroll, new Rect(0, 0, pw - 24 * u, listH));
        for (int i = 0; i < n; i++)
        {
            var r = craft.recipes[i];
            bool can = craft.CanCraft(i);
            string blocker = craft.Blocker(i);
            float y = i * rowH;
            Color c = can ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            Label(new Rect(30 * u, y, 470 * u, rowH), craft.DisplayName(i), c, 24 * u, TextAnchor.MiddleLeft);
            Label(new Rect(510 * u, y, 320 * u, rowH), blocker ?? Crafting.CostText(r), can ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.4f, 0.7f), 22 * u, TextAnchor.MiddleLeft);
            GUI.enabled = can;
            if (GUI.Button(new Rect(pw - 194 * u, y + 10 * u, 140 * u, rowH - 20 * u), "作る", buttonStyle))
                craft.TryCraft(i);
            GUI.enabled = true;
        }
        GUI.EndScrollView();
    }

    static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void Label(Rect r, string text, Color c, float size, TextAnchor anchor)
    {
        style.fontSize = Mathf.Max(10, (int)size);
        style.alignment = anchor;
        style.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = c;
        GUI.Label(r, text, style);
    }
}

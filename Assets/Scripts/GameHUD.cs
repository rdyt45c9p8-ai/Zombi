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
    GUIStyle style, buttonStyle;

    void OnGUI()
    {
        var pc = PlayerController.Instance;
        var gm = GameManager.I;
        if (pc == null || gm == null) return;
        if (health == null) health = pc.GetComponent<Health>();
        if (ws == null) ws = pc.GetComponent<WeaponSystem>();
        if (inv == null) inv = pc.GetComponent<Inventory>();
        if (craft == null) craft = pc.GetComponent<Crafting>();
        if (health == null || ws == null || ws.weapons == null || inv == null || craft == null) return;

        float u = Screen.height / 1080f;
        float W = Screen.width, H = Screen.height;
        if (style == null) { style = new GUIStyle(GUI.skin.label); style.fontStyle = FontStyle.Bold; }

        // ダメージ時の赤フラッシュ
        if (Time.time < dmgEnd) Fill(new Rect(0, 0, W, H), new Color(0.8f, 0f, 0f, Mathf.Clamp01((dmgEnd - Time.time) / 0.4f) * 0.35f));

        // 照準
        if (pc.CursorLocked && !health.IsDead)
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

        // 武器・弾
        var w = ws.Current;
        Label(new Rect(W - 440 * u, H - 150 * u, 400 * u, 44 * u), w.name + "  [" + (ws.current + 1) + "]", Color.white, 32 * u, TextAnchor.MiddleRight);
        string ammo = w.kind == WeaponSystem.Kind.Ranged ? w.ammoInMag + " / " + w.reserve : "-";
        if (ws.Reloading) ammo = "RELOADING";
        Label(new Rect(W - 440 * u, H - 100 * u, 400 * u, 60 * u), ammo, new Color(1f, 0.9f, 0.5f), 48 * u, TextAnchor.MiddleRight);

        // ウェーブ情報
        string info = "WAVE " + gm.Wave + "    KILLS " + gm.Kills;
        Label(new Rect(40 * u, 30 * u, 700 * u, 44 * u), info, Color.white, 32 * u, TextAnchor.MiddleLeft);
        string zs = gm.InBreak ? "Next wave in " + Mathf.CeilToInt(gm.BreakRemaining) + "s" : "Zombies left: " + (ZombieAI.Alive + gm.ToSpawn);
        Label(new Rect(40 * u, 74 * u, 700 * u, 40 * u), zs, new Color(1f, 0.8f, 0.6f), 26 * u, TextAnchor.MiddleLeft);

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
                "[E] Pick up " + Inventory.Names[(int)inv.Nearest.type] + " x" + inv.Nearest.amount,
                new Color(1f, 0.95f, 0.6f), 28 * u, TextAnchor.MiddleCenter);

        // クラフト画面
        if (craft.IsOpen && !health.IsDead) DrawCraft(u, W, H);

        // お知らせ
        if (Time.time < toastEnd)
            Label(new Rect(0, 160 * u, W, 60 * u), toast, new Color(1f, 0.95f, 0.6f), 40 * u, TextAnchor.MiddleCenter);

        // 操作説明(最初の20秒)
        if (Time.time - gm.StartTime < 20f)
            Label(new Rect(0, H - 50 * u, W, 40 * u),
                "WASD Move / Shift Sprint / Space Jump / LMB Attack / R Reload / 1-6 or Wheel Weapon / E Pick up / Tab Craft / V View / Esc Cursor",
                new Color(1f, 1f, 1f, 0.8f), 22 * u, TextAnchor.MiddleCenter);

        // ゲームオーバー
        if (health.IsDead)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            Label(new Rect(0, H / 2 - 120 * u, W, 120 * u), "YOU DIED", new Color(0.9f, 0.1f, 0.1f), 100 * u, TextAnchor.MiddleCenter);
            Label(new Rect(0, H / 2, W, 60 * u), "Wave " + gm.Wave + "   Kills " + gm.Kills, Color.white, 40 * u, TextAnchor.MiddleCenter);
            Label(new Rect(0, H / 2 + 70 * u, W, 60 * u), "Press R to restart", new Color(1f, 0.9f, 0.5f), 36 * u, TextAnchor.MiddleCenter);
        }
    }

    void DrawCraft(float u, float W, float H)
    {
        int n = craft.recipes.Length;
        float rowH = 64 * u, pw = 860 * u, ph = (110 + n * 64 + 30) * u;
        float px = (W - pw) / 2f, py = (H - ph) / 2f;
        Fill(new Rect(px, py, pw, ph), new Color(0f, 0f, 0f, 0.78f));
        Label(new Rect(px, py + 15 * u, pw, 50 * u), "CRAFT", Color.white, 40 * u, TextAnchor.MiddleCenter);
        Label(new Rect(px, py + 62 * u, pw, 30 * u), "Tab to close", new Color(1f, 1f, 1f, 0.6f), 20 * u, TextAnchor.MiddleCenter);

        if (buttonStyle == null) { buttonStyle = new GUIStyle(GUI.skin.button); buttonStyle.fontStyle = FontStyle.Bold; }
        buttonStyle.fontSize = Mathf.Max(10, (int)(24 * u));

        for (int i = 0; i < n; i++)
        {
            var r = craft.recipes[i];
            bool can = craft.CanCraft(i);
            float y = py + (110 + i * 64) * u;
            Color c = can ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            Label(new Rect(px + 30 * u, y, 330 * u, rowH), r.name, c, 26 * u, TextAnchor.MiddleLeft);
            Label(new Rect(px + 360 * u, y, 320 * u, rowH), Crafting.CostText(r), can ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.4f, 0.7f), 22 * u, TextAnchor.MiddleLeft);
            GUI.enabled = can;
            if (GUI.Button(new Rect(px + pw - 170 * u, y + 10 * u, 140 * u, rowH - 20 * u), "CRAFT", buttonStyle))
                craft.TryCraft(i);
            GUI.enabled = true;
        }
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

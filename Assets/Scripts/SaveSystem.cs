using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 今遊んでいるゲームの情報(どのスロットか、ホストか)
public static class Session
{
    public static int Slot = 1;          // セーブするスロット(1~3)
    public static bool Host;             // マルチプレイのホストとして始めた(今は1人だけ。人が入れるのは試作4から)
    public static int MaxPlayers = 4;    // ホストのときの最大人数(試作4で使う)
    public static float PlayTime;        // 遊んだ秒数(ロードした分も含む)
}

// セーブの中身(JSON にして保存する)。数を増やしたら version を上げる
[Serializable]
public class SaveData
{
    public int version = 1;
    public string savedAt;
    public float playTime;
    public bool host;
    public string zone;
    // プレイヤー
    public float px, py, pz, yaw;
    public float hp, hunger, thirst, stamina;
    public bool infected, bleeding;
    public int[] amounts;
    // 武器(番号は WeaponSystem.weapons の順)。att は 武器の番号 × アタッチメントの数 + アタッチメントの番号
    public int current;
    public int[] mag, reserve;
    public bool[] att;
    // ウェーブ
    public int wave, kills;
    // 置いた壁や罠
    public List<SavedPiece> pieces = new List<SavedPiece>();
    // 探した場所と、拾った資材(世界は毎回同じ形に作るので、場所で覚える)
    public List<long> searched = new List<long>();
    public List<long> taken = new List<long>();
}

[Serializable]
public class SavedPiece
{
    public int type;
    public float x, y, z, rotY, hp;
}

// セーブとロード。ファイルは Application.persistentDataPath の save_1.json ~ save_3.json
// まだ保存しないもの(仮): 生きているゾンビ、ウェーブの途中の様子、休みの残り時間、あとから増えた資材
public static class SaveSystem
{
    public const int Slots = 3;

    // 探した場所と拾った資材の印(場所から作る番号)
    public static readonly HashSet<long> Searched = new HashSet<long>();
    public static readonly HashSet<long> Taken = new HashSet<long>();

    public static string PathOf(int slot) { return Path.Combine(Application.persistentDataPath, "save_" + slot + ".json"); }
    public static bool Exists(int slot) { return File.Exists(PathOf(slot)); }

    // 場所を番号にする(10cm 単位)。世界は毎回同じ形なので、同じものは同じ番号になる
    public static long Key(Vector3 p)
    {
        long x = Mathf.RoundToInt(p.x * 10f) + 30000;
        long z = Mathf.RoundToInt(p.z * 10f) + 30000;
        long y = Mathf.Clamp(Mathf.RoundToInt(p.y * 10f), 0, 4095);
        return (x * 65536L + z) * 4096L + y;
    }

    public static void ResetWorldState()
    {
        Searched.Clear();
        Taken.Clear();
    }

    public static SaveData Peek(int slot)
    {
        try
        {
            if (!Exists(slot)) return null;
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
        }
        catch (Exception e)
        {
            Debug.LogWarning("セーブを読めませんでした (slot " + slot + "): " + e.Message);
            return null;
        }
    }

    public static void Delete(int slot)
    {
        if (Exists(slot)) File.Delete(PathOf(slot));
    }

    // いちばん新しいセーブのスロット(なければ 0)
    public static int LatestSlot()
    {
        int best = 0;
        DateTime bestTime = DateTime.MinValue;
        for (int i = 1; i <= Slots; i++)
        {
            if (!Exists(i)) continue;
            DateTime t = File.GetLastWriteTime(PathOf(i));
            if (t > bestTime) { bestTime = t; best = i; }
        }
        return best;
    }

    // スロットの説明(メニューに出す)
    public static string Describe(SaveData d)
    {
        if (d == null) return "空き";
        int m = Mathf.FloorToInt(d.playTime / 60f);
        return (d.host ? "[ホスト] " : "") + "ウェーブ " + d.wave + "   倒した数 " + d.kills + "   " + (m / 60) + "時間" + (m % 60).ToString("00") + "分   "
            + d.zone + "   " + d.savedAt;
    }

    // 今のゲームを保存する
    public static bool Save(int slot, bool quiet = false)
    {
        var d = Capture();
        if (d == null) return false;
        try
        {
            File.WriteAllText(PathOf(slot), JsonUtility.ToJson(d));
            GameHUD.Toast(quiet ? "自動でセーブしました(スロット " + slot + ")" : "スロット " + slot + " にセーブしました", 2f);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("セーブできませんでした: " + e.Message);
            GameHUD.Toast("セーブできませんでした", 2f);
            return false;
        }
    }

    static SaveData Capture()
    {
        var pc = PlayerController.Instance;
        var gm = GameManager.I;
        if (pc == null || gm == null) return null;
        var health = pc.GetComponent<Health>();
        if (health == null || health.IsDead) return null;
        var sv = pc.GetComponent<Survival>();
        var inv = pc.GetComponent<Inventory>();
        var ws = pc.GetComponent<WeaponSystem>();
        var build = pc.GetComponent<BuildSystem>();

        var d = new SaveData();
        d.savedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
        d.playTime = Session.PlayTime;
        d.host = Session.Host;
        Vector3 p = pc.transform.position;
        d.px = p.x; d.py = p.y; d.pz = p.z;
        d.yaw = pc.transform.eulerAngles.y;
        d.zone = WorldGen.ZoneNames[(int)WorldGen.ZoneAt(p)];
        d.hp = health.current;
        if (sv != null)
        {
            d.hunger = sv.hunger; d.thirst = sv.thirst; d.stamina = sv.stamina;
            d.infected = sv.infected; d.bleeding = sv.bleeding;
        }
        if (inv != null) d.amounts = (int[])inv.amounts.Clone();
        if (ws != null && ws.weapons != null)
        {
            int n = ws.weapons.Length, ac = WeaponAttachments.Count;
            d.current = ws.current;
            d.mag = new int[n]; d.reserve = new int[n]; d.att = new bool[n * ac];
            for (int i = 0; i < n; i++)
            {
                d.mag[i] = ws.weapons[i].ammoInMag;
                d.reserve[i] = ws.weapons[i].reserve;
                for (int a = 0; a < ac; a++) d.att[i * ac + a] = ws.weapons[i].att[a];
            }
        }
        d.wave = gm.Wave;
        d.kills = gm.Kills;
        if (build != null)
        {
            foreach (var bp in UnityEngine.Object.FindObjectsByType<BuildPiece>(FindObjectsSortMode.None))
            {
                int type = build.IndexOf(bp.def);
                var h = bp.GetComponent<Health>();
                if (type < 0 || h == null || h.IsDead) continue;
                Vector3 q = bp.transform.position;
                d.pieces.Add(new SavedPiece { type = type, x = q.x, y = q.y, z = q.z, rotY = bp.transform.eulerAngles.y, hp = h.current });
            }
        }
        d.searched.AddRange(Searched);
        d.taken.AddRange(Taken);
        return d;
    }

    // 世界を作る前に呼ぶ: 探した場所と拾った資材を覚えておく(区画を作るときに使う)
    public static void PrepareWorld(SaveData d)
    {
        ResetWorldState();
        if (d == null) return;
        if (d.searched != null) foreach (var k in d.searched) Searched.Add(k);
        if (d.taken != null) foreach (var k in d.taken) Taken.Add(k);
    }

    // 世界とプレイヤーを作った次のフレームに呼ぶ: プレイヤーの様子、持ち物、武器、ウェーブ、拠点を戻す
    public static void ApplyAfterBuild(SaveData d)
    {
        var pc = PlayerController.Instance;
        if (d == null || pc == null) return;
        Session.PlayTime = d.playTime;
        var health = pc.GetComponent<Health>();
        if (health != null) health.current = Mathf.Clamp(d.hp, 1f, health.max);
        var sv = pc.GetComponent<Survival>();
        if (sv != null)
        {
            sv.hunger = d.hunger; sv.thirst = d.thirst; sv.stamina = d.stamina;
            sv.infected = d.infected; sv.bleeding = d.bleeding;
        }
        var inv = pc.GetComponent<Inventory>();
        if (inv != null && d.amounts != null)
            for (int i = 0; i < inv.amounts.Length && i < d.amounts.Length; i++) inv.amounts[i] = d.amounts[i];
        var ws = pc.GetComponent<WeaponSystem>();
        if (ws != null && ws.weapons != null && d.mag != null && d.reserve != null)
        {
            int ac = WeaponAttachments.Count;
            for (int i = 0; i < ws.weapons.Length && i < d.mag.Length && i < d.reserve.Length; i++)
            {
                ws.weapons[i].ammoInMag = d.mag[i];
                ws.weapons[i].reserve = d.reserve[i];
                if (d.att == null) continue;
                for (int a = 0; a < ac; a++)
                    if (i * ac + a < d.att.Length && d.att[i * ac + a]) ws.TryAttach(i, (WeaponAttachments.Att)a);
            }
            ws.SelectWeapon(d.current);
        }
        if (GameManager.I != null) GameManager.I.Restore(d.wave, d.kills);
        var build = pc.GetComponent<BuildSystem>();
        if (build != null && d.pieces != null)
            foreach (var p in d.pieces) build.RestorePiece(p.type, new Vector3(p.x, p.y, p.z), Quaternion.Euler(0f, p.rotY, 0f), p.hp);
        GameHUD.Toast("スロット " + Session.Slot + " をロードしました", 2.5f);
    }
}

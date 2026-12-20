using System.Collections.Generic;
using UnityEngine;

// 探せる場所(放置車両、木箱、物置、納屋、トラクター、小屋)。E を押し続けると探して、資材が見つかる。1回探すと空になる
// オンライン化のときは、探した結果をホストが決める形にする
public class LootSpot : MonoBehaviour
{
    public static readonly List<LootSpot> All = new List<LootSpot>();

    public string label = "car";
    public float searchTime = 2.5f;   // 探すのにかかる秒数(仮)
    public bool searched;
    public long key;                  // 場所の番号(探したことをセーブで覚えるため)
    public Res[] table;               // 見つかりやすいもの(同じものを何回も入れると出やすい)

    Collider col;

    // 車: 金属くずや火薬が多い。木箱: 食べ物、水、木材が多い。納屋: 木材と食べ物。トラクター: 金属くずと火薬(仮)
    static readonly Res[] CarTable = { Res.Scrap, Res.Scrap, Res.Scrap, Res.Powder, Res.Powder, Res.Cloth, Res.Water, Res.Food };
    static readonly Res[] CrateTable = { Res.Wood, Res.Wood, Res.Food, Res.Food, Res.Water, Res.Water, Res.Cloth, Res.Powder };
    static readonly Res[] ShedTable = { Res.Wood, Res.Scrap, Res.Scrap, Res.Powder, Res.Cloth, Res.Water };
    static readonly Res[] BarnTable = { Res.Wood, Res.Wood, Res.Food, Res.Food, Res.Cloth, Res.Powder, Res.Water };
    static readonly Res[] TractorTable = { Res.Scrap, Res.Scrap, Res.Powder, Res.Powder, Res.Water };

    // kind: car, crate, shed, cabin, barn, tractor
    public static LootSpot AddTo(GameObject go, string kind)
    {
        var s = go.AddComponent<LootSpot>();
        s.label = LabelOf(kind);
        s.key = SaveSystem.Key(go.transform.position);
        if (SaveSystem.Searched.Contains(s.key)) s.MarkSearched();   // ロードしたゲームで、もう探した場所
        switch (kind)
        {
            case "crate": s.searchTime = 2f; s.table = CrateTable; break;
            case "shed":
            case "cabin": s.searchTime = 2.5f; s.table = ShedTable; break;
            case "barn": s.searchTime = 4f; s.table = BarnTable; break;
            case "tractor": s.searchTime = 3f; s.table = TractorTable; break;
            default: s.searchTime = 3f; s.table = CarTable; break;
        }
        return s;
    }

    void Awake() { col = GetComponent<Collider>(); }

    // 画面に出す名前
    static string LabelOf(string kind)
    {
        switch (kind)
        {
            case "crate": return "木箱";
            case "shed": return "物置";
            case "cabin": return "小屋";
            case "barn": return "納屋";
            case "tractor": return "トラクター";
            default: return "車";
        }
    }

    // 探したところは暗くする
    void MarkSearched()
    {
        if (searched) return;
        searched = true;
        var r = GetComponent<Renderer>();
        if (r != null) r.material.color *= 0.55f;
    }

    // 隠れている区画のものは探さない
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // まだ探していない場所で、いちばん近いもの
    public static LootSpot Nearest(Vector3 p, float range)
    {
        LootSpot best = null;
        float bestD = range;
        foreach (var s in All)
        {
            if (s == null || s.searched) continue;
            if ((s.transform.position - p).sqrMagnitude > 900f) continue;   // 30m より遠いものは調べない
            Vector3 q = s.col != null ? s.col.ClosestPoint(p) : s.transform.position;
            q.y = p.y;
            float d = Vector3.Distance(p, q);
            if (d < bestD) { bestD = d; best = s; }
        }
        return best;
    }

    // 探す。見つかったものを返す(数と確率は仮)
    public string Search(Inventory inv)
    {
        MarkSearched();
        SaveSystem.Searched.Add(key);
        if (Random.value < 0.2f) return label + "には何もなかった";

        int kinds = Random.Range(1, 4);
        string got = "";
        for (int i = 0; i < kinds; i++)
        {
            Res t = table[Random.Range(0, table.Length)];
            int n = Random.Range(1, 3);
            inv.Add(t, n);
            got += (got.Length > 0 ? ", " : "") + Inventory.Names[(int)t] + " x" + n;
        }
        return "見つけた: " + got;
    }
}

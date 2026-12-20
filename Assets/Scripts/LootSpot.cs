using System.Collections.Generic;
using UnityEngine;

// 探せる場所(放置車両、木箱)。E を押し続けると探して、資材が見つかる。1回探すと空になる
// オンライン化のときは、探した結果をホストが決める形にする
public class LootSpot : MonoBehaviour
{
    public static readonly List<LootSpot> All = new List<LootSpot>();

    public string label = "car";
    public float searchTime = 2.5f;   // 探すのにかかる秒数(仮)
    public bool searched;
    public Res[] table;               // 見つかりやすいもの(同じものを何回も入れると出やすい)

    Collider col;

    // 車: 金属くずや火薬が多い。木箱: 食べ物、水、木材が多い(仮)
    static readonly Res[] CarTable = { Res.Scrap, Res.Scrap, Res.Scrap, Res.Powder, Res.Powder, Res.Cloth, Res.Water, Res.Food };
    static readonly Res[] CrateTable = { Res.Wood, Res.Wood, Res.Food, Res.Food, Res.Water, Res.Water, Res.Cloth, Res.Powder };

    public static LootSpot AddTo(GameObject go, bool crate)
    {
        var s = go.AddComponent<LootSpot>();
        s.label = crate ? "crate" : "car";
        s.searchTime = crate ? 2f : 3f;
        s.table = crate ? CrateTable : CarTable;
        return s;
    }

    void Awake()
    {
        col = GetComponent<Collider>();
        All.Add(this);
    }

    void OnDestroy() { All.Remove(this); }

    // まだ探していない場所で、いちばん近いもの
    public static LootSpot Nearest(Vector3 p, float range)
    {
        LootSpot best = null;
        float bestD = range;
        foreach (var s in All)
        {
            if (s == null || s.searched) continue;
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
        searched = true;
        var r = GetComponent<Renderer>();
        if (r != null) r.material.color *= 0.55f;   // 探したところは暗くする
        if (Random.value < 0.2f) return "Nothing useful in the " + label;

        int kinds = Random.Range(1, 4);
        string got = "";
        for (int i = 0; i < kinds; i++)
        {
            Res t = table[Random.Range(0, table.Length)];
            int n = Random.Range(1, 3);
            inv.Add(t, n);
            got += (got.Length > 0 ? ", " : "") + Inventory.Names[(int)t] + " x" + n;
        }
        return "Found: " + got;
    }
}

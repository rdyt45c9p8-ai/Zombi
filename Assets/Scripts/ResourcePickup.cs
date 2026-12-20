using System.Collections.Generic;
using UnityEngine;

// 街に落ちている資材(近づいて E で拾う)
// 見た目は Resources/Models/Scrap, Wood, Cloth, Powder, Food, Water があればそれに差し替わる
public class ResourcePickup : MonoBehaviour
{
    public static readonly List<ResourcePickup> All = new List<ResourcePickup>();

    public Res type;
    public int amount = 1;
    public long key;   // 置いた場所の番号(拾ったものをセーブで覚えるため)

    Transform visual;
    float phase;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static ResourcePickup Create(Res type, int amount, Vector3 pos, Transform parent)
    {
        var go = new GameObject("Pickup_" + type);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var rp = go.AddComponent<ResourcePickup>();
        rp.type = type;
        rp.amount = amount;
        rp.key = SaveSystem.Key(pos);

        var vis = new GameObject("Visual").transform;
        vis.SetParent(go.transform, false);
        string modelName = char.ToUpper(Inventory.Names[(int)type][0]) + Inventory.Names[(int)type].Substring(1).ToLower();
        if (Prim.TryLoadModel(modelName, vis) == null)
        {
            // 仮の見た目: 色つきの箱と、目印の小さな箱
            Color c = Inventory.Colors[(int)type];
            Prim.Make(PrimitiveType.Cube, "Box", c, vis, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f));
            Prim.Make(PrimitiveType.Cube, "Mark", new Color(1f, 0.85f, 0.2f), vis, new Vector3(0f, 0.6f, 0f), new Vector3(0.15f, 0.15f, 0.15f));
        }
        rp.visual = vis;
        rp.phase = Random.Range(0f, 10f);
        return rp;
    }

    // 街のあいているところに、ランダムな資材をまとめて置く
    // center のまわり radius の中に置く(最初からある資材は WorldGen が区画ごとに置く)
    public static void Scatter(int count, Transform parent, System.Random rng, Vector3 center, float radius)
    {
        Physics.SyncTransforms();
        int placed = 0;
        for (int tries = 0; tries < count * 10 && placed < count; tries++)
        {
            float x = center.x + ((float)rng.NextDouble() - 0.5f) * 2f * radius;
            float z = center.z + ((float)rng.NextDouble() - 0.5f) * 2f * radius;
            x = Mathf.Clamp(x, -WorldGen.Half + 10f, WorldGen.Half - 10f);
            z = Mathf.Clamp(z, -WorldGen.Half + 10f, WorldGen.Half - 10f);
            Vector3 pos = new Vector3(x, 0f, z);
            if (Physics.CheckSphere(pos + Vector3.up * 0.8f, 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;
            Res t = RandomType(rng);
            int n = t == Res.Wood ? 2 + rng.Next(3) : 1 + rng.Next(t == Res.Food || t == Res.Water ? 2 : 3);
            Create(t, n, pos, parent);
            placed++;
        }
    }

    // 出やすさ(仮): 金属くず 28%、木材 25%、布 15%、火薬 12%、食べ物 11%、水 9%
    public static Res RandomType(System.Random rng)
    {
        double v = rng.NextDouble();
        if (v < 0.28) return Res.Scrap;
        if (v < 0.53) return Res.Wood;
        if (v < 0.68) return Res.Cloth;
        if (v < 0.80) return Res.Powder;
        if (v < 0.91) return Res.Food;
        return Res.Water;
    }

    void Update()
    {
        // 見つけやすいように、ゆっくり回して上下させる
        if (visual == null) return;
        visual.localRotation = Quaternion.Euler(0f, Time.time * 60f + phase * 36f, 0f);
        visual.localPosition = new Vector3(0f, 0.08f + Mathf.Sin(Time.time * 2f + phase) * 0.06f, 0f);
    }
}

using System.Collections.Generic;
using UnityEngine;

// 置いた拠点パーツ(壁や罠)。ゾンビにたたかれると壊れる
// 見た目は Resources/Models/LowCover, WoodWall, MetalWall, SpikeTrap があればそれに差し替わる
public class BuildPiece : MonoBehaviour
{
    public BuildSystem.Piece def;
    Health health;
    float nextTick;

    public static BuildPiece Create(BuildSystem.Piece def, Vector3 pos, Quaternion rot, Transform parent)
    {
        var go = new GameObject(def.name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;

        var h = go.AddComponent<Health>();
        h.Init(def.hp);
        var bp = go.AddComponent<BuildPiece>();
        bp.def = def;
        bp.health = h;
        h.onDeath = bp.OnBroken;

        var vis = new GameObject("Visual").transform;
        vis.SetParent(go.transform, false);
        if (Prim.TryLoadModel(def.modelName, vis) == null) BuildDefault(def, vis);

        // 壁はぶつかる。罠は上を歩ける
        if (!def.trap)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, def.size.y / 2f, 0f);
            col.size = def.size;
        }
        return bp;
    }

    // 仮の見た目(箱の組み合わせ)
    static void BuildDefault(BuildSystem.Piece def, Transform vis)
    {
        Vector3 s = def.size;
        Color edge = def.color * 0.7f;
        edge.a = 1f;
        if (def.trap)
        {
            Prim.Make(PrimitiveType.Cube, "Base", def.color, vis, new Vector3(0f, 0.04f, 0f), new Vector3(s.x, 0.08f, s.z));
            Color steel = new Color(0.7f, 0.72f, 0.75f);
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz++)
                    Prim.Make(PrimitiveType.Cube, "Spike", steel, vis,
                        new Vector3(ix * s.x * 0.3f, 0.18f, iz * s.z * 0.3f), new Vector3(0.07f, 0.22f, 0.07f));
            return;
        }
        Prim.Make(PrimitiveType.Cube, "Panel", def.color, vis, new Vector3(0f, s.y / 2f, 0f), s);
        // 端の柱と横木で、それらしく見せる
        Prim.Make(PrimitiveType.Cube, "PostL", edge, vis, new Vector3(-s.x / 2f + 0.08f, s.y / 2f, 0f), new Vector3(0.16f, s.y + 0.1f, s.z + 0.06f));
        Prim.Make(PrimitiveType.Cube, "PostR", edge, vis, new Vector3(s.x / 2f - 0.08f, s.y / 2f, 0f), new Vector3(0.16f, s.y + 0.1f, s.z + 0.06f));
        Prim.Make(PrimitiveType.Cube, "Beam", edge, vis, new Vector3(0f, s.y * 0.7f, 0f), new Vector3(s.x, 0.12f, s.z + 0.04f));
    }

    public void Damage(float amount)
    {
        if (health != null) health.Damage(amount);
    }

    void OnBroken(Health h)
    {
        GameHUD.Toast(def.name + " destroyed!", 1.5f);
        SynthAudio.Play(SynthAudio.Hit, transform.position + Vector3.up, 0.8f);
        Destroy(gameObject);
    }

    void Update()
    {
        if (!def.trap || health.IsDead || Time.time < nextTick) return;
        nextTick = Time.time + 0.5f;

        // 罠: 上にいるゾンビにダメージを与えて遅くする。1回当たるごとに使える回数が減る
        Vector3 half = new Vector3(def.size.x / 2f, 0.6f, def.size.z / 2f);
        var cols = Physics.OverlapBox(transform.position + Vector3.up * 0.6f, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        var done = new HashSet<ZombieAI>();
        foreach (var c in cols)
        {
            var z = c.GetComponentInParent<ZombieAI>();
            if (z == null || !done.Add(z)) continue;
            z.Hit(15f, Vector3.zero);
            z.Slow(1f);
            health.Damage(1f);
            if (health.IsDead) break;
        }
    }
}

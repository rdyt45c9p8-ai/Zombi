using System.Collections.Generic;
using UnityEngine;

// 武器のアタッチメント(赤い点の照準器、スコープ、マズル、フォアグリップ、レーザー)
// 銃の素材(LOW POLY MODULAR WEAPON BUNDLE)の「_Configured」プレハブには、アタッチメントを付けた形が入っていて、
// 部品が1つずつ分かれている。その部品をアタッチメントごとにまとめ、付けていないものは隠す。
// 素材には好きな場所に付ける仕組みがないので、付けられるのは素材に用意された場所だけ(仮)。
// スコープだけは、素材の部品(Optic_Scope_9)を赤い点の照準器と同じ場所に置いている。
public static class WeaponAttachments
{
    public enum Att { RedDot, Scope, Muzzle, Grip, Laser }
    public const int Count = 5;
    public static readonly string[] Names = { "Red dot sight", "Scope", "Muzzle brake", "Foregrip", "Laser" };
    public static readonly string[] Short = { "RED DOT", "SCOPE", "MUZZLE", "GRIP", "LASER" };

    // 効果(数値はすべて仮)
    public const float RedDotAimSpread = 0.6f;   // 覗いたときの散らばりにかける数
    public const float RedDotFov = 0.9f;         // 覗いたときの視野にかける数(少し大きく見える)
    public const float ScopeAimSpread = 0.4f;
    public const float ScopeFov = 26f;           // スコープを覗いたときの視野
    public const float MuzzleKick = 0.6f;        // 反動の動き
    public const float MuzzleSpread = 0.85f;
    public const float MuzzleVolume = 0.5f;      // 撃つ音の大きさ
    public const float GripSpread = 0.75f;
    public const float LaserHipSpread = 0.6f;    // 腰だめ(覗いていないとき)の散らばり

    // 読み込んだ銃(_Configured)の部品を、アタッチメントごとのまとまりに分けて隠す
    // allowScope: スコープを付けられる銃か(ライフルだけ)
    public static void Split(WeaponSystem.Weapon w, Transform gun, bool allowScope)
    {
        var groups = new Transform[Count];
        var rails = new List<Transform>();
        var children = new List<Transform>();
        foreach (Transform c in gun) children.Add(c);
        foreach (var c in children)
        {
            int a = Classify(c.name);
            if (a == -2) { rails.Add(c); continue; }
            if (a < 0) continue;   // 銃の本体
            if (groups[a] == null) groups[a] = MakeGroup(gun, (Att)a);
            c.SetParent(groups[a], true);
        }

        // レールや台座は、近いほうのアタッチメント(グリップかレーザー)と一緒に付け外しする
        foreach (var r in rails)
        {
            Vector3 rc;
            if (!Center(r, out rc)) continue;
            int best = -1;
            float bestD = float.MaxValue;
            foreach (Att a in new[] { Att.Grip, Att.Laser })
            {
                Vector3 gc;
                if (groups[(int)a] == null || !Center(groups[(int)a], out gc)) continue;
                float d = (gc - rc).sqrMagnitude;
                if (d < bestD) { bestD = d; best = (int)a; }
            }
            if (best >= 0) r.SetParent(groups[best], true);
        }

        // スコープ: 赤い点の照準器と同じ場所に置く
        if (allowScope && groups[(int)Att.RedDot] != null)
        {
            Transform optic = null;
            foreach (Transform c in groups[(int)Att.RedDot])
                if (c.name.StartsWith("Optic_")) optic = c;
            var scope = optic != null ? Prim.TryLoadModel("AttachScope", gun) : null;
            if (scope != null)
            {
                var g = MakeGroup(gun, Att.Scope);
                scope.transform.SetParent(g, false);
                scope.transform.SetPositionAndRotation(optic.position, optic.rotation);
                groups[(int)Att.Scope] = g;
            }
        }

        for (int a = 0; a < Count; a++)
        {
            w.attOk[a] = groups[a] != null;
            w.attObj[a] = groups[a] != null ? groups[a].gameObject : null;
            if (groups[a] != null) groups[a].gameObject.SetActive(false);
        }
    }

    // 部品の名前から、どのアタッチメントかを決める(-1 = 銃の本体、-2 = レールや台座)
    static int Classify(string n)
    {
        if (n.StartsWith("Optic_") || n.Contains("Optic_Mount")) return (int)Att.RedDot;
        if (n.StartsWith("MuzzleDevice_") || n.Contains("MuzzleBrake")) return (int)Att.Muzzle;
        if (n.StartsWith("Foregrip_")) return (int)Att.Grip;
        if (n.StartsWith("TacticalDevice_")) return (int)Att.Laser;
        if (n.StartsWith("Rail_") || n == "ConfigurationSupport") return -2;
        return -1;
    }

    static Transform MakeGroup(Transform gun, Att a)
    {
        var g = new GameObject("Att_" + a).transform;
        g.SetParent(gun, false);
        return g;
    }

    // 見た目の真ん中(ワールド座標)
    static bool Center(Transform t, out Vector3 c)
    {
        c = Vector3.zero;
        bool any = false;
        Bounds b = new Bounds();
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        if (any) c = b.center;
        return any;
    }

    // 照準器の点(レティクル)の位置を holder から見た座標で返す。
    // 素材のレンズとレティクルは半透明のマテリアルなので、半透明の部品でいちばん小さいものをレティクルとみなす(仮)
    public static bool ReticlePoint(GameObject group, Transform holder, out Vector3 p)
    {
        p = Vector3.zero;
        if (group == null) return false;
        bool found = false;
        float best = float.MaxValue;
        Matrix4x4 toHolder = holder.worldToLocalMatrix;
        foreach (var r in group.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool clear = false;
            foreach (var m in r.sharedMaterials)
                if (m != null && m.renderQueue >= 2900) clear = true;
            if (!clear) continue;
            var mf = r.GetComponent<MeshFilter>();
            Bounds b;
            if (mf == null || !WeaponSystem.MeshBounds(mf, toHolder, out b)) continue;
            float size = b.size.sqrMagnitude;
            if (size < best) { best = size; p = b.center; found = true; }
        }
        return found;
    }
}

using System.Collections.Generic;
using UnityEngine;

// 仮モデル(プリミティブ)作成と、Resources/Models からの差し替え読み込みを担当
public static class Prim
{
    public static GameObject Make(PrimitiveType type, string name, Color color, Transform parent,
        Vector3 localPos, Vector3 localScale, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var col = go.GetComponent<Collider>();
        if (!keepCollider && col != null)
        {
            col.enabled = false;
            Object.Destroy(col);
        }
        var r = go.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
        return go;
    }

    static readonly Dictionary<int, Material> shared = new Dictionary<int, Material>();

    // Make と同じだが、同じ色(32段階にまるめる)なら同じマテリアルを使う。たくさん作る建物や木を軽くするため
    public static GameObject MakeShared(PrimitiveType type, string name, Color color, Transform parent,
        Vector3 localPos, Vector3 localScale, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var col = go.GetComponent<Collider>();
        if (!keepCollider && col != null)
        {
            col.enabled = false;
            Object.Destroy(col);
        }
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            int qr = Mathf.Clamp(Mathf.RoundToInt(color.r * 31f), 0, 31);
            int qg = Mathf.Clamp(Mathf.RoundToInt(color.g * 31f), 0, 31);
            int qb = Mathf.Clamp(Mathf.RoundToInt(color.b * 31f), 0, 31);
            int key = (qr << 10) | (qg << 5) | qb;
            Material m;
            if (!shared.TryGetValue(key, out m) || m == null)
            {
                m = new Material(r.sharedMaterial);
                m.color = new Color(qr / 31f, qg / 31f, qb / 31f);
                shared[key] = m;
            }
            r.sharedMaterial = m;
        }
        return go;
    }

    // Assets/Resources/Models/<name>.prefab があればそれを生成して返す。なければ null。
    public static GameObject TryLoadModel(string name, Transform parent)
    {
        var prefab = Resources.Load<GameObject>("Models/" + name);
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab, parent, false);
        go.name = name;
        foreach (var c in go.GetComponentsInChildren<Collider>())
        {
            c.enabled = false;
            Object.Destroy(c);
        }
        return go;
    }
}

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

using System.Collections;
using UnityEngine;

// 空のシーンでも再生ボタンだけで遊べるように、ワールドと主要オブジェクトを自動生成する
public class GameBootstrap : MonoBehaviour
{
    static GameBootstrap inst;
    GameObject root;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (inst != null) return;
        var go = new GameObject("[Bootstrap]");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<GameBootstrap>();
        inst.Build();
    }

    public static void Restart()
    {
        if (inst != null) inst.StartCoroutine(inst.RestartRoutine());
    }

    IEnumerator RestartRoutine()
    {
        Destroy(root);
        yield return null;
        Build();
    }

    void Build()
    {
        // シーンに元からあるカメラとライトは使わない
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

        root = new GameObject("GameWorld");
        Transform rt = root.transform;

        // どんよりした空気感
        Color fogColor = new Color(0.45f, 0.47f, 0.5f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = 0.007f;   // 広い世界なので少し遠くまで見える(仮)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);

        var lightGo = new GameObject("Sun");
        lightGo.transform.SetParent(rt, false);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = 1f;
        light.shadows = LightShadows.Soft;

        WorldGen.Create(rt);   // 4km四方の世界(近くの区画から作る)
        BuildPlayer(rt);

        var sys = new GameObject("Systems");
        sys.transform.SetParent(rt, false);
        sys.AddComponent<GameManager>();
        sys.AddComponent<GameHUD>();
    }

    // 差し替えたキャラクターを、背の高さ height にそろえ、足を地面に、真ん中を足元に合わせる(仮。素材は前が+Zの前提)
    static void FitCharacter(Transform model, float height)
    {
        var rends = model.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        if (b.size.y < 0.01f) return;
        float k = height / b.size.y;
        // 大きさを変えると、足元の点は「元の位置 + (足元 - 元の位置) × k」に動く。そこが親の位置に来るようにずらす
        Vector3 pivot = model.position;
        Vector3 feet = new Vector3(b.center.x, b.min.y, b.center.z);
        model.localScale *= k;
        Vector3 feetAfter = pivot + (feet - pivot) * k;
        model.position += model.parent.position - feetAfter;
    }

    void BuildPlayer(Transform rt)
    {
        var player = new GameObject("Player");
        player.transform.SetParent(rt, false);
        player.transform.position = new Vector3(0f, 0.1f, 0f);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);

        var health = player.AddComponent<Health>();
        health.Init(100f);

        // 三人称で見えるキャラクター。Resources/Models/Player があればそれを使う(スキン)。なければ仮の形
        var body = new GameObject("Body");
        body.transform.SetParent(player.transform, false);
        var skin = Prim.TryLoadModel("Player", body.transform);
        if (skin != null) FitCharacter(skin.transform, 1.8f);
        else
        {
            Prim.Make(PrimitiveType.Capsule, "Torso", new Color(0.2f, 0.3f, 0.5f), body.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.85f, 0.7f));
            Prim.Make(PrimitiveType.Sphere, "Head", new Color(0.85f, 0.7f, 0.6f), body.transform, new Vector3(0f, 1.75f, 0f), Vector3.one * 0.38f);
            Prim.Make(PrimitiveType.Cube, "Backpack", new Color(0.25f, 0.2f, 0.12f), body.transform, new Vector3(0f, 1.1f, -0.4f), new Vector3(0.5f, 0.6f, 0.25f));
        }

        var pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(player.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        camGo.AddComponent<AudioListener>();

        var mount = new GameObject("WeaponMount");
        mount.transform.SetParent(pivot.transform, false);
        mount.transform.localPosition = new Vector3(0.3f, -0.28f, 0.55f);

        var pc = player.AddComponent<PlayerController>();
        pc.cameraPivot = pivot.transform;
        pc.cam = cam;
        pc.bodyVisual = body;

        var ws = player.AddComponent<WeaponSystem>();
        ws.mount = mount.transform;

        // 資材とクラフト(WeaponSystem のあとに付ける。Crafting が WeaponSystem を使うため)
        player.AddComponent<Inventory>();
        player.AddComponent<Crafting>();
        player.AddComponent<BuildSystem>();
        player.AddComponent<Survival>();
        player.AddComponent<Looting>();   // 車や木箱を探す
    }
}

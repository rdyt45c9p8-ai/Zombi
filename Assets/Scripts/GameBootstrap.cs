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
        RenderSettings.fogDensity = 0.012f;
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

        BuildCity(rt);
        BuildPlayer(rt);

        var sys = new GameObject("Systems");
        sys.transform.SetParent(rt, false);
        sys.AddComponent<GameManager>();
        sys.AddComponent<GameHUD>();
    }

    void BuildCity(Transform rt)
    {
        var city = new GameObject("City").transform;
        city.SetParent(rt, false);

        // 地面
        Prim.Make(PrimitiveType.Cube, "Ground", new Color(0.18f, 0.18f, 0.2f), city, new Vector3(0, -0.5f, 0), new Vector3(400, 1, 400), true);

        // 見えない壁(街の外に出ないように)
        float lim = 150f;
        MakeWall(city, new Vector3(lim, 10, 0), new Vector3(2, 20, 2 * lim));
        MakeWall(city, new Vector3(-lim, 10, 0), new Vector3(2, 20, 2 * lim));
        MakeWall(city, new Vector3(0, 10, lim), new Vector3(2 * lim, 20, 2));
        MakeWall(city, new Vector3(0, 10, -lim), new Vector3(2 * lim, 20, 2));

        // 廃墟ビル(仮の箱。Resources/Models/Building があればそちらを使うこともできる拡張予定)
        var rng = new System.Random(20261220);
        for (int ix = -4; ix <= 4; ix++)
        {
            for (int iz = -4; iz <= 4; iz++)
            {
                if (ix == 0 && iz == 0) continue;
                if (rng.NextDouble() < 0.1) continue;
                float w = 12f + (float)rng.NextDouble() * 6f;
                float d = 12f + (float)rng.NextDouble() * 6f;
                float h = 6f + (float)rng.NextDouble() * 24f;
                float ox = ((float)rng.NextDouble() - 0.5f) * 4f;
                float oz = ((float)rng.NextDouble() - 0.5f) * 4f;
                float g = 0.28f + (float)rng.NextDouble() * 0.2f;
                Color col = new Color(g, g * 0.95f, g * 0.88f);
                Prim.Make(PrimitiveType.Cube, "Building", col, city, new Vector3(ix * 30f + ox, h / 2f, iz * 30f + oz), new Vector3(w, h, d), true);

                // 建物のわきに、探せる木箱を置く(仮)
                if (rng.NextDouble() < 0.6)
                {
                    bool sideX = rng.NextDouble() < 0.5;
                    float sgn = rng.NextDouble() < 0.5 ? -1f : 1f;
                    Vector3 cp = new Vector3(ix * 30f + ox, 0.5f, iz * 30f + oz);
                    if (sideX) cp.x += sgn * (w / 2f + 0.9f); else cp.z += sgn * (d / 2f + 0.9f);
                    var crate = Prim.Make(PrimitiveType.Cube, "Crate", new Color(0.45f, 0.32f, 0.18f), city, cp, new Vector3(1.1f, 1f, 1.1f), true);
                    LootSpot.AddTo(crate, true);
                }
            }
        }

        // 放置車両や瓦礫(仮の箱)
        for (int i = 0; i < 45; i++)
        {
            float x = ((float)rng.NextDouble() - 0.5f) * 240f;
            float z = ((float)rng.NextDouble() - 0.5f) * 240f;
            if (Mathf.Abs(x) < 7f && Mathf.Abs(z) < 7f) continue;
            Color rust = new Color(0.25f + (float)rng.NextDouble() * 0.2f, 0.15f, 0.1f);
            var car = Prim.Make(PrimitiveType.Cube, "WreckedCar", rust, city, new Vector3(x, 0.7f, z), new Vector3(1.9f, 1.4f, 4.2f), true);
            car.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            LootSpot.AddTo(car, false);   // 車の中を探せる
        }
    }

    static void MakeWall(Transform parent, Vector3 pos, Vector3 size)
    {
        var go = new GameObject("Wall");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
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

        // 三人称で見えるキャラクター(仮)
        var body = new GameObject("Body");
        body.transform.SetParent(player.transform, false);
        Prim.Make(PrimitiveType.Capsule, "Torso", new Color(0.2f, 0.3f, 0.5f), body.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.85f, 0.7f));
        Prim.Make(PrimitiveType.Sphere, "Head", new Color(0.85f, 0.7f, 0.6f), body.transform, new Vector3(0f, 1.75f, 0f), Vector3.one * 0.38f);
        Prim.Make(PrimitiveType.Cube, "Backpack", new Color(0.25f, 0.2f, 0.12f), body.transform, new Vector3(0f, 1.1f, -0.4f), new Vector3(0.5f, 0.6f, 0.25f));

        var pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(player.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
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

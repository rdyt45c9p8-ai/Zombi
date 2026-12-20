using System.Collections;
using UnityEngine;

// 空のシーンでも再生ボタンだけで遊べるように、タイトル画面、ワールド、主要オブジェクトを自動生成する
// 再生するとまずタイトル画面(MainMenu)が出る。そこで選ぶと StartGame でゲームが始まる
public class GameBootstrap : MonoBehaviour
{
    static GameBootstrap inst;
    GameObject root;
    MainMenu menu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (inst != null) return;
        var go = new GameObject("[Bootstrap]");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<GameBootstrap>();
        Settings.Load();
        HideSceneObjects();
        inst.menu = MainMenu.Show();
    }

    // シーンに元からあるカメラとライトは使わない
    static void HideSceneObjects()
    {
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
    }

    // ゲームを始める。data があればその続きから(ロード)、null なら新しいゲーム
    public static void StartGame(SaveData data)
    {
        if (inst != null) inst.StartCoroutine(inst.StartRoutine(data));
    }

    // 死んだあと R: 同じスロットで新しいゲーム
    public static void Restart() { StartGame(null); }

    // タイトル画面に戻る
    public static void QuitToTitle()
    {
        if (inst == null) return;
        Time.timeScale = 1f;
        if (inst.root != null) Destroy(inst.root);
        inst.root = null;
        if (inst.menu == null) inst.menu = MainMenu.Show();
    }

    IEnumerator StartRoutine(SaveData data)
    {
        Time.timeScale = 1f;
        if (menu != null) { Destroy(menu.gameObject); menu = null; }
        if (root != null) { Destroy(root); root = null; yield return null; }
        SaveSystem.PrepareWorld(data);
        if (data == null) Session.PlayTime = 0f;
        Vector3 start = data != null ? new Vector3(data.px, data.py, data.pz) : new Vector3(0f, 0.1f, 0f);
        Build(start, data != null ? data.yaw : 0f);
        if (data == null) yield break;
        yield return null;   // 武器の形などができてから(Start のあと)戻す
        SaveSystem.ApplyAfterBuild(data);
    }

    void Build(Vector3 start, float yaw)
    {
        HideSceneObjects();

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

        WorldGen.Create(rt, start);   // 4km四方の世界(近くの区画から作る)
        BuildPlayer(rt, start, yaw);

        var sys = new GameObject("Systems");
        sys.transform.SetParent(rt, false);
        sys.AddComponent<GameManager>();
        sys.AddComponent<GameHUD>();
        sys.AddComponent<PauseMenu>();
        Settings.Apply();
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

    void BuildPlayer(Transform rt, Vector3 start, float yaw)
    {
        var player = new GameObject("Player");
        player.transform.SetParent(rt, false);
        player.transform.position = start;
        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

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
        cam.fieldOfView = Settings.Fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = Settings.ViewDistance + 50f;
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

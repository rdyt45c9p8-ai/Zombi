using System.Collections.Generic;
using UnityEngine;

// 4km四方の世界を、100m四方の区画(チャンク)に分けて作る。
// 真ん中がダウンタウン(高いビル)、その外が街、住宅街、いちばん外が田舎(畑、農家、林)。田舎には小さな村が2つある。
// 区画はプレイヤーが近づいたときに作り(同じ場所はいつも同じ形になる)、遠くの区画は隠して軽くする。
// 見た目はすべて仮の箱。オンライン化のときは、全員が同じ種(Seed)から同じ世界を作る
public class WorldGen : MonoBehaviour
{
    public enum Zone { Downtown, City, Suburb, Village, Farmland, Forest }
    public static readonly string[] ZoneNames = { "DOWNTOWN", "CITY", "SUBURBS", "VILLAGE", "FARMLAND", "FOREST" };

    public const float Half = 2000f;       // 世界の半分の大きさ(4km四方)
    public const float ChunkSize = 100f;
    public const int Chunks = 40;          // 1辺の区画の数
    public const int Seed = 20261220;
    public float viewRadius = 550f;        // この距離までの区画を作って表示する(仮)

    public static WorldGen I;

    // 田舎にある村の場所
    static readonly Vector2[] Villages = { new Vector2(1500f, -1400f), new Vector2(-1450f, 1350f) };

    readonly GameObject[,] chunks = new GameObject[Chunks, Chunks];
    readonly List<Vector2Int> made = new List<Vector2Int>();
    float nextCheck;

    // 色(仮)
    static readonly Color Asphalt = new Color(0.13f, 0.13f, 0.14f);
    static readonly Color Dirt = new Color(0.33f, 0.27f, 0.18f);
    static readonly Color[] GroundColors =
    {
        new Color(0.2f, 0.2f, 0.21f),     // ダウンタウン
        new Color(0.23f, 0.23f, 0.23f),   // 街
        new Color(0.24f, 0.3f, 0.18f),    // 住宅街
        new Color(0.25f, 0.31f, 0.18f),   // 村
        new Color(0.27f, 0.31f, 0.19f),   // 畑
        new Color(0.15f, 0.23f, 0.12f),   // 林
    };

    public static WorldGen Create(Transform parent, Vector3 start)
    {
        var go = new GameObject("World");
        go.transform.SetParent(parent, false);
        var w = go.AddComponent<WorldGen>();
        I = w;
        w.BuildBase();
        w.viewRadius = Settings.ViewDistance;
        w.UpdateChunks(start, 300f, int.MaxValue);   // 最初の場所のまわりは、はじめに作っておく
        return w;
    }

    void OnDestroy() { if (I == this) I = null; }

    // その場所の地区
    public static Zone ZoneAt(float x, float z)
    {
        foreach (var v in Villages)
            if ((new Vector2(x, z) - v).sqrMagnitude < 160f * 160f) return Zone.Village;
        float d = new Vector2(x, z).magnitude + (Mathf.PerlinNoise(x * 0.0015f + 37.1f, z * 0.0015f + 11.7f) - 0.5f) * 500f;
        if (d < 480f) return Zone.Downtown;
        if (d < 950f) return Zone.City;
        if (d < 1400f) return Zone.Suburb;
        if (Mathf.PerlinNoise(x * 0.004f + 5.3f, z * 0.004f + 91.2f) > 0.63f) return Zone.Forest;
        return Zone.Farmland;
    }

    public static Zone ZoneAt(Vector3 p) { return ZoneAt(p.x, p.z); }

    static bool IsTown(Zone z) { return z == Zone.Downtown || z == Zone.City; }

    // 地面(当たり判定だけ)と、世界の端の見えない壁
    void BuildBase()
    {
        var ground = new GameObject("GroundCollider");
        ground.transform.SetParent(transform, false);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.AddComponent<BoxCollider>().size = new Vector3(Half * 2f + 100f, 1f, Half * 2f + 100f);

        Wall(new Vector3(Half, 15f, 0f), new Vector3(2f, 30f, Half * 2f));
        Wall(new Vector3(-Half, 15f, 0f), new Vector3(2f, 30f, Half * 2f));
        Wall(new Vector3(0f, 15f, Half), new Vector3(Half * 2f, 30f, 2f));
        Wall(new Vector3(0f, 15f, -Half), new Vector3(Half * 2f, 30f, 2f));
    }

    void Wall(Vector3 pos, Vector3 size)
    {
        var go = new GameObject("WorldEdge");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        var p = PlayerController.Instance;
        if (p == null) return;
        UpdateChunks(p.transform.position, viewRadius, 2);   // 1回に作るのは2区画まで(重くならないように)
    }

    // 近くの区画を作り、遠くの区画を隠す
    void UpdateChunks(Vector3 pos, float radius, int maxMake)
    {
        int pcx = ToChunk(pos.x), pcz = ToChunk(pos.z);
        int r = Mathf.CeilToInt(radius / ChunkSize) + 1;
        int count = 0;
        // 内側から外側へ順に見ていく
        for (int ring = 0; ring <= r && count < maxMake; ring++)
        {
            for (int dx = -ring; dx <= ring && count < maxMake; dx++)
            {
                for (int dz = -ring; dz <= ring && count < maxMake; dz++)
                {
                    if (Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                    int cx = pcx + dx, cz = pcz + dz;
                    if (cx < 0 || cz < 0 || cx >= Chunks || cz >= Chunks || chunks[cx, cz] != null) continue;
                    if (Vector2.Distance(ChunkCenter(cx, cz), new Vector2(pos.x, pos.z)) > radius) continue;
                    chunks[cx, cz] = BuildChunk(cx, cz);
                    made.Add(new Vector2Int(cx, cz));
                    count++;
                }
            }
        }
        foreach (var c in made)
        {
            var go = chunks[c.x, c.y];
            float d = Vector2.Distance(ChunkCenter(c.x, c.y), new Vector2(pos.x, pos.z));
            bool show = d < radius + 120f;
            if (go.activeSelf != show) go.SetActive(show);
        }
    }

    static int ToChunk(float v) { return Mathf.Clamp(Mathf.FloorToInt((v + Half) / ChunkSize), 0, Chunks - 1); }
    static Vector2 ChunkCenter(int cx, int cz) { return new Vector2(-Half + (cx + 0.5f) * ChunkSize, -Half + (cz + 0.5f) * ChunkSize); }

    // 道の幅(0 = 道なし)。lineCoord は線の位置(100m ごと)、mx/mz はその区間の真ん中
    // 400m ごとに太い道。街は100m ごと、住宅街は200m ごとに道がある
    static float RoadWidth(float lineCoord, float mx, float mz)
    {
        int k = Mathf.RoundToInt((lineCoord + Half) / ChunkSize);
        if (k <= 0 || k >= Chunks) return 0f;
        Zone zn = ZoneAt(mx, mz);
        if (k % 4 == 0) return IsTown(zn) ? 16f : 10f;
        if (IsTown(zn)) return 10f;
        if ((zn == Zone.Suburb || zn == Zone.Village) && k % 2 == 0) return 8f;
        return 0f;
    }

    // ---------------- 区画を作る ----------------

    class Ctx
    {
        public Transform t;
        public System.Random rng;
        public float x0, z0;                  // 区画の南西のすみ
        public float wW, wE, wS, wN;          // まわりの道の幅
        public float minX, maxX, minZ, maxZ;  // 道をよけた、ものを置ける範囲
        public Zone zone;
        public float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        public bool Chance(double p) { return rng.NextDouble() < p; }
    }

    GameObject BuildChunk(int cx, int cz)
    {
        var go = new GameObject("Chunk_" + cx + "_" + cz);
        go.transform.SetParent(transform, false);
        var c = new Ctx();
        c.t = go.transform;
        c.rng = new System.Random(Seed ^ (cx * 73856093) ^ (cz * 19349663));
        c.x0 = -Half + cx * ChunkSize;
        c.z0 = -Half + cz * ChunkSize;
        Vector2 mid = ChunkCenter(cx, cz);
        c.zone = ZoneAt(mid.x, mid.y);
        c.wW = RoadWidth(c.x0, c.x0, mid.y);
        c.wE = RoadWidth(c.x0 + ChunkSize, c.x0 + ChunkSize, mid.y);
        c.wS = RoadWidth(c.z0, mid.x, c.z0);
        c.wN = RoadWidth(c.z0 + ChunkSize, mid.x, c.z0 + ChunkSize);
        c.minX = c.x0 + (c.wW > 0f ? c.wW / 2f + 3f : 2f);
        c.maxX = c.x0 + ChunkSize - (c.wE > 0f ? c.wE / 2f + 3f : 2f);
        c.minZ = c.z0 + (c.wS > 0f ? c.wS / 2f + 3f : 2f);
        c.maxZ = c.z0 + ChunkSize - (c.wN > 0f ? c.wN / 2f + 3f : 2f);

        // 地面と道(見た目だけ。当たり判定は GroundCollider)
        Flat(c, "Ground", GroundColors[(int)c.zone], new Vector3(mid.x, -0.05f, mid.y), new Vector3(ChunkSize, 0.1f, ChunkSize));
        if (c.wW > 0f) Flat(c, "Road", Asphalt, new Vector3(c.x0, 0.02f, mid.y), new Vector3(c.wW, 0.04f, ChunkSize));
        if (c.wS > 0f) Flat(c, "Road", Asphalt, new Vector3(mid.x, 0.025f, c.z0), new Vector3(ChunkSize, 0.04f, c.wS));

        switch (c.zone)
        {
            case Zone.Downtown: Downtown(c); break;
            case Zone.City: CityBlock(c); break;
            case Zone.Suburb: Houses(c, 3, 0.25); break;
            case Zone.Village: Houses(c, 2, 0.6); break;
            case Zone.Farmland: Farmland(c); break;
            default: Forest(c); break;
        }

        // 落ちている資材(数は仮)
        int pickups = IsTown(c.zone) || c.zone == Zone.Suburb || c.zone == Zone.Village ? 2 : (c.Chance(0.5) ? 1 : 0);
        Physics.SyncTransforms();
        for (int i = 0, tries = 0; i < pickups && tries < 12; tries++)
        {
            Vector3 p = new Vector3(c.R(c.x0 + 5f, c.x0 + 95f), 0f, c.R(c.z0 + 5f, c.z0 + 95f));
            if (Physics.CheckSphere(p + Vector3.up * 0.8f, 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;
            Res t = ResourcePickup.RandomType(c.rng);
            int amount = t == Res.Wood ? 2 + c.rng.Next(3) : 1 + c.rng.Next(2);
            i++;
            if (SaveSystem.Taken.Contains(SaveSystem.Key(p))) continue;   // ロードしたゲームで、もう拾ったもの
            ResourcePickup.Create(t, amount, p, c.t);
        }
        return go;
    }

    // ダウンタウン: 高いビルがぎっしり(ニューヨークのような感じ)
    void Downtown(Ctx c)
    {
        Lots(c, 2, (x0, z0, x1, z1) =>
        {
            if (c.Chance(0.1)) { Crate(c, new Vector3((x0 + x1) / 2f, 0.5f, (z0 + z1) / 2f)); return; }   // 空き地
            float h = c.Chance(0.12) ? c.R(100f, 150f) : c.R(25f, 90f);
            Building(c, x0 + 2f, z0 + 2f, x1 - 2f, z1 - 2f, h);
        });
        Cars(c, 3);
        if (c.Chance(0.7)) Crate(c, new Vector3(c.R(c.minX, c.maxX), 0.5f, c.minZ + 0.6f));
    }

    // 街: 中くらいのビルと駐車場(ロサンゼルスのような広がった感じ)
    void CityBlock(Ctx c)
    {
        Lots(c, 2, (x0, z0, x1, z1) =>
        {
            if (c.Chance(0.25))
            {
                // 駐車場
                Flat(c, "Parking", new Color(0.25f, 0.25f, 0.26f), new Vector3((x0 + x1) / 2f, 0.03f, (z0 + z1) / 2f), new Vector3(x1 - x0 - 2f, 0.04f, z1 - z0 - 2f));
                for (int i = 0; i < 2; i++) Car(c, new Vector3(c.R(x0 + 3f, x1 - 3f), 0.7f, c.R(z0 + 3f, z1 - 3f)), c.Chance(0.5) ? 0f : 90f);
                return;
            }
            float shrink = c.R(2f, 8f);
            Building(c, x0 + shrink, z0 + shrink, x1 - shrink, z1 - shrink, c.R(8f, 30f));
        });
        Cars(c, 2);
        if (c.Chance(0.6)) Crate(c, new Vector3(c.minX + 0.6f, 0.5f, c.R(c.minZ, c.maxZ)));
    }

    // 住宅街と村: 三角屋根の家、物置、木
    void Houses(Ctx c, int n, double treeChance)
    {
        Color[] walls = { new Color(0.75f, 0.72f, 0.62f), new Color(0.62f, 0.66f, 0.7f), new Color(0.7f, 0.6f, 0.5f), new Color(0.8f, 0.8f, 0.78f) };
        Color[] roofs = { new Color(0.35f, 0.18f, 0.14f), new Color(0.25f, 0.25f, 0.28f), new Color(0.3f, 0.22f, 0.15f) };
        Lots(c, n, (x0, z0, x1, z1) =>
        {
            if (c.Chance(0.12)) { Tree(c, new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f)); return; }
            float w = Mathf.Min(c.R(8f, 12f), x1 - x0 - 4f), d = Mathf.Min(c.R(7f, 10f), z1 - z0 - 6f);
            Vector3 center = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f + c.R(-1f, 2f));
            House(c, center, w, d, c.R(3.2f, 5.5f), walls[c.rng.Next(walls.Length)], roofs[c.rng.Next(roofs.Length)]);
            if (c.Chance(0.3))
            {
                var shed = Box(c, "Shed", new Color(0.45f, 0.38f, 0.28f), new Vector3(x1 - 2.5f, 1.1f, z1 - 2.5f), new Vector3(2.4f, 2.2f, 2.4f), true);
                LootSpot.AddTo(shed.gameObject, "shed");
            }
            if (c.Chance(0.3)) Car(c, new Vector3(x0 + 2.5f, 0.7f, z0 + 3.5f), 0f);
            if (c.Chance(treeChance)) Tree(c, new Vector3(x0 + c.R(1.5f, 3f), 0f, z1 - c.R(1.5f, 3f)));
        });
        Cars(c, 1);
    }

    // 畑: 1~2枚の畑。トウモロコシ畑は背が高く、しゃがむと隠れられる。ときどき農家がある
    void Farmland(Ctx c)
    {
        bool farm = c.Chance(0.12);
        float fx0 = c.minX, fz0 = c.minZ, fx1 = c.maxX, fz1 = c.maxZ;
        if (farm) fx1 = Mathf.Lerp(fx0, fx1, 0.55f);   // 東側は農家の敷地

        bool split = c.Chance(0.5);
        if (split)
        {
            float mz = Mathf.Lerp(fz0, fz1, c.R(0.35f, 0.65f));
            Field(c, fx0, fz0, fx1, mz - 1.5f);
            Field(c, fx0, mz + 1.5f, fx1, fz1);
        }
        else Field(c, fx0, fz0, fx1, fz1);

        if (farm) Farmstead(c, fx1 + 3f, fz0, c.maxX, fz1);

        // 畑のふちの並木
        if (c.wW <= 0f && c.Chance(0.35))
            for (float z = c.z0 + 5f; z < c.z0 + ChunkSize - 3f; z += c.R(8f, 12f)) Tree(c, new Vector3(c.x0 + 1.5f, 0f, z));
        if (c.wS <= 0f && c.Chance(0.25))
            for (float x = c.x0 + 5f; x < c.x0 + ChunkSize - 3f; x += c.R(8f, 12f)) Tree(c, new Vector3(x, 0f, c.z0 + 1.5f));

        if (c.Chance(0.12)) Cars(c, 1);
    }

    void Field(Ctx c, float x0, float z0, float x1, float z1)
    {
        if (x1 - x0 < 6f || z1 - z0 < 6f) return;
        Vector3 center = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
        Vector3 size = new Vector3(x1 - x0, 0f, z1 - z0);
        double v = c.rng.NextDouble();
        if (v < 0.25)
        {
            // トウモロコシ畑: 背の高い列。列のあいだを歩ける
            Flat(c, "Soil", new Color(0.3f, 0.24f, 0.15f), center + Vector3.up * 0.03f, new Vector3(size.x, 0.04f, size.z));
            bool alongZ = c.Chance(0.5);
            float len = alongZ ? size.z : size.x;
            float span = alongZ ? size.x : size.z;
            for (float o = 1.5f; o < span - 1f; o += 3f)
            {
                Vector3 p = alongZ ? new Vector3(x0 + o, 1.1f, center.z) : new Vector3(center.x, 1.1f, z0 + o);
                Vector3 s = alongZ ? new Vector3(1f, 2.2f, len - 2f) : new Vector3(len - 2f, 2.2f, 1f);
                Box(c, "CornRow", new Color(0.33f, 0.45f, 0.18f), p, s, true);
            }
        }
        else if (v < 0.5) Flat(c, "Wheat", new Color(0.62f, 0.55f, 0.28f), center + Vector3.up * 0.04f, new Vector3(size.x, 0.08f, size.z));
        else if (v < 0.7) Flat(c, "Crops", new Color(0.3f, 0.42f, 0.2f), center + Vector3.up * 0.04f, new Vector3(size.x, 0.08f, size.z));
        else if (v < 0.88) Flat(c, "Plowed", Dirt, center + Vector3.up * 0.03f, new Vector3(size.x, 0.06f, size.z));
        // 残りは牧草地(何も置かない)
    }

    // 農家の敷地: 家、赤い納屋、サイロ、トラクター、柵
    void Farmstead(Ctx c, float x0, float z0, float x1, float z1)
    {
        float cxm = (x0 + x1) / 2f, czm = (z0 + z1) / 2f;
        House(c, new Vector3(cxm - 6f, 0f, z1 - 10f), 10f, 8f, 4.5f, new Color(0.82f, 0.8f, 0.72f), new Color(0.3f, 0.2f, 0.15f));
        var barn = Box(c, "Barn", new Color(0.5f, 0.14f, 0.1f), new Vector3(cxm, 4f, z0 + 14f), new Vector3(14f, 8f, 20f), true);
        LootSpot.AddTo(barn.gameObject, "barn");
        Roof(c, new Vector3(cxm, 8f, z0 + 14f), 14f, 20f, new Color(0.25f, 0.25f, 0.27f));
        var silo = Prim.MakeShared(PrimitiveType.Cylinder, "Silo", new Color(0.6f, 0.62f, 0.64f), c.t, new Vector3(cxm + 11f, 8f, z0 + 8f), new Vector3(6f, 8f, 6f), true);
        Prim.MakeShared(PrimitiveType.Sphere, "SiloTop", new Color(0.55f, 0.57f, 0.6f), silo.transform.parent, new Vector3(cxm + 11f, 16f, z0 + 8f), new Vector3(6f, 3f, 6f));
        var tractor = Box(c, "Tractor", new Color(0.2f, 0.45f, 0.2f), new Vector3(cxm + 6f, 1.2f, czm + 4f), new Vector3(2.2f, 2.4f, 3.6f), true);
        LootSpot.AddTo(tractor.gameObject, "tractor");
        // 柵(低いので乗りこえられないが、見通しはさえぎらない)
        Color fence = new Color(0.45f, 0.36f, 0.25f);
        Box(c, "Fence", fence, new Vector3(cxm, 0.55f, z0 + 0.5f), new Vector3(x1 - x0, 1.1f, 0.15f), true);
        Box(c, "Fence", fence, new Vector3(x1 - 0.5f, 0.55f, czm), new Vector3(0.15f, 1.1f, z1 - z0), true);
        for (int i = 0; i < 3; i++) Tree(c, new Vector3(c.R(x0 + 2f, x1 - 2f), 0f, z1 - c.R(1.5f, 4f)));
    }

    // 林: 木がたくさん。ときどき小屋がある
    void Forest(Ctx c)
    {
        int n = 18 + c.rng.Next(14);
        for (int i = 0; i < n; i++) Tree(c, new Vector3(c.R(c.minX, c.maxX), 0f, c.R(c.minZ, c.maxZ)));
        if (c.Chance(0.12))
        {
            Vector3 p = new Vector3(c.R(c.minX + 8f, c.maxX - 8f), 0f, c.R(c.minZ + 8f, c.maxZ - 8f));
            var cabin = House(c, p, 6f, 5f, 3f, new Color(0.4f, 0.3f, 0.2f), new Color(0.25f, 0.2f, 0.15f));
            LootSpot.AddTo(cabin.gameObject, "cabin");
        }
        if (c.Chance(0.1)) Cars(c, 1);
    }

    // ---------------- 部品 ----------------

    // 区画を n×n に分けて、1つずつ make に渡す
    void Lots(Ctx c, int n, System.Action<float, float, float, float> make)
    {
        float w = (c.maxX - c.minX) / n, d = (c.maxZ - c.minZ) / n;
        if (w < 6f || d < 6f) return;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                make(c.minX + i * w, c.minZ + j * d, c.minX + (i + 1) * w, c.minZ + (j + 1) * d);
    }

    void Building(Ctx c, float x0, float z0, float x1, float z1, float h)
    {
        if (x1 - x0 < 4f || z1 - z0 < 4f) return;
        float g = c.R(0.26f, 0.48f);
        Color col = new Color(g, g * c.R(0.92f, 1f), g * c.R(0.85f, 0.97f));
        Box(c, "Building", col, new Vector3((x0 + x1) / 2f, h / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, h, z1 - z0), true);
        // 高いビルは屋上に小さな箱(機械室)を乗せる
        if (h > 40f && c.Chance(0.6))
            Box(c, "Rooftop", col * 0.85f, new Vector3((x0 + x1) / 2f + c.R(-3f, 3f), h + 2f, (z0 + z1) / 2f + c.R(-3f, 3f)), new Vector3(6f, 4f, 6f), false);
    }

    Transform House(Ctx c, Vector3 center, float w, float d, float h, Color wall, Color roof)
    {
        var body = Box(c, "House", wall, center + Vector3.up * (h / 2f), new Vector3(w, h, d), true);
        Roof(c, center + Vector3.up * h, w + 0.6f, d + 0.6f, roof);
        return body;
    }

    // 三角屋根: 45度回した箱を、つぶした親に入れて低い屋根にする
    void Roof(Ctx c, Vector3 pos, float w, float d, Color col)
    {
        var holder = new GameObject("Roof").transform;
        holder.SetParent(c.t, false);
        holder.position = pos;
        holder.localScale = new Vector3(1f, 0.45f, 1f);
        float s = w / Mathf.Sqrt(2f);
        var r = Prim.MakeShared(PrimitiveType.Cube, "RoofPart", col, holder, Vector3.zero, new Vector3(s, s, d));
        r.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    void Tree(Ctx c, Vector3 p)
    {
        float h = c.R(4f, 7f);
        Prim.MakeShared(PrimitiveType.Cylinder, "Trunk", new Color(0.3f, 0.22f, 0.14f), c.t, new Vector3(p.x, h / 2f, p.z), new Vector3(0.35f, h / 2f, 0.35f), true);
        float s = c.R(3f, 5f);
        Color leaf = new Color(c.R(0.14f, 0.22f), c.R(0.3f, 0.4f), c.R(0.12f, 0.18f));
        Prim.MakeShared(PrimitiveType.Sphere, "Leaves", leaf, c.t, new Vector3(p.x, h + s * 0.3f, p.z), new Vector3(s, s * 1.1f, s));
    }

    // この区画の道(西と南)に、放置車両をおおよそ n 台置く
    void Cars(Ctx c, int n)
    {
        for (int i = 0; i < n; i++)
        {
            bool west = c.wW > 0f && (c.wS <= 0f || c.Chance(0.5));
            if (west)
                Car(c, new Vector3(c.x0 + c.R(-c.wW / 3f, c.wW / 3f), 0.7f, c.R(c.z0 + 8f, c.z0 + ChunkSize - 8f)), c.R(-20f, 20f) + (c.Chance(0.5) ? 0f : 180f));
            else if (c.wS > 0f)
                Car(c, new Vector3(c.R(c.x0 + 8f, c.x0 + ChunkSize - 8f), 0.7f, c.z0 + c.R(-c.wS / 3f, c.wS / 3f)), 90f + c.R(-20f, 20f));
        }
    }

    void Car(Ctx c, Vector3 p, float yaw)
    {
        Color rust = new Color(c.R(0.2f, 0.5f), c.R(0.12f, 0.25f), c.R(0.1f, 0.2f));
        var car = Box(c, "WreckedCar", rust, p, new Vector3(1.9f, 1.4f, 4.2f), true);
        car.rotation = Quaternion.Euler(0f, yaw, 0f);
        LootSpot.AddTo(car.gameObject, "car");
    }

    void Crate(Ctx c, Vector3 p)
    {
        var crate = Box(c, "Crate", new Color(0.45f, 0.32f, 0.18f), p, new Vector3(1.1f, 1f, 1.1f), true);
        LootSpot.AddTo(crate.gameObject, "crate");
    }

    Transform Box(Ctx c, string name, Color col, Vector3 pos, Vector3 size, bool collider)
    {
        return Prim.MakeShared(PrimitiveType.Cube, name, col, c.t, pos, size, collider).transform;
    }

    // 地面や道など、平らなもの(影を落とさない、当たり判定なし)
    void Flat(Ctx c, string name, Color col, Vector3 pos, Vector3 size)
    {
        var go = Prim.MakeShared(PrimitiveType.Cube, name, col, c.t, pos, size);
        var r = go.GetComponent<Renderer>();
        if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---------------- 地図 ----------------

    static Texture2D mapTex;

    // 地区の色で塗った地図(1ピクセル = 25m)
    public static Texture2D MapTexture()
    {
        if (mapTex != null) return mapTex;
        int n = 160;
        mapTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        mapTex.filterMode = FilterMode.Point;
        mapTex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        Color[] zc =
        {
            new Color(0.35f, 0.35f, 0.38f), new Color(0.48f, 0.48f, 0.5f), new Color(0.45f, 0.58f, 0.38f),
            new Color(0.75f, 0.62f, 0.35f), new Color(0.6f, 0.66f, 0.38f), new Color(0.2f, 0.38f, 0.18f),
        };
        float step = Half * 2f / n;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float wx = -Half + (x + 0.5f) * step, wz = -Half + (y + 0.5f) * step;
                Color col = zc[(int)ZoneAt(wx, wz)];
                // 400m ごとの太い道
                float mx = Mathf.Repeat(wx + Half, 400f), mz = Mathf.Repeat(wz + Half, 400f);
                if ((mx < step || mz < step) && Mathf.Abs(wx) < Half - 50f && Mathf.Abs(wz) < Half - 50f) col = new Color(0.15f, 0.15f, 0.16f);
                px[y * n + x] = col;
            }
        }
        mapTex.SetPixels32(px);
        mapTex.Apply();
        return mapTex;
    }
}

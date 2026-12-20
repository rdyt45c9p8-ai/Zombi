using UnityEngine;

// ウェーブ制のゾンビ襲撃を管理する
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public int Wave { get; private set; }
    public int Kills { get; private set; }
    public int ToSpawn { get; private set; }
    public bool InBreak { get; private set; }
    public float BreakRemaining { get { return Mathf.Max(0f, breakEnd - Time.time); } }
    public float StartTime { get; private set; }
    public int maxAlive = 20;
    // 歩き回るゾンビの数(プレイヤーのいる地区で変わる。WorldGen.Zone の順。仮)
    public int[] roamersByZone = { 26, 22, 16, 14, 8, 10 };

    float breakEnd, nextSpawn, nextRoamer, nextDespawn;
    Health playerHealth;
    Transform zombieRoot, pickupRoot;

    void Awake()
    {
        I = this;
        ZombieAI.Alive = 0;
        ZombieAI.Roamers = 0;
        ZombieAI.All.Clear();
        zombieRoot = new GameObject("Zombies").transform;
        zombieRoot.SetParent(transform.parent, false);
        pickupRoot = new GameObject("Pickups").transform;
        pickupRoot.SetParent(transform.parent, false);
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    void Start()
    {
        StartTime = Time.time;
        var pc = PlayerController.Instance;
        playerHealth = pc.GetComponent<Health>();
        InBreak = true;
        breakEnd = Time.time + 6f;
        // 資材は WorldGen が区画ごとに置く
        // 歩き回るゾンビ(音や姿で気づいて寄ってくる)
        int n = RoamerTarget();
        for (int i = 0; i < n; i++) SpawnRoamer(35f);
        GameHUD.Toast("Survive the zombie waves!", 4f);
    }

    // ロードしたときに、ウェーブと倒した数を戻す(休みから始まる)
    public void Restore(int wave, int kills)
    {
        Wave = Mathf.Max(0, wave);
        Kills = Mathf.Max(0, kills);
        InBreak = true;
        breakEnd = Time.time + 10f;
    }

    void Update()
    {
        if (playerHealth == null) return;
        if (playerHealth.IsDead)
        {
            if (GInput.ReloadDown() && !PauseMenu.IsOpen) GameBootstrap.Restart();
            return;
        }
        Session.PlayTime += Time.deltaTime;

        // 歩き回るゾンビが少なければ、少しはなれた場所に足す。遠くにはなれたものは消す
        if (ZombieAI.Roamers < RoamerTarget() && Time.time >= nextRoamer)
        {
            nextRoamer = Time.time + 3f;
            SpawnRoamer(70f);
        }
        if (Time.time >= nextDespawn)
        {
            nextDespawn = Time.time + 2f;
            Vector3 pp = PlayerController.Instance.transform.position;
            foreach (var z in new System.Collections.Generic.List<ZombieAI>(ZombieAI.All))
                if (z != null && z.roamer && !z.Hunting && (z.transform.position - pp).sqrMagnitude > 260f * 260f) z.Despawn();
        }

        if (InBreak)
        {
            if (Time.time >= breakEnd) StartWave();
            return;
        }

        if (ToSpawn > 0)
        {
            if (Time.time >= nextSpawn && ZombieAI.Alive < maxAlive && TrySpawn())
            {
                ToSpawn--;
                nextSpawn = Time.time + Random.Range(0.6f, 1.6f);
            }
        }
        else if (ZombieAI.Alive <= 0)
        {
            InBreak = true;
            breakEnd = Time.time + 10f;
            playerHealth.Heal(30f);
            // 休みのあいだに、街に資材が少し増える(仮)
            ResourcePickup.Scatter(12, pickupRoot, new System.Random(), PlayerController.Instance.transform.position, 120f);
            GameHUD.Toast("Wave " + Wave + " cleared!  +30 HP", 3f);
            SaveSystem.Save(Session.Slot, true);   // ウェーブを守りきったら自動でセーブ
        }
    }

    void StartWave()
    {
        Wave++;
        ToSpawn = 5 + Wave * 3;
        InBreak = false;
        nextSpawn = Time.time;
        GameHUD.Toast("Wave " + Wave, 2.5f);
    }

    bool TrySpawn()
    {
        var p = PlayerController.Instance;
        if (p == null) return false;
        for (int i = 0; i < 15; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(28f, 45f);
            Vector3 pos = p.transform.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
            pos.x = Mathf.Clamp(pos.x, -WorldGen.Half + 10f, WorldGen.Half - 10f);
            pos.z = Mathf.Clamp(pos.z, -WorldGen.Half + 10f, WorldGen.Half - 10f);
            pos.y = 0.1f;
            if (Physics.CheckSphere(pos + Vector3.up * 1f, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
            ZombieAI.Create(pos, Wave, zombieRoot);
            return true;
        }
        return false;
    }

    int RoamerTarget()
    {
        var p = PlayerController.Instance;
        if (p == null) return 0;
        return roamersByZone[(int)WorldGen.ZoneAt(p.transform.position)];
    }

    // 歩き回るゾンビを、プレイヤーから minDist~180m はなれた場所に出す
    bool SpawnRoamer(float minDist)
    {
        var p = PlayerController.Instance;
        if (p == null) return false;
        for (int i = 0; i < 20; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(minDist, 180f);
            Vector3 pos = p.transform.position + new Vector3(d.x, 0f, d.y);
            pos.y = 0.1f;
            if (Mathf.Abs(pos.x) > WorldGen.Half - 10f || Mathf.Abs(pos.z) > WorldGen.Half - 10f) continue;
            if (Physics.CheckSphere(pos + Vector3.up * 1f, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
            ZombieAI.Create(pos, Mathf.Max(1, Wave), zombieRoot, true);
            return true;
        }
        return false;
    }

    public void OnZombieKilled(Vector3 pos)
    {
        Kills++;
        // 倒したゾンビが、ときどき資材を落とす(確率と数は仮)。弾はクラフトで作る
        if (Random.value < 0.45f)
        {
            float v = Random.value;
            Res t = v < 0.4f ? Res.Scrap : v < 0.65f ? Res.Powder : v < 0.85f ? Res.Cloth : Res.Food;
            ResourcePickup.Create(t, Random.Range(1, 3), new Vector3(pos.x, 0f, pos.z), pickupRoot);
        }
    }
}

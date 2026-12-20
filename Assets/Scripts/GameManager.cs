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

    float breakEnd, nextSpawn;
    Health playerHealth;
    Transform zombieRoot, pickupRoot;

    void Awake()
    {
        I = this;
        ZombieAI.Alive = 0;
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
        // 街に資材を置く(数は仮)
        ResourcePickup.Scatter(70, pickupRoot, new System.Random());
        GameHUD.Toast("Survive the zombie waves!", 4f);
    }

    void Update()
    {
        if (playerHealth == null) return;
        if (playerHealth.IsDead)
        {
            if (GInput.ReloadDown()) GameBootstrap.Restart();
            return;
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
            ResourcePickup.Scatter(12, pickupRoot, new System.Random());
            GameHUD.Toast("Wave " + Wave + " cleared!  +30 HP", 3f);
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
            pos.x = Mathf.Clamp(pos.x, -140f, 140f);
            pos.z = Mathf.Clamp(pos.z, -140f, 140f);
            pos.y = 0.1f;
            if (Physics.CheckSphere(pos + Vector3.up * 1f, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
            ZombieAI.Create(pos, Wave, zombieRoot);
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

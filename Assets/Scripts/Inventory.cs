using UnityEngine;

// 資材の種類
public enum Res { Scrap, Wood, Cloth, Powder, Food, Water }

// プレイヤーが持っている資材と、近くの資材を拾う処理
// オンライン化のときは、数の持ち主をホストにする(拾う・使うはホストに頼む形にする)
public class Inventory : MonoBehaviour
{
    public const int Count = 6;
    public static readonly string[] Names = { "金属くず", "木材", "布", "火薬", "食べ物", "水" };
    // 見た目を差し替えるときのモデルの名前(Resources/Models/<名前>)
    public static readonly string[] ModelNames = { "Scrap", "Wood", "Cloth", "Powder", "Food", "Water" };
    public static readonly Color[] Colors =
    {
        new Color(0.55f, 0.57f, 0.6f),   // 金属くず
        new Color(0.5f, 0.33f, 0.18f),   // 木材
        new Color(0.85f, 0.82f, 0.7f),   // 布
        new Color(0.25f, 0.25f, 0.22f),  // 火薬
        new Color(0.85f, 0.45f, 0.2f),   // 食べ物(缶詰)
        new Color(0.35f, 0.65f, 0.95f),  // 水
    };

    public int[] amounts = new int[Count];
    public float pickupRange = 2.5f;

    // HUDが表示に使う、いちばん近くの拾えるもの
    public ResourcePickup Nearest { get; private set; }

    PlayerController pc;
    Health health;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        // 最初から少し持たせる(仮。試してすぐクラフトできるように)
        amounts[(int)Res.Scrap] = 4;
        amounts[(int)Res.Cloth] = 2;
        amounts[(int)Res.Powder] = 4;
        amounts[(int)Res.Food] = 1;
        amounts[(int)Res.Water] = 1;
    }

    public int Get(Res r) { return amounts[(int)r]; }

    public void Add(Res r, int n) { amounts[(int)r] += n; }

    public bool Has(Res r, int n) { return amounts[(int)r] >= n; }

    public void Take(Res r, int n) { amounts[(int)r] = Mathf.Max(0, amounts[(int)r] - n); }

    void Update()
    {
        Nearest = null;
        if (health != null && health.IsDead) return;

        float best = pickupRange;
        Vector3 p = transform.position;
        foreach (var rp in ResourcePickup.All)
        {
            if (rp == null) continue;
            Vector3 d = rp.transform.position - p;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist < best) { best = dist; Nearest = rp; }
        }

        if (Nearest != null && GInput.InteractDown() && (pc == null || !pc.uiOpen))
            Pick(Nearest);
    }

    void Pick(ResourcePickup rp)
    {
        Add(rp.type, rp.amount);
        GameHUD.Toast("+" + rp.amount + " " + Names[(int)rp.type], 1.2f);
        SynthAudio.Play(SynthAudio.Empty, transform.position, 0.5f);
        SaveSystem.Taken.Add(rp.key);
        Destroy(rp.gameObject);
    }
}

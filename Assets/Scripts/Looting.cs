using UnityEngine;

// 探す(車や木箱の近くで E を押し続ける)。探している間は小さな音が出る
// 落ちている資材が近くにあるときは、そちらを拾うのが先
public class Looting : MonoBehaviour
{
    public float range = 2.2f;
    public LootSpot Target { get; private set; }
    public float Progress { get; private set; }   // 0~1

    Inventory inv;
    PlayerController pc;
    Health health;
    float noiseTick;

    void Awake()
    {
        inv = GetComponent<Inventory>();
        pc = GetComponent<PlayerController>();
        health = GetComponent<Health>();
    }

    void Update()
    {
        var prev = Target;
        Target = null;
        if (health.IsDead || pc.uiOpen || inv.Nearest != null) { Progress = 0f; return; }

        Target = LootSpot.Nearest(transform.position, range);
        if (Target == null || Target != prev || !GInput.InteractHeld()) { Progress = 0f; return; }

        Progress += Time.deltaTime / Target.searchTime;
        noiseTick -= Time.deltaTime;
        if (noiseTick <= 0f)
        {
            noiseTick = 1f;
            Noise.Make(transform.position, Noise.Search);
        }
        if (Progress >= 1f)
        {
            Progress = 0f;
            GameHUD.Toast(Target.Search(inv), 3f);
            SynthAudio.Play(SynthAudio.Swing, transform.position, 0.4f);
            Target = null;
        }
    }
}

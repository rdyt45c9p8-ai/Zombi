using System.Collections.Generic;
using UnityEngine;

// ゾンビ
// ・ウェーブのゾンビ: 最初からプレイヤーを追いかける
// ・歩き回るゾンビ(roamer): 街をうろうろしている。プレイヤーを見つけるか、音を聞くと寄ってくる。
//   しゃがんでいると見つかりにくい。しばらく見失うとあきらめる
[RequireComponent(typeof(CharacterController))]
public class ZombieAI : MonoBehaviour
{
    public static readonly List<ZombieAI> All = new List<ZombieAI>();
    public static int Alive;     // ウェーブのゾンビの数(ウェーブの終わりの判定に使う)
    public static int Roamers;   // 歩き回るゾンビの数

    public float speed = 2.5f;
    public float attackRange = 1.7f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.0f;
    public bool roamer;
    public float sightRange = 20f;   // 見える距離(しゃがむと半分。仮)
    public bool Hunting { get { return hunting; } }

    Health health;
    CharacterController cc;
    Health playerHealth;
    Survival playerSurvival;
    Transform player;
    Renderer[] rends;
    Color[] baseColors;
    float nextAttack, flashEnd, nextGroan, steerUntil, yVel, slowUntil;
    BuildPiece blockPiece;   // 行く手をふさいでいる拠点パーツ(壊しにいく)
    Vector3 steerDir, push;
    bool dead;
    // 歩き回るゾンビの状態
    bool hunting, investigating;
    Vector3 investigatePos, wanderTarget;
    float nextSense, lastSeen, nextWander, investigateUntil;

    public static ZombieAI Create(Vector3 pos, int wave, Transform parent, bool roamer = false)
    {
        var go = new GameObject("Zombie");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f); cc.stepOffset = 0.3f;

        var h = go.AddComponent<Health>();
        h.Init(50f + wave * 8f);

        var z = go.AddComponent<ZombieAI>();
        z.speed = Mathf.Min(4.2f, Random.Range(1.8f, 2.8f) + wave * 0.1f);
        z.roamer = roamer;
        z.hunting = !roamer;
        z.wanderTarget = pos;

        // Resources/Models/Zombie があればそれを使う
        var custom = Prim.TryLoadModel("Zombie", go.transform);
        if (custom == null)
        {
            Color skin = new Color(0.35f + Random.Range(0f, 0.1f), 0.5f + Random.Range(0f, 0.1f), 0.35f);
            Color cloth = new Color(Random.Range(0.2f, 0.4f), Random.Range(0.2f, 0.35f), Random.Range(0.2f, 0.3f));
            Prim.Make(PrimitiveType.Capsule, "Body", cloth, go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.85f, 0.8f));
            Prim.Make(PrimitiveType.Sphere, "Head", skin, go.transform, new Vector3(0f, 1.8f, 0.03f), Vector3.one * 0.42f);
            Prim.Make(PrimitiveType.Cube, "ArmL", skin, go.transform, new Vector3(-0.38f, 1.3f, 0.45f), new Vector3(0.14f, 0.14f, 0.8f));
            Prim.Make(PrimitiveType.Cube, "ArmR", skin, go.transform, new Vector3(0.38f, 1.3f, 0.45f), new Vector3(0.14f, 0.14f, 0.8f));
        }
        z.CacheRenderers();
        return z;
    }

    void CacheRenderers()
    {
        rends = GetComponentsInChildren<Renderer>();
        baseColors = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
            baseColors[i] = rends[i].material.HasProperty("_Color") || rends[i].material.HasProperty("_BaseColor") ? rends[i].material.color : Color.white;
    }

    void Awake()
    {
        health = GetComponent<Health>();
        cc = GetComponent<CharacterController>();
    }

    void Start()
    {
        if (roamer) Roamers++; else Alive++;
        All.Add(this);
        health.onDeath = OnDeath;
        nextGroan = Time.time + Random.Range(2f, 6f);
    }

    void OnDestroy() { All.Remove(this); }

    void OnDeath(Health h)
    {
        dead = true;
        if (roamer) Roamers--; else Alive--;
        All.Remove(this);
        cc.enabled = false;
        transform.rotation = Quaternion.Euler(-90f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.up * 0.35f;
        RestoreColors();
        if (GameManager.I != null) GameManager.I.OnZombieKilled(transform.position);
        Destroy(gameObject, 4f);
    }

    public void Hit(float dmg, Vector3 dir)
    {
        if (dead) return;
        health.Damage(dmg);
        if (!hunting) Alert();   // 撃たれたら追いかけてくる
        SynthAudio.Play(SynthAudio.Hit, transform.position + Vector3.up, 0.7f);
        flashEnd = Time.time + 0.1f;
        if (rends != null)
            foreach (var r in rends) if (r != null) r.material.color = new Color(0.9f, 0.1f, 0.1f);
        dir.y = 0f;
        push += dir.normalized * 3f;
    }

    void RestoreColors()
    {
        if (rends == null) return;
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].material.color = baseColors[i];
    }

    void Update()
    {
        if (flashEnd > 0f && Time.time >= flashEnd)
        {
            flashEnd = 0f;
            if (!dead) RestoreColors();
        }
        if (dead) return;

        if (player == null)
        {
            var pc = PlayerController.Instance;
            if (pc == null) return;
            player = pc.transform;
            playerHealth = pc.GetComponent<Health>();
            playerSurvival = pc.GetComponent<Survival>();
        }

        Vector3 to = player.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        Vector3 move = Vector3.zero;

        // 歩き回るゾンビ: プレイヤーが見えるか確かめる(0.25秒ごと)
        if (roamer && !playerHealth.IsDead && Time.time >= nextSense)
        {
            nextSense = Time.time + 0.25f;
            if (CanSense(to, dist))
            {
                lastSeen = Time.time;
                if (!hunting) Alert();
            }
            else if (hunting && Time.time - lastSeen > 10f && dist > 15f)
            {
                // 見失ったら、最後に見た場所まで行ってあきらめる
                hunting = false;
                investigating = true;
                investigatePos = player.position;
                investigateUntil = Time.time + 20f;
            }
        }
        if (investigating && Time.time > investigateUntil) investigating = false;

        if (!playerHealth.IsDead && !hunting)
        {
            // 音のした場所を見にいく、または、うろうろする
            Vector3 goal = investigating ? investigatePos : wanderTarget;
            Vector3 g = goal - transform.position;
            g.y = 0f;
            if (g.magnitude < 1.5f)
            {
                if (investigating) { investigating = false; nextWander = Time.time + Random.Range(2f, 5f); }
                else if (Time.time >= nextWander) PickWander();
            }
            else
            {
                if (Time.time >= steerUntil)
                {
                    steerDir = Steer(g.normalized);
                    steerUntil = Time.time + 0.2f;
                }
                move = steerDir * speed * (investigating ? 0.8f : 0.3f) * (Time.time < slowUntil ? 0.4f : 1f);
                if (steerDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(steerDir), Time.deltaTime * 4f);
            }
            if (!investigating && Time.time >= nextWander + 8f) PickWander();
        }
        else if (!playerHealth.IsDead)
        {
            Vector3 dir = to.normalized;
            if (dist > attackRange * 0.8f)
            {
                if (Time.time >= steerUntil)
                {
                    steerDir = Steer(dir);
                    blockPiece = PieceAhead(steerDir);
                    steerUntil = Time.time + 0.2f;
                }
                if (blockPiece != null)
                {
                    // 壁やバリケードにふさがれていたら、たたいて壊す
                    if (Time.time >= nextAttack)
                    {
                        nextAttack = Time.time + attackCooldown;
                        blockPiece.Damage(attackDamage);
                        SynthAudio.Play(SynthAudio.Hit, blockPiece.transform.position + Vector3.up, 0.5f);
                    }
                }
                else move = steerDir * speed * (Time.time < slowUntil ? 0.4f : 1f);
            }
            if (steerDir.sqrMagnitude > 0.01f || dist <= attackRange)
            {
                Vector3 face = dist <= attackRange ? dir : steerDir;
                if (face.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), Time.deltaTime * 8f);
            }
            if (dist <= attackRange && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                playerHealth.Damage(attackDamage);
                if (playerSurvival != null) playerSurvival.OnBitten();
                SynthAudio.Play(SynthAudio.Hurt, player.position, 0.8f);
                GameHUD.DamageFlash();
            }
        }

        if (Time.time >= nextGroan)
        {
            nextGroan = Time.time + Random.Range(4f, 9f);
            if (dist < 30f) SynthAudio.Play(SynthAudio.Groan, transform.position, 0.5f);
        }

        if (cc.isGrounded && yVel < 0f) yVel = -2f;
        yVel += -22f * Time.deltaTime;
        push = Vector3.Lerp(push, Vector3.zero, Time.deltaTime * 8f);
        cc.Move((move + push + Vector3.up * yVel) * Time.deltaTime);
    }

    // 罠を踏んだときなどに、しばらく遅くする
    public void Slow(float seconds) { slowUntil = Mathf.Max(slowUntil, Time.time + seconds); }

    // 音を聞いた(Noise.Make から呼ばれる)。追いかけている最中なら気にしない
    public void HearNoise(Vector3 pos)
    {
        if (dead || hunting) return;
        investigating = true;
        investigatePos = pos;
        investigateUntil = Time.time + 20f;
    }

    // プレイヤーに気づいた
    void Alert()
    {
        hunting = true;
        investigating = false;
        lastSeen = Time.time;
        SynthAudio.Play(SynthAudio.Groan, transform.position, 0.6f);
    }

    // プレイヤーが見えるか(近くにいる、または、前の方にいて間に壁がない)。しゃがんでいると見つかりにくい(仮)
    bool CanSense(Vector3 to, float dist)
    {
        var pc = PlayerController.Instance;
        bool crouch = pc != null && pc.IsCrouching;
        if (dist < (crouch ? 2f : 4f)) return true;
        float range = sightRange * (crouch ? 0.5f : 1f);
        if (dist > range) return false;
        if (!hunting && Vector3.Angle(transform.forward, to) > 60f) return false;
        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * (crouch ? 0.8f : 1.4f);
        RaycastHit h;
        if (Physics.Linecast(eye, target, out h, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<PlayerController>() == null &&
                h.collider.GetComponentInParent<ZombieAI>() == null) return false;
        }
        return true;
    }

    // うろうろする先を決める(ときどき立ち止まる)
    void PickWander()
    {
        nextWander = Time.time + Random.Range(4f, 9f);
        if (Random.value < 0.3f) { wanderTarget = transform.position; return; }
        Vector2 r = Random.insideUnitCircle.normalized * Random.Range(4f, 12f);
        Vector3 p = transform.position + new Vector3(r.x, 0f, r.y);
        p.x = Mathf.Clamp(p.x, -WorldGen.Half + 10f, WorldGen.Half - 10f);
        p.z = Mathf.Clamp(p.z, -WorldGen.Half + 10f, WorldGen.Half - 10f);
        wanderTarget = p;
    }

    // 遠くにはなれた歩き回るゾンビを消す(GameManager が使う)
    public void Despawn()
    {
        if (dead) return;
        dead = true;
        if (roamer) Roamers--; else Alive--;
        All.Remove(this);
        Destroy(gameObject);
    }

    // プレイヤーを追いかけている、歩き回るゾンビの数(HUD の「SPOTTED」に使う)
    public static int RoamersHunting()
    {
        int n = 0;
        foreach (var z in All) if (z != null && z.roamer && z.hunting && !z.dead) n++;
        return n;
    }

    // すぐ前に拠点パーツがあれば返す
    BuildPiece PieceAhead(Vector3 d)
    {
        RaycastHit h;
        Vector3 o = transform.position + Vector3.up * 0.9f;
        if (!Physics.SphereCast(o, 0.35f, d, out h, 0.9f, ~0, QueryTriggerInteraction.Ignore)) return null;
        return h.collider.GetComponentInParent<BuildPiece>();
    }

    // 建物などにぶつかりそうなら、避ける向きを探す(簡易版。NavMeshは今後対応)
    Vector3 Steer(Vector3 dir)
    {
        Vector3 o = transform.position + Vector3.up * 0.9f;
        if (!Blocked(o, dir)) return dir;
        float[] angles = { 45f, -45f, 90f, -90f, 135f, -135f };
        foreach (float a in angles)
        {
            Vector3 c = Quaternion.Euler(0f, a, 0f) * dir;
            if (!Blocked(o, c)) return c;
        }
        return dir;
    }

    bool Blocked(Vector3 o, Vector3 d)
    {
        RaycastHit h;
        if (!Physics.SphereCast(o, 0.35f, d, out h, 2f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (h.collider.GetComponentInParent<PlayerController>() != null) return false;
        if (h.collider.GetComponentInParent<ZombieAI>() != null) return false;
        return true;
    }
}

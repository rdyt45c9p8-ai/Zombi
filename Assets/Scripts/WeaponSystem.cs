using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    public enum Kind { Ranged, Melee }
    // 素材がないときの仮の形
    public enum Shape { Pistol, Shotgun, Rifle, Marksman, Sword }

    public class Weapon
    {
        public string name;
        public Kind kind;
        public float damage, range, cooldown, spread, reloadTime;
        public int pellets = 1, magSize, ammoInMag, reserve;
        public bool auto;
        public string modelName;   // Resources/Models/<modelName>.prefab があれば見た目を差し替える
        public Shape shape;
        public float aimFov = 55f;  // 覗いたときの視野(小さいほど大きく見える)
        public bool scope;          // スコープ付き(覗くとスコープの画面になる)
        public Vector3 aimPos;      // 覗いたときの銃の位置(BuildModels で形から計算する)
        public Quaternion aimRot = Quaternion.identity;   // 覗いたときの銃の傾き(前と後ろの照準を一直線にする)
        public GameObject model;
    }

    public Transform mount;
    public Weapon[] weapons;
    public int current;
    public bool Reloading { get; private set; }
    public Weapon Current { get { return weapons[current]; } }
    // 覗いている度合い(0 = 腰だめ、1 = 覗いている)
    public float AimAmount { get; private set; }
    // スコープを覗ききっている(HUDがスコープの画面を出す)
    public bool Scoped { get { return AimAmount > 0.95f && Current.scope; } }

    PlayerController pc;
    Health health;
    Camera cam;
    BuildSystem build;
    float nextFire, reloadEnd, kick, baseFov;
    Vector3 mountBasePos;

    void Awake()
    {
        // 並び順 = 数字キー 1~6。ピストル(0)とショットガン(1)の番号は弾の補給で使うので変えない
        // 数値はすべて仮(試作5で調整する)
        weapons = new Weapon[]
        {
            new Weapon { name = "PISTOL", modelName = "Pistol", shape = Shape.Pistol, kind = Kind.Ranged, aimFov = 60f,
                         damage = 25f, range = 90f, cooldown = 0.22f, spread = 0.4f,
                         magSize = 12, ammoInMag = 12, reserve = 60, reloadTime = 1.2f },
            new Weapon { name = "SHOTGUN", modelName = "Shotgun", shape = Shape.Shotgun, kind = Kind.Ranged, aimFov = 62f,
                         damage = 9f, range = 35f, cooldown = 0.9f, spread = 4f, pellets = 8,
                         magSize = 6, ammoInMag = 6, reserve = 24, reloadTime = 2.0f },
            // アサルトライフルはスコープ付き(素材の AR_45_Optic_Scope_9)
            new Weapon { name = "ASSAULT RIFLE", modelName = "AssaultRifleScope", shape = Shape.Rifle, kind = Kind.Ranged,
                         aimFov = 26f, scope = true,
                         damage = 18f, range = 110f, cooldown = 0.1f, spread = 0.7f, auto = true,
                         magSize = 30, ammoInMag = 30, reserve = 90, reloadTime = 1.8f },
            new Weapon { name = "HEAVY RIFLE", modelName = "HeavyRifle", shape = Shape.Rifle, kind = Kind.Ranged, aimFov = 55f,
                         damage = 27f, range = 110f, cooldown = 0.14f, spread = 1.0f, auto = true,
                         magSize = 30, ammoInMag = 30, reserve = 60, reloadTime = 2.2f },
            new Weapon { name = "MARKSMAN RIFLE", modelName = "MarksmanRifle", shape = Shape.Marksman, kind = Kind.Ranged, aimFov = 45f,
                         damage = 70f, range = 160f, cooldown = 0.4f, spread = 0.1f,
                         magSize = 8, ammoInMag = 8, reserve = 24, reloadTime = 2.4f },
            new Weapon { name = "SWORD", modelName = "Sword", shape = Shape.Sword, kind = Kind.Melee,
                         damage = 45f, range = 2.4f, cooldown = 0.55f },
        };
    }

    void Start()
    {
        pc = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        cam = pc.cam;
        build = GetComponent<BuildSystem>();
        baseFov = cam.fieldOfView;
        mountBasePos = mount.localPosition;
        BuildModels();
        Switch(0);
    }

    void BuildModels()
    {
        Color dark = new Color(0.12f, 0.12f, 0.13f);
        Color brown = new Color(0.35f, 0.22f, 0.12f);
        Color steel = new Color(0.75f, 0.77f, 0.8f);

        for (int i = 0; i < weapons.Length; i++)
        {
            var w = weapons[i];
            var root = new GameObject(w.name);
            root.transform.SetParent(mount, false);

            // Resources/Models/Pistol などがあればそれを使う
            var custom = Prim.TryLoadModel(w.modelName, root.transform);
            if (custom != null)
            {
                if (w.kind == Kind.Ranged) FitGun(custom.transform, root.transform);
                w.model = root;
                SetAimPos(w);
                continue;
            }

            switch (w.shape)
            {
                case Shape.Pistol:
                    Prim.Make(PrimitiveType.Cube, "Slide", dark, root.transform, new Vector3(0, 0, 0.1f), new Vector3(0.06f, 0.09f, 0.3f));
                    Prim.Make(PrimitiveType.Cube, "Grip", brown, root.transform, new Vector3(0, -0.09f, 0.0f), new Vector3(0.055f, 0.14f, 0.08f));
                    break;
                case Shape.Shotgun:
                    Prim.Make(PrimitiveType.Cube, "Barrel", dark, root.transform, new Vector3(0, 0, 0.3f), new Vector3(0.06f, 0.06f, 0.85f));
                    Prim.Make(PrimitiveType.Cube, "Pump", brown, root.transform, new Vector3(0, -0.05f, 0.35f), new Vector3(0.08f, 0.07f, 0.28f));
                    Prim.Make(PrimitiveType.Cube, "Stock", brown, root.transform, new Vector3(0, -0.04f, -0.2f), new Vector3(0.07f, 0.11f, 0.32f));
                    break;
                case Shape.Rifle:
                    Prim.Make(PrimitiveType.Cube, "Body", dark, root.transform, new Vector3(0, 0, 0.15f), new Vector3(0.07f, 0.1f, 0.55f));
                    Prim.Make(PrimitiveType.Cube, "Barrel", dark, root.transform, new Vector3(0, 0.01f, 0.6f), new Vector3(0.03f, 0.03f, 0.35f));
                    Prim.Make(PrimitiveType.Cube, "Mag", dark, root.transform, new Vector3(0, -0.11f, 0.2f), new Vector3(0.05f, 0.15f, 0.08f));
                    Prim.Make(PrimitiveType.Cube, "Stock", dark, root.transform, new Vector3(0, -0.03f, -0.25f), new Vector3(0.06f, 0.1f, 0.25f));
                    break;
                case Shape.Marksman:
                    Prim.Make(PrimitiveType.Cube, "Stock", brown, root.transform, new Vector3(0, -0.02f, 0.1f), new Vector3(0.07f, 0.09f, 0.9f));
                    Prim.Make(PrimitiveType.Cube, "Barrel", dark, root.transform, new Vector3(0, 0.03f, 0.6f), new Vector3(0.03f, 0.03f, 0.4f));
                    break;
                default:
                    root.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                    Prim.Make(PrimitiveType.Cube, "Handle", brown, root.transform, new Vector3(0, 0, 0f), new Vector3(0.05f, 0.05f, 0.22f));
                    Prim.Make(PrimitiveType.Cube, "Guard", dark, root.transform, new Vector3(0, 0, 0.12f), new Vector3(0.2f, 0.04f, 0.04f));
                    Prim.Make(PrimitiveType.Cube, "Blade", steel, root.transform, new Vector3(0, 0, 0.6f), new Vector3(0.03f, 0.09f, 0.95f));
                    break;
            }
            w.model = root;
            SetAimPos(w);
        }
    }

    // 覗いたときの位置
    // 弾は画面の真ん中に飛ぶので、前の照準(フロントサイト)の先がちょうど画面の真ん中に来るようにする。
    // 後ろの照準(リアサイト)のほうが高いときは、銃を少し傾けて、後ろと前の照準を一直線にする(仮。見た目で調整する)
    void SetAimPos(Weapon w)
    {
        w.aimPos = mountBasePos;
        w.aimRot = Quaternion.identity;
        if (w.kind != Kind.Ranged) return;
        float z = w.shape == Shape.Pistol ? 0.3f : 0.22f;
        Transform holder = w.model.transform;

        if (w.scope)
        {
            // スコープ付き: 覗ききると銃を隠すので、スコープのあたりを目の高さに合わせるだけ
            Bounds b;
            if (!LocalBounds(holder, holder, out b)) return;
            w.aimPos = new Vector3(0f, -(b.max.y - 0.035f), z);
            return;
        }

        Vector3 front, rear;
        if (!FindSights(holder, out front, out rear)) return;
        float tilt = Mathf.Atan2(rear.y - front.y, Mathf.Max(0.05f, front.z - rear.z)) * Mathf.Rad2Deg;
        tilt = Mathf.Clamp(tilt, -4f, 4f);
        w.aimRot = Quaternion.Euler(-tilt, 0f, 0f);
        Vector3 f = w.aimRot * front;
        w.aimPos = new Vector3(-f.x, -f.y, z);
    }

    // 前と後ろの照準を、部品ごとの箱から探す(仮)
    // 銃の前30%にある部品でいちばん高いところを前の照準の先、それより後ろでいちばん高いところを後ろの照準とみなす
    static bool FindSights(Transform holder, out Vector3 front, out Vector3 rear)
    {
        front = rear = Vector3.zero;
        Bounds all;
        if (!LocalBounds(holder, holder, out all)) return false;
        float frontStart = all.min.z + all.size.z * 0.7f;
        Matrix4x4 toHolder = holder.worldToLocalMatrix;
        bool hasFront = false, hasRear = false;
        foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
        {
            Bounds pb;
            if (!MeshBounds(mf, toHolder, out pb)) continue;
            if (pb.center.z >= frontStart)
            {
                if (!hasFront || pb.max.y > front.y) { front = new Vector3(pb.center.x, pb.max.y, pb.center.z); hasFront = true; }
            }
            else if (!hasRear || pb.max.y > rear.y) { rear = new Vector3(pb.center.x, pb.max.y, pb.center.z); hasRear = true; }
        }
        if (!hasFront) return false;
        if (!hasRear) rear = front;
        return true;
    }

    // 差し替えた銃の位置を、形の大きさから自動で合わせる(仮。見た目を見て調整する)
    // 素材は「前が+Z、単位はメートル」の前提。短い銃は手元から、長い銃は肩の位置から前に伸ばす
    static void FitGun(Transform model, Transform holder)
    {
        Bounds b;
        if (!LocalBounds(model, holder, out b)) return;
        float back = b.size.z < 0.45f ? -0.05f : -0.35f;
        model.localPosition += new Vector3(-b.center.x, -0.04f - b.center.y, back - b.min.z);
    }

    // holder から見た、model のすべてのメッシュを囲む箱
    static bool LocalBounds(Transform model, Transform holder, out Bounds result)
    {
        result = new Bounds();
        bool any = false;
        Matrix4x4 toHolder = holder.worldToLocalMatrix;
        foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
        {
            Bounds pb;
            if (!MeshBounds(mf, toHolder, out pb)) continue;
            if (!any) { result = pb; any = true; }
            else result.Encapsulate(pb);
        }
        return any;
    }

    // holder から見た、1つのメッシュを囲む箱
    static bool MeshBounds(MeshFilter mf, Matrix4x4 toHolder, out Bounds result)
    {
        result = new Bounds();
        if (mf.sharedMesh == null) return false;
        Bounds mb = mf.sharedMesh.bounds;
        Matrix4x4 m = toHolder * mf.transform.localToWorldMatrix;
        for (int c = 0; c < 8; c++)
        {
            Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            Vector3 p = m.MultiplyPoint3x4(corner);
            if (c == 0) result = new Bounds(p, Vector3.zero);
            else result.Encapsulate(p);
        }
        return true;
    }

    void Switch(int i)
    {
        current = i;
        Reloading = false;
        AimAmount = 0f;
        kick = 0f;
        nextFire = Time.time + 0.2f;
        for (int k = 0; k < weapons.Length; k++)
            if (weapons[k].model != null) weapons[k].model.SetActive(k == current);
    }

    public void AddAmmo(int weaponIndex, int amount)
    {
        if (weaponIndex >= 0 && weaponIndex < weapons.Length && weapons[weaponIndex].kind == Kind.Ranged)
            weapons[weaponIndex].reserve += amount;
    }

    void Update()
    {
        if (health == null || health.IsDead) { SetAim(0f); return; }

        // 建築モードの間は、武器をしまって何もしない
        bool building = build != null && build.Active;
        if (Current.model != null) Current.model.SetActive(!building && !Scoped);
        if (building) { SetAim(0f); Reloading = false; return; }

        int slot = GInput.SlotDown();
        if (slot > 0 && slot <= weapons.Length && slot - 1 != current) Switch(slot - 1);
        float scroll = GInput.Scroll();
        if (scroll > 0.1f) Switch((current + 1) % weapons.Length);
        else if (scroll < -0.1f) Switch((current + weapons.Length - 1) % weapons.Length);

        if (Reloading && Time.time >= reloadEnd) FinishReload();
        if (GInput.ReloadDown()) StartReload();

        var w = Current;
        // 右クリックを押している間、照準器(スコープ)を覗く
        bool wantAim = GInput.AimHeld() && w.kind == Kind.Ranged && !Reloading && pc.CursorLocked;
        SetAim(Mathf.MoveTowards(AimAmount, wantAim ? 1f : 0f, Time.deltaTime * 7f));

        bool wantFire = w.auto ? GInput.FireHeld() : GInput.FireDown();
        if (wantFire && pc.CursorLocked && Time.time >= nextFire && !Reloading)
        {
            if (w.kind == Kind.Ranged) FireRanged(w);
            else FireMelee(w);
        }

        AnimateMount(w);
    }

    // 覗く度合いに合わせて、視野、見回しの速さ、歩く速さを変える
    void SetAim(float a)
    {
        AimAmount = a;
        float fov = Mathf.Lerp(baseFov, Current.aimFov, a);
        if (cam != null) cam.fieldOfView = fov;
        if (pc != null)
        {
            pc.lookScale = baseFov > 0f ? fov / baseFov : 1f;
            pc.moveScale = Mathf.Lerp(1f, 0.55f, a);
            pc.allowSprint = a < 0.1f;
        }
    }

    void AnimateMount(Weapon w)
    {
        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * (w.kind == Kind.Melee ? 4f : 9f));
        Vector3 pos = Vector3.Lerp(mountBasePos, w.aimPos, AimAmount);
        Quaternion rot = Quaternion.identity;
        if (w.kind == Kind.Ranged)
        {
            float k = kick * Mathf.Lerp(1f, 0.35f, AimAmount);   // 覗いているときは反動の動きを小さく
            pos += new Vector3(0f, 0f, -0.15f) * k;
            rot = Quaternion.Euler(-10f * k, 0f, 0f);
        }
        else
        {
            float s = Mathf.Sin((1f - kick) * Mathf.PI);
            if (kick <= 0f) s = 0f;
            pos += new Vector3(-0.15f * s, 0f, 0.2f * s);
            rot = Quaternion.Euler(75f * s, 0f, -30f * s);
        }
        if (Reloading)
        {
            pos += new Vector3(0f, -0.2f, 0f);
            rot = Quaternion.Euler(25f, 0f, 0f);
        }
        mount.localPosition = pos;
        mount.localRotation = Quaternion.Slerp(Quaternion.identity, w.aimRot, AimAmount) * rot;
    }

    void StartReload()
    {
        var w = Current;
        if (w.kind != Kind.Ranged || Reloading) return;
        if (w.ammoInMag >= w.magSize || w.reserve <= 0) return;
        Reloading = true;
        reloadEnd = Time.time + w.reloadTime;
    }

    void FinishReload()
    {
        var w = Current;
        int take = Mathf.Min(w.magSize - w.ammoInMag, w.reserve);
        w.ammoInMag += take;
        w.reserve -= take;
        Reloading = false;
    }

    void FireRanged(Weapon w)
    {
        if (w.ammoInMag <= 0)
        {
            nextFire = Time.time + 0.3f;
            SynthAudio.Play(SynthAudio.Empty, transform.position, 0.6f);
            StartReload();
            return;
        }
        w.ammoInMag--;
        nextFire = Time.time + w.cooldown;
        kick = 1f;
        SynthAudio.Play(w.pellets > 1 ? SynthAudio.Shotgun : SynthAudio.Gun, cam.transform.position, 0.8f);

        Vector3 muzzle = mount.position + mount.forward * 0.5f;
        // 覗いているときは弾が散らばりにくい(ショットガンは少しだけ)
        float spread = w.spread * Mathf.Lerp(1f, w.pellets > 1 ? 0.7f : 0.25f, AimAmount);
        bool anyHit = false, anyHead = false;
        for (int i = 0; i < w.pellets; i++)
        {
            Quaternion jitter = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f);
            Vector3 dir = cam.transform.rotation * jitter * Vector3.forward;
            Vector3 end;
            RaycastHit hit;
            if (pc.AimCast(cam.transform.position, dir, w.range, out hit))
            {
                end = hit.point;
                var z = hit.collider.GetComponentInParent<ZombieAI>();
                if (z != null)
                {
                    bool head = hit.point.y > z.transform.position.y + 1.5f;
                    z.Hit(w.damage * (head ? 2f : 1f), dir);
                    anyHit = true;
                    if (head) anyHead = true;
                }
                else Spark(hit.point);
            }
            else end = cam.transform.position + dir * w.range;
            Tracer(muzzle, end);
        }
        if (anyHit) GameHUD.ShowHit(anyHead);
    }

    void FireMelee(Weapon w)
    {
        nextFire = Time.time + w.cooldown;
        kick = 1f;
        SynthAudio.Play(SynthAudio.Swing, transform.position, 0.7f);

        Vector3 fwd = transform.forward;
        Vector3 center = transform.position + Vector3.up * 1f + fwd * (w.range * 0.5f);
        var cols = Physics.OverlapSphere(center, w.range, ~0, QueryTriggerInteraction.Ignore);
        var done = new System.Collections.Generic.HashSet<ZombieAI>();
        bool any = false;
        foreach (var c in cols)
        {
            var z = c.GetComponentInParent<ZombieAI>();
            if (z == null || !done.Add(z)) continue;
            Vector3 to = z.transform.position - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d > w.range + 0.6f) continue;
            if (d > 1f && Vector3.Dot(to.normalized, fwd) < 0.3f) continue;
            z.Hit(w.damage, fwd);
            any = true;
        }
        if (any) GameHUD.ShowHit(false);
    }

    static void Tracer(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.2f) return;
        var go = Prim.Make(PrimitiveType.Cube, "Tracer", new Color(1f, 0.9f, 0.5f), null, (a + b) * 0.5f, new Vector3(0.015f, 0.015f, len));
        go.transform.rotation = Quaternion.LookRotation(d);
        Object.Destroy(go, 0.05f);
    }

    static void Spark(Vector3 p)
    {
        var go = Prim.Make(PrimitiveType.Sphere, "Spark", new Color(1f, 0.6f, 0.2f), null, p, Vector3.one * 0.15f);
        Object.Destroy(go, 0.08f);
    }
}

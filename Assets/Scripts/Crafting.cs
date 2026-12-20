using UnityEngine;

// クラフト(Tab で画面を開き、ボタンで作る)
// 作るのは「頼む → 確かめて作る」の形にしてある。オンライン化のときは TryCraft をホストに頼む形にする
public class Crafting : MonoBehaviour
{
    public class Recipe
    {
        public string name;
        public Res[] costRes;
        public int[] costAmount;
        public System.Action<Crafting> make;
        public int attach = -1;     // アタッチメントのレシピなら WeaponAttachments.Att の番号(持っている銃に付ける)
    }

    public Recipe[] recipes;
    public bool IsOpen { get; private set; }

    Inventory inv;
    WeaponSystem ws;
    Health health;
    PlayerController pc;
    Survival survival;

    // 武器の番号(WeaponSystem.Awake の並び)
    const int Pistol = 0, Shotgun = 1, Assault = 2, Heavy = 3, Marksman = 4;

    void Awake()
    {
        inv = GetComponent<Inventory>();
        ws = GetComponent<WeaponSystem>();
        health = GetComponent<Health>();
        pc = GetComponent<PlayerController>();

        // 作れるもの(数は仮。罠・拠点パーツ・武器は次の作業で足す)
        recipes = new Recipe[]
        {
            R("Pistol ammo x12", new[] { Res.Scrap, Res.Powder }, new[] { 1, 1 }, c => c.ws.AddAmmo(Pistol, 12)),
            R("Shotgun shells x6", new[] { Res.Scrap, Res.Powder }, new[] { 1, 2 }, c => c.ws.AddAmmo(Shotgun, 6)),
            R("Rifle ammo x30", new[] { Res.Scrap, Res.Powder }, new[] { 2, 2 }, c => { c.ws.AddAmmo(Assault, 30); c.ws.AddAmmo(Heavy, 30); }),
            R("Marksman ammo x8", new[] { Res.Scrap, Res.Powder }, new[] { 1, 2 }, c => c.ws.AddAmmo(Marksman, 8)),
            R("Bandage (+25 HP, stop bleeding)", new[] { Res.Cloth }, new[] { 2 }, c => { c.health.Heal(25f); c.survival.StopBleeding(); }),
            R("Medkit (+60 HP, cure all)", new[] { Res.Cloth, Res.Scrap, Res.Powder }, new[] { 3, 1, 1 }, c => { c.health.Heal(60f); c.survival.Cure(); c.survival.StopBleeding(); }),
            R("Antidote (cure infection)", new[] { Res.Powder, Res.Cloth }, new[] { 2, 1 }, c => c.survival.Cure()),
            R("Clean water x2 (filter)", new[] { Res.Cloth, Res.Wood }, new[] { 1, 1 }, c => c.inv.Add(Res.Water, 2)),
            // アタッチメント: 今持っている銃に付ける
            A(WeaponAttachments.Att.RedDot, new[] { Res.Scrap, Res.Cloth }, new[] { 3, 1 }),
            A(WeaponAttachments.Att.Scope, new[] { Res.Scrap, Res.Cloth }, new[] { 5, 2 }),
            A(WeaponAttachments.Att.Muzzle, new[] { Res.Scrap }, new[] { 3 }),
            A(WeaponAttachments.Att.Grip, new[] { Res.Scrap, Res.Wood }, new[] { 2, 1 }),
            A(WeaponAttachments.Att.Laser, new[] { Res.Scrap, Res.Powder }, new[] { 2, 1 }),
        };
    }

    void Start()
    {
        survival = GetComponent<Survival>();   // Survival は Crafting のあとに付くので Start で探す
    }

    static Recipe R(string name, Res[] res, int[] amt, System.Action<Crafting> make)
    {
        return new Recipe { name = name, costRes = res, costAmount = amt, make = make };
    }

    static Recipe A(WeaponAttachments.Att a, Res[] res, int[] amt)
    {
        var r = R(WeaponAttachments.Names[(int)a], res, amt, c => c.ws.TryAttach(c.ws.current, a));
        r.attach = (int)a;
        return r;
    }

    // 画面に出す名前(アタッチメントは、どの銃に付くかも出す)
    public string DisplayName(int i)
    {
        var r = recipes[i];
        return r.attach >= 0 ? r.name + " > " + ws.Current.name : r.name;
    }

    // 資材があっても作れない理由(アタッチメントを付けられない銃など)。作れるときは null
    public string Blocker(int i)
    {
        var r = recipes[i];
        return r.attach >= 0 ? ws.AttachBlocker(ws.current, (WeaponAttachments.Att)r.attach) : null;
    }

    public bool CanCraft(int i)
    {
        if (Blocker(i) != null) return false;
        var r = recipes[i];
        for (int k = 0; k < r.costRes.Length; k++)
            if (!inv.Has(r.costRes[k], r.costAmount[k])) return false;
        return true;
    }

    public bool TryCraft(int i)
    {
        if (i < 0 || i >= recipes.Length || health.IsDead || !CanCraft(i)) return false;
        var r = recipes[i];
        for (int k = 0; k < r.costRes.Length; k++) inv.Take(r.costRes[k], r.costAmount[k]);
        r.make(this);
        GameHUD.Toast("Crafted: " + r.name, 1.5f);
        SynthAudio.Play(SynthAudio.Swing, transform.position, 0.5f);
        return true;
    }

    public static string CostText(Recipe r)
    {
        string s = "";
        for (int k = 0; k < r.costRes.Length; k++)
        {
            if (k > 0) s += "  ";
            s += Inventory.Names[(int)r.costRes[k]] + " " + r.costAmount[k];
        }
        return s;
    }

    void Update()
    {
        if (health.IsDead) { if (IsOpen) SetOpen(false, false); return; }
        if (PauseMenu.IsOpen) return;
        if (GInput.CraftToggleDown()) SetOpen(!IsOpen, true);
        else if (IsOpen && GInput.EscapeDown()) SetOpen(false, false);
    }

    // 開いている間はマウスが出て、見回しと攻撃が止まる。Tab で閉じたらマウスをまた固定する
    void SetOpen(bool open, bool relock)
    {
        IsOpen = open;
        pc.uiOpen = open;
        if (!open && relock) pc.SetCursorLock(true);
    }
}

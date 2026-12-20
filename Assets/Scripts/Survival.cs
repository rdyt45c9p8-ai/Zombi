using UnityEngine;

// 生き残るための体の状態: 空腹、のどの渇き、スタミナ、感染、出血
// F で食べる、G で飲む。オンライン化のときは、数値の持ち主をホストにする
public class Survival : MonoBehaviour
{
    public float max = 100f;
    public float hunger = 100f, thirst = 100f, stamina = 100f;
    public bool infected;
    public bool bleeding;   // 出血中は体力が少しずつ減る。包帯か救急キットで止まる

    // 減る速さ・増える速さ(1秒あたり)。すべて仮
    public float hungerRate = 0.2f, thirstRate = 0.28f;
    public float staminaDrain = 22f, staminaRegen = 16f, jumpCost = 12f;
    public float infectChance = 0.15f;   // ゾンビにたたかれたとき感染する確率
    public float bleedChance = 0.3f;     // ゾンビにたたかれたとき出血する確率

    Health health;
    Inventory inv;
    PlayerController pc;
    float hurtTick, infectTick, bleedTick, regenDelay;
    bool exhausted;   // スタミナが0になったら、少し戻るまで走れない
    bool warnedHunger, warnedThirst;

    public bool CanSprint { get { return !exhausted && stamina > 0f; } }

    void Awake()
    {
        health = GetComponent<Health>();
        inv = GetComponent<Inventory>();
        pc = GetComponent<PlayerController>();
    }

    // スタミナを使う(足りなければ false)
    public bool UseStamina(float amount)
    {
        if (stamina < amount) return false;
        stamina -= amount;
        regenDelay = 1f;
        return true;
    }

    // ゾンビにたたかれたとき
    public void OnBitten()
    {
        if (!bleeding && Random.value < bleedChance)
        {
            bleeding = true;
            GameHUD.Toast("Bleeding!  Use a Bandage", 3f);
        }
        if (infected || Random.value >= infectChance) return;
        infected = true;
        GameHUD.Toast("Infected!  Craft an Antidote", 3f);
    }

    public void StopBleeding()
    {
        if (!bleeding) return;
        bleeding = false;
        GameHUD.Toast("Bleeding stopped", 2f);
    }

    public void Cure()
    {
        if (!infected) return;
        infected = false;
        GameHUD.Toast("Infection cured", 2f);
    }

    void Update()
    {
        if (health.IsDead) return;
        float dt = Time.deltaTime;
        bool sprinting = pc.IsSprinting;

        // 走っていると、おなかがすくのも、のどが渇くのも早い
        float mul = sprinting ? 2f : 1f;
        hunger = Mathf.Max(0f, hunger - hungerRate * mul * dt);
        thirst = Mathf.Max(0f, thirst - thirstRate * mul * dt);

        // スタミナ
        if (sprinting)
        {
            stamina = Mathf.Max(0f, stamina - staminaDrain * dt);
            regenDelay = 1f;
            if (stamina <= 0f) exhausted = true;
        }
        else
        {
            regenDelay -= dt;
            if (regenDelay <= 0f)
            {
                float regen = staminaRegen;
                if (infected) regen *= 0.5f;
                if (hunger <= 0f || thirst <= 0f) regen *= 0.5f;
                stamina = Mathf.Min(max, stamina + regen * dt);
            }
        }
        if (exhausted && stamina >= 25f) exhausted = false;

        // おなかもすいて、のども渇いていると、体力が少しずつ減る
        if (hunger <= 0f || thirst <= 0f)
        {
            hurtTick -= dt;
            if (hurtTick <= 0f)
            {
                hurtTick = 2f;
                health.Damage(hunger <= 0f && thirst <= 0f ? 2f : 1f);
            }
        }

        // 出血していると、体力が少しずつ減る
        if (bleeding)
        {
            bleedTick -= dt;
            if (bleedTick <= 0f)
            {
                bleedTick = 1.5f;
                health.Damage(1f);
            }
        }

        // 感染していると、体力が少しずつ減る
        if (infected)
        {
            infectTick -= dt;
            if (infectTick <= 0f)
            {
                infectTick = 2f;
                health.Damage(1f);
            }
        }

        // お知らせ
        if (hunger < 25f && !warnedHunger) { warnedHunger = true; GameHUD.Toast("You are hungry  [F] Eat", 2.5f); }
        if (hunger > 40f) warnedHunger = false;
        if (thirst < 25f && !warnedThirst) { warnedThirst = true; GameHUD.Toast("You are thirsty  [G] Drink", 2.5f); }
        if (thirst > 40f) warnedThirst = false;

        if (!pc.uiOpen && GInput.EatDown()) Eat();
        if (!pc.uiOpen && GInput.DrinkDown()) Drink();
    }

    void Eat()
    {
        if (!inv.Has(Res.Food, 1)) { GameHUD.Toast("No food", 1.2f); return; }
        inv.Take(Res.Food, 1);
        hunger = Mathf.Min(max, hunger + 35f);
        GameHUD.Toast("Ate food  +35", 1.2f);
    }

    void Drink()
    {
        if (!inv.Has(Res.Water, 1)) { GameHUD.Toast("No water", 1.2f); return; }
        inv.Take(Res.Water, 1);
        thirst = Mathf.Min(max, thirst + 40f);
        GameHUD.Toast("Drank water  +40", 1.2f);
    }
}

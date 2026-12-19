using UnityEngine;

public class Health : MonoBehaviour
{
    public float max = 100f;
    public float current = 100f;
    public System.Action<Health> onDeath;

    public bool IsDead { get { return current <= 0f; } }

    public void Init(float maxHealth)
    {
        max = maxHealth;
        current = maxHealth;
    }

    public void Damage(float amount)
    {
        if (IsDead) return;
        current = Mathf.Max(0f, current - amount);
        if (current <= 0f && onDeath != null) onDeath(this);
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        current = Mathf.Min(max, current + amount);
    }
}

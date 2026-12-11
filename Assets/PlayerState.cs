using UnityEngine;

public class PlayerState : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHP = 100;
    [SerializeField, Min(1)] private int maxRelaxation = 100;
    [Tooltip("HP restored by Defend before the cat responds. Cannot exceed Max HP.")]
    [SerializeField, Min(0)] private int healPerDefend = 10;

    private int currentHP;
    private int currentRelaxation;

    public int CurrentHP => currentHP;
    public int CurrentRelaxation => currentRelaxation;
    public int MaxHP => maxHP;
    public int MaxRelaxation => maxRelaxation;
    public bool IsDead => currentHP <= 0;
    public bool IsRelaxed => currentRelaxation >= maxRelaxation;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        maxRelaxation = Mathf.Max(1, maxRelaxation);
        currentHP = maxHP;
        currentRelaxation = 0;
    }

    public void GainRelaxation(int amount)
    {
        if (IsDead || amount <= 0) return;
        currentRelaxation += Mathf.Min(amount, maxRelaxation - currentRelaxation);
    }

    // DefendAction เรียกครั้งเดียวเมื่อกดป้องกัน ฟื้นเท่าที่ขาดและไม่สะสมเกราะข้ามเทิร์น
    public void Defend()
    {
        if (IsDead || healPerDefend <= 0) return;
        currentHP += Mathf.Min(healPerDefend, maxHP - currentHP);
    }

    // GameController ตรวจการกัน Heavy Attack แล้วก่อนส่งความเสียหายเข้ามา
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;
        currentHP = Mathf.Max(0, currentHP - amount);
    }
}

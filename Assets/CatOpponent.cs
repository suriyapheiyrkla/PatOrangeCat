using UnityEngine;

public enum CatMove
{
    Rest,
    NormalAttack,
    HeavyAttack
}

public class CatOpponent : MonoBehaviour
{
    [SerializeField, Min(0)] private int attackDamage = 15;
    [SerializeField, Range(0, 100)] private int dodgeChance = 30;

    // เรียกครั้งเดียวตอนเริ่มเทิร์น เลข 1 ถึง 100 มีโอกาสออกเท่ากัน
    public CatMove RandomMove()
    {
        int roll = Random.Range(1, 101);
        if (roll <= 20) return CatMove.Rest;
        if (roll <= 65) return CatMove.NormalAttack;
        return CatMove.HeavyAttack;
    }

    // สุ่มครั้งเดียวเมื่อผู้เล่นกด PAT และใช้ผลนี้ทั้งกับคะแนนและภาพแมว
    public bool TryDodge()
    {
        return Random.Range(0, 100) < dodgeChance;
    }

    // ส่งดาเมจครั้งเดียว เพื่อให้ Defend ป้องกันการโจมตีหนักได้เต็มจำนวน
    public void AttackPlayer(PlayerState player, CatMove move)
    {
        if (move == CatMove.Rest) return;
        int damage = move == CatMove.HeavyAttack ? attackDamage * 3 : attackDamage;
        player.TakeDamage(damage);
    }

#if UNITY_EDITOR
    [ContextMenu("Test Dodge")]
    private void TestDodge()
    {
        Debug.Log(TryDodge() ? "Cat dodged!" : "Pat success!", this);
    }
#endif
}

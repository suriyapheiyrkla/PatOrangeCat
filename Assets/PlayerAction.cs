// ผลของคำสั่งผู้เล่น ใช้ผลเดียวกันทั้งกับข้อความและการแสดงภาพในอนาคต
public enum ActionResult
{
    Patted,
    Dodged,
    Defended
}

// คลาสแม่กำหนดว่าทุกคำสั่งต้องรับผู้เล่นกับแมว และรายงานผลกลับมา
public abstract class PlayerAction
{
    public abstract ActionResult Execute(PlayerState player, CatOpponent cat);
}

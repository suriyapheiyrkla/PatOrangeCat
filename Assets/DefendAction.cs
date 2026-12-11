public sealed class DefendAction : PlayerAction
{
    public override ActionResult Execute(PlayerState player, CatOpponent cat)
    {
        // PlayerState.TakeDamage จะตรวจและล้างสถานะป้องกันตอนแมวสวนกลับ
        player.Defend();
        return ActionResult.Defended;
    }
}

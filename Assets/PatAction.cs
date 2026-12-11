public sealed class PatAction : PlayerAction
{
    private readonly int gain;

    public PatAction(int gain)
    {
        this.gain = gain;
    }

    public override ActionResult Execute(PlayerState player, CatOpponent cat)
    {
        // สุ่มเพียงครั้งเดียว ถ้าแมวหลบก็จบคำสั่งทันที
        if (cat.TryDodge())
            return ActionResult.Dodged;

        player.GainRelaxation(gain);
        return ActionResult.Patted;
    }
}

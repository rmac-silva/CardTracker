public interface ICardInfo
{
    int TimesPlayed { get; set; }
    int TimesDrawn { get; set; }
}

public struct AttackCardInfo : ICardInfo
{
    public int TimesPlayed { get; set; }
    public int TimesDrawn { get; set; }
}

public struct SkillCardInfo : ICardInfo
{
    public int TimesPlayed { get; set; }
    public int TimesDrawn { get; set; }
}

public struct PowerCardInfo : ICardInfo
{
    public int TimesPlayed { get; set; }
    public int TimesDrawn { get; set; }
    public int RoundsActive { get; set; }
    public int TotalRoundsPassed { get; set; }
}

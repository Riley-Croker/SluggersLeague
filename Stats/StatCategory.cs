namespace SluggersLeague.Stats;

/// <summary>Which minimum a rate stat needs before a player counts for leaders and records.</summary>
public enum Qualifier { None, Batting, Pitching }

/// <summary>
/// One stat that leaderboards and records rank on: how to read it from a total, how to
/// show it, and which direction is best.
/// </summary>
public sealed record StatCategory(
    string Label,
    Func<StatTotals, int, double?> Value,
    Func<double, string> Show,
    bool LowerIsBetter = false,
    Qualifier Qualifier = Qualifier.None)
{
    private static string Whole(double v) => ((int)v).ToString();
    private static string Ip(double outs) => Format.Innings((int)outs);

    private static StatCategory Count(string label, Func<StatTotals, int> value) =>
        new(label, (t, _) => value(t), Whole);

    public static readonly StatCategory[] Batting =
    [
        new("Batting average", (t, _) => t.Average, v => Format.Rate(v), Qualifier: Qualifier.Batting),
        new("On-base %", (t, _) => t.OnBase, v => Format.Rate(v), Qualifier: Qualifier.Batting),
        new("Slugging %", (t, _) => t.Slugging, v => Format.Rate(v), Qualifier: Qualifier.Batting),
        new("OPS", (t, _) => t.Ops, v => Format.Rate(v), Qualifier: Qualifier.Batting),
        Count("Hits", t => t.Hits),
        Count("Home runs", t => t.HomeRuns),
        Count("RBI", t => t.RunsBattedIn),
        Count("Runs", t => t.Runs),
        Count("Doubles", t => t.Doubles),
        Count("Triples", t => t.Triples),
        Count("Walks", t => t.Walks),
    ];

    public static readonly StatCategory[] Pitching =
    [
        new("ERA", (t, n) => t.Era(n), v => Format.Decimal2(v), LowerIsBetter: true, Qualifier: Qualifier.Pitching),
        new("WHIP", (t, _) => t.Whip, v => Format.Decimal2(v), LowerIsBetter: true, Qualifier: Qualifier.Pitching),
        new("Strikeouts per 7", (t, n) => t.StrikeoutsPerGame(n), v => Format.Decimal2(v), Qualifier: Qualifier.Pitching),
        Count("Wins", t => t.Wins),
        Count("Strikeouts", t => t.PitchingStrikeouts),
        new("Innings", (t, _) => t.OutsPitched, Ip),
    ];

    public static readonly StatCategory[] Fielding =
    [
        Count("Double plays", t => t.DoublePlays),
        Count("Triple plays", t => t.TriplePlays),
        Count("Assists", t => t.Assists),
        Count("Buddy jumps", t => t.BuddyJumps),
    ];

    /// <summary>The "records" nobody wants, which the league's sheet tracked anyway.</summary>
    public static readonly StatCategory[] Dubious =
    [
        Count("Strikeouts (batting)", t => t.Strikeouts),
        Count("Grounded into DP", t => t.GroundedIntoDoublePlays),
        Count("Earned runs allowed", t => t.EarnedRuns),
        Count("Losses", t => t.Losses),
        Count("Errors", t => t.Errors),
        Count("Item errors", t => t.ItemErrors),
    ];
}

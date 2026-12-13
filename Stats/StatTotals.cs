using SluggersLeague.Data.Entities;

namespace SluggersLeague.Stats;

/// <summary>
/// A running total of stat lines (a game, a season, a team, a career) plus the rate
/// stats calculated from it. Only counting stats are stored anywhere; every average is
/// worked out here, so a fix to one game's line flows through to every page.
/// </summary>
public sealed class StatTotals
{
    // Distinct game ids, so a team total counts 10 games, not 10 games x 9 players.
    private readonly HashSet<int> _games = [];
    private readonly HashSet<int> _gamesPitched = [];

    /// <summary>Games with a box score. Season 1 summary lines have none, so this undercounts there.</summary>
    public int Games => _games.Count;

    public int AtBats { get; private set; }
    public int Hits { get; private set; }
    public int Doubles { get; private set; }
    public int Triples { get; private set; }
    public int HomeRuns { get; private set; }
    public int Runs { get; private set; }
    public int RunsBattedIn { get; private set; }
    public int Walks { get; private set; }
    public int Strikeouts { get; private set; }
    public int GroundedIntoDoublePlays { get; private set; }

    public int OutsPitched { get; private set; }
    public int EarnedRuns { get; private set; }
    public int WalksHitsAllowed { get; private set; }
    public int PitchingStrikeouts { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    /// <summary>Games with at least one out recorded as a pitcher.</summary>
    public int GamesPitched => _gamesPitched.Count;

    public int DoublePlays { get; private set; }
    public int TriplePlays { get; private set; }
    public int Errors { get; private set; }
    public int BuddyJumps { get; private set; }
    public int Assists { get; private set; }
    public int ItemErrors { get; private set; }

    public static StatTotals Of(IEnumerable<StatLine> lines)
    {
        var t = new StatTotals();
        foreach (var line in lines) t.Add(line);
        return t;
    }

    public static StatTotals Of(IEnumerable<StatTotals> totals)
    {
        var t = new StatTotals();
        foreach (var other in totals) t.Add(other);
        return t;
    }

    public void Add(StatLine s)
    {
        if (s.GameId is { } gameId)
        {
            _games.Add(gameId);
            if (s.OutsPitched > 0) _gamesPitched.Add(gameId);
        }
        AtBats += s.AtBats; Hits += s.Hits; Doubles += s.Doubles; Triples += s.Triples;
        HomeRuns += s.HomeRuns; Runs += s.Runs; RunsBattedIn += s.RunsBattedIn; Walks += s.Walks;
        Strikeouts += s.Strikeouts; GroundedIntoDoublePlays += s.GroundedIntoDoublePlays;
        OutsPitched += s.OutsPitched; EarnedRuns += s.EarnedRuns; WalksHitsAllowed += s.WalksHitsAllowed;
        PitchingStrikeouts += s.PitchingStrikeouts;
        if (s.IsWinningPitcher) Wins++;
        if (s.IsLosingPitcher) Losses++;
        DoublePlays += s.DoublePlays; TriplePlays += s.TriplePlays; Errors += s.Errors;
        BuddyJumps += s.BuddyJumps; Assists += s.Assists; ItemErrors += s.ItemErrors;
    }

    public void Add(StatTotals o)
    {
        _games.UnionWith(o._games); _gamesPitched.UnionWith(o._gamesPitched);
        AtBats += o.AtBats; Hits += o.Hits; Doubles += o.Doubles; Triples += o.Triples;
        HomeRuns += o.HomeRuns; Runs += o.Runs; RunsBattedIn += o.RunsBattedIn; Walks += o.Walks;
        Strikeouts += o.Strikeouts; GroundedIntoDoublePlays += o.GroundedIntoDoublePlays;
        OutsPitched += o.OutsPitched; EarnedRuns += o.EarnedRuns; WalksHitsAllowed += o.WalksHitsAllowed;
        PitchingStrikeouts += o.PitchingStrikeouts; Wins += o.Wins; Losses += o.Losses;
        DoublePlays += o.DoublePlays; TriplePlays += o.TriplePlays; Errors += o.Errors;
        BuddyJumps += o.BuddyJumps; Assists += o.Assists; ItemErrors += o.ItemErrors;
    }

    // ---- Rates. Null when there's nothing to divide by, shown as "—". ----------------

    public int Singles => Hits - Doubles - Triples - HomeRuns;
    public int TotalBases => Singles + 2 * Doubles + 3 * Triples + 4 * HomeRuns;
    public int PlateAppearances => AtBats + Walks;
    public double Innings => OutsPitched / 3.0;

    public double? Average => AtBats == 0 ? null : (double)Hits / AtBats;
    public double? OnBase => PlateAppearances == 0 ? null : (double)(Hits + Walks) / PlateAppearances;
    public double? Slugging => AtBats == 0 ? null : (double)TotalBases / AtBats;
    public double? Ops => OnBase is { } obp && Slugging is { } slg ? obp + slg : null;

    /// <summary>Earned runs per full game, which is 7 innings in this league, not 9.</summary>
    public double? Era(int inningsPerGame) => OutsPitched == 0 ? null : EarnedRuns * inningsPerGame / Innings;
    public double? StrikeoutsPerGame(int inningsPerGame) =>
        OutsPitched == 0 ? null : PitchingStrikeouts * inningsPerGame / Innings;
    public double? Whip => OutsPitched == 0 ? null : WalksHitsAllowed / Innings;

    public bool HasBatting => PlateAppearances > 0;
    public bool HasPitching => OutsPitched > 0 || Wins > 0 || Losses > 0;
    public bool HasFielding => DoublePlays + TriplePlays + Errors + BuddyJumps + Assists + ItemErrors > 0;
}

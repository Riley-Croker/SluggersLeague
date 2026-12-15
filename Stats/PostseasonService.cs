using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Stats;

/// <summary>The league's names for the playoff rounds (Division Series, Division Championship, Grand Slam Series).</summary>
public static class PlayoffNames
{
    public static string Round(PlayoffRound round) => round switch
    {
        PlayoffRound.DivisionSeries => "Division Series",
        PlayoffRound.DivisionChampionship => "Division Championship",
        _ => "Grand Slam Series",
    };

    /// <summary>"Left Division Series", "Right Division Championship", or "Grand Slam Series" for the final.</summary>
    public static string Series(PlayoffRound round, Division? division) => (round, division) switch
    {
        (_, null) => Round(round),
        _ => $"{division} {Round(round)}",
    };

    public static string Award(AwardType award) => award switch
    {
        AwardType.Mvp => "MVP",
        AwardType.CyWiggler => "Cy Wiggler",
        AwardType.PlatinumGlove => "Platinum Glove",
        _ => "LVP",
    };

    public const string ChampionIcon = "🏆";
    public const string AllStarIcon = "⭐";

    /// <summary>Each award's emoji. Wiggler is a caterpillar.</summary>
    public static string AwardIcon(AwardType award) => award switch
    {
        AwardType.Mvp => "👑",
        AwardType.CyWiggler => "🐛",
        AwardType.PlatinumGlove => "🧤",
        _ => "🤡",
    };

    /// <summary>One line on what the award is for.</summary>
    public static string AwardBlurb(AwardType award) => award switch
    {
        AwardType.Mvp => "Most valuable player",
        AwardType.CyWiggler => "Best pitcher",
        AwardType.PlatinumGlove => "Best fielder",
        _ => "Least valuable player",
    };

    public static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };
}

/// <summary>A playoff series and its games (none when only the winner was kept).</summary>
public sealed record BracketSeries(PlayoffSeries Series, IReadOnlyList<Game> Games)
{
    public string Name => PlayoffNames.Series(Series.Round, Series.Division);

    public bool HasScores => Games.Any(g => g.HomeScore is not null);

    public int WinsFor(int teamId) => Games.Count(g => g.HomeScore is not null &&
        (g.HomeTeamId == teamId ? g.HomeScore > g.AwayScore : g.AwayTeamId == teamId && g.AwayScore > g.HomeScore));

    public Team? Loser => Series.WinnerTeamId is null ? null
        : Series.WinnerTeamId == Series.HigherSeedTeamId ? Series.LowerSeedTeam : Series.HigherSeedTeam;

    /// <summary>"2–0", or null when the games weren't kept.</summary>
    public string? Score => Series.WinnerTeamId is int w ? ScoreFor(w) : null;

    /// <summary>The series score from one team's side ("0–2" for the loser), or null when the games weren't kept.</summary>
    public string? ScoreFor(int teamId)
    {
        if (!HasScores) return null;
        var other = teamId == Series.HigherSeedTeamId ? Series.LowerSeedTeamId : Series.HigherSeedTeamId;
        return $"{WinsFor(teamId)}–{WinsFor(other)}";
    }
}

/// <summary>A season's playoffs, round by round.</summary>
public sealed record Bracket(IReadOnlyList<BracketSeries> Series)
{
    public BracketSeries? Get(PlayoffRound round, Division? division = null) =>
        Series.FirstOrDefault(s => s.Series.Round == round && s.Series.Division == division);

    public BracketSeries? Final => Get(PlayoffRound.Championship);

    public Team? Champion => Final?.Series.WinnerTeam;
}

/// <summary>A character's finish in an award vote, for their page.</summary>
public sealed record AwardFinish(int SeasonNumber, AwardType Award, int Place);

/// <summary>Reads how seasons ended: playoff series and award votes.</summary>
public class PostseasonService(SluggersDbContext db, LeagueService league)
{
    /// <summary>The season's bracket, or null if it has no playoff series yet.</summary>
    public async Task<Bracket?> BracketAsync(int seasonId, IReadOnlyList<Game> seasonGames, CancellationToken ct = default)
    {
        var series = await db.PlayoffSeries.AsNoTracking()
            .Include(s => s.HigherSeedTeam).ThenInclude(t => t.Owner)
            .Include(s => s.LowerSeedTeam).ThenInclude(t => t.Owner)
            .Include(s => s.WinnerTeam).ThenInclude(t => t!.Owner)
            .Where(s => s.SeasonId == seasonId)
            .ToListAsync(ct);
        if (series.Count == 0) return null;

        var playoffGames = seasonGames.Where(g => g.Stage == GameStage.Playoffs).ToList();
        bool Between(Game g, PlayoffSeries s) => g.PlayoffRound == s.Round &&
            new[] { g.HomeTeamId, g.AwayTeamId }.Order().SequenceEqual(new[] { s.HigherSeedTeamId, s.LowerSeedTeamId }.Order());

        return new Bracket(series
            .OrderBy(s => s.Round).ThenBy(s => s.Division)
            .Select(s => new BracketSeries(s, playoffGames.Where(g => Between(g, s)).OrderBy(g => g.SeriesGameNumber).ToList()))
            .ToList());
    }

    /// <summary>Every finalist in every award vote of the season, winners first.</summary>
    public Task<List<AwardVote>> AwardsAsync(int seasonId, CancellationToken ct = default) =>
        db.AwardVotes.AsNoTracking()
            .Include(a => a.Character).Include(a => a.Team)
            .Where(a => a.SeasonId == seasonId)
            .OrderBy(a => a.Place)
            .ToListAsync(ct);

    /// <summary>The season's All-Stars, both divisions.</summary>
    public Task<List<AllStar>> AllStarsAsync(int seasonId, CancellationToken ct = default) =>
        db.AllStars.AsNoTracking()
            .Include(a => a.Character).Include(a => a.Team)
            .Where(a => a.SeasonId == seasonId)
            .ToListAsync(ct);

    /// <summary>Seasons in which the character was an All-Star.</summary>
    public Task<List<int>> AllStarSeasonsAsync(int characterId, CancellationToken ct = default) =>
        db.AllStars.Where(a => a.CharacterId == characterId)
            .Select(a => a.Season.Number).OrderBy(n => n)
            .ToListAsync(ct);

    /// <summary>Which seasons have award votes (for the season picker on the Awards page).</summary>
    public Task<List<int>> SeasonsWithAwardsAsync(CancellationToken ct = default) =>
        db.AwardVotes.Select(a => a.Season.Number).Distinct().ToListAsync(ct);

    /// <summary>A character's award finishes across all seasons, best first.</summary>
    public Task<List<AwardFinish>> AwardFinishesAsync(int characterId, CancellationToken ct = default) =>
        db.AwardVotes.AsNoTracking()
            .Where(a => a.CharacterId == characterId)
            .OrderBy(a => a.Place).ThenBy(a => a.Season.Number)
            .Select(a => new AwardFinish(a.Season.Number, a.Award, a.Place))
            .ToListAsync(ct);

    /// <summary>
    /// Seasons in which the character was on the champion's final roster. Someone traded away
    /// mid-season played for the winner but doesn't get the ring.
    /// </summary>
    public async Task<List<int>> ChampionshipSeasonsAsync(int characterId, CancellationToken ct = default)
    {
        var titles = await db.PlayoffSeries.AsNoTracking()
            .Where(s => s.Round == PlayoffRound.Championship && s.WinnerTeamId != null)
            .Select(s => new { s.SeasonId, s.Season.Number, Winner = s.WinnerTeamId!.Value })
            .ToListAsync(ct);

        var seasons = new List<int>();
        foreach (var t in titles)
        {
            var rosters = await league.RostersAsync(t.SeasonId, ct);
            if (rosters.GetValueOrDefault(t.Winner)?.Any(c => c.Id == characterId) == true) seasons.Add(t.Number);
        }
        return seasons.Order().ToList();
    }

    /// <summary>How far the team got: the last series it played, or null if it missed the playoffs.</summary>
    public async Task<BracketSeries?> TeamFinishAsync(Team team, IReadOnlyList<Game> seasonGames, CancellationToken ct = default)
    {
        var bracket = await BracketAsync(team.SeasonId, seasonGames, ct);
        return bracket?.Series
            .Where(s => s.Series.HigherSeedTeamId == team.Id || s.Series.LowerSeedTeamId == team.Id)
            .MaxBy(s => s.Series.Round);
    }
}

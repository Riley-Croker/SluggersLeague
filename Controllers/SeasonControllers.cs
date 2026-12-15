using Microsoft.AspNetCore.Mvc;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

// The pages that show one season at a time. Each takes ?season=N and defaults to the
// latest season with anything recorded.

public abstract class SeasonControllerBase(LeagueService league) : Controller
{
    protected LeagueService League => league;

    /// <returns>Null when ?season= names a season that doesn't exist.</returns>
    protected async Task<(Season Season, List<Season> All)?> SeasonAsync(int? number, CancellationToken ct)
    {
        var season = await league.FindSeasonAsync(number, ct);
        return season is null ? null : (season, await league.SeasonsAsync(ct));
    }
}

public class HomeController(LeagueService league, PostseasonService postseason) : SeasonControllerBase(league)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        if (await SeasonAsync(season, ct) is not var (s, all)) return NotFound();

        var allGames = await League.GamesAsync(s.Id, ct);
        var games = allGames.Where(g => g.HomeScore is not null).ToList();
        var latest = games.Count == 0 ? [] : games.Where(g => g.Stage == games[^1].Stage && g.Week == games[^1].Week
                                                         && g.PlayoffRound == games[^1].PlayoffRound).ToList();

        var players = await League.PlayerSeasonsAsync(s.Id, ct);
        var qualifiers = await League.QualifiersAsync(s, ct);
        var leaders = new[] { "OPS", "Home runs", "ERA" }
            .Select(label => StatCategory.Batting.Concat(StatCategory.Pitching).Single(c => c.Label == label))
            .Select(c => (c, Leaderboard.Top(players, c, _ => qualifiers, 3))).ToList();

        var standings = await League.StandingsAsync(s, ct);
        var rosters = await League.RostersAsync(s.Id, ct);
        return View(new HomePage
        {
            Season = s, Seasons = all,
            Standings = standings,
            Teams = standings.Select(r => new TeamCard(r, rosters.GetValueOrDefault(r.Team.Id)?.Count ?? 0)).ToList(),
            LatestGames = latest,
            Leaders = leaders,
            Champion = (await postseason.BracketAsync(s.Id, allGames, ct))?.Champion,
            AwardWinners = (await postseason.AwardsAsync(s.Id, ct)).Where(a => a.Place == 1).OrderBy(a => a.Award).ToList(),
        });
    }

    [Route("error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

[Route("standings")]
public class StandingsController(LeagueService league) : SeasonControllerBase(league)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        if (await SeasonAsync(season, ct) is not var (s, all)) return NotFound();
        return View(new StandingsPage { Season = s, Seasons = all, Rows = await League.StandingsAsync(s, ct) });
    }
}

[Route("schedule")]
public class ScheduleController(LeagueService league, PostseasonService postseason) : SeasonControllerBase(league)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        if (await SeasonAsync(season, ct) is not var (s, all)) return NotFound();
        var games = await League.GamesAsync(s.Id, ct);
        return View(new SchedulePage
        {
            Season = s, Seasons = all, Games = games,
            Bracket = await postseason.BracketAsync(s.Id, games, ct),
        });
    }
}

[Route("leaders")]
public class LeadersController(LeagueService league) : SeasonControllerBase(league)
{
    private const int ShowTop = 5;

    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        if (await SeasonAsync(season, ct) is not var (s, all)) return NotFound();

        var players = await League.PlayerSeasonsAsync(s.Id, ct);
        var qualifiers = await League.QualifiersAsync(s, ct);
        IReadOnlyList<(StatCategory, List<Leaderboard.Entry>)> Boards(StatCategory[] categories) =>
            categories.Select(c => (c, Leaderboard.Top(players, c, _ => qualifiers, ShowTop))).ToList();

        return View(new LeadersPage
        {
            Season = s, Seasons = all, Qualifiers = qualifiers,
            Groups =
            [
                ("Batting", Boards(StatCategory.Batting)),
                ("Pitching", Boards(StatCategory.Pitching)),
                ("Fielding", Boards(StatCategory.Fielding)),
                ("Hall of shame", Boards(StatCategory.Dubious)),
            ],
        });
    }
}

[Route("awards")]
public class AwardsController(LeagueService league, PostseasonService postseason) : SeasonControllerBase(league)
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        // With no ?season=, show the latest season that has awards, not one still being played.
        season ??= (await postseason.SeasonsWithAwardsAsync(ct)).DefaultIfEmpty().Max() is var n and > 0 ? n : null;
        if (await SeasonAsync(season, ct) is not var (s, all)) return NotFound();

        var votes = await postseason.AwardsAsync(s.Id, ct);
        return View(new AwardsPage
        {
            Season = s, Seasons = all,
            Awards = votes.GroupBy(v => v.Award).OrderBy(g => g.Key)
                .Select(g => new AwardResults(g.Key, g.OrderBy(v => v.Place).ToList()))
                .ToList(),
            AllStars = await postseason.AllStarsAsync(s.Id, ct),
        });
    }
}

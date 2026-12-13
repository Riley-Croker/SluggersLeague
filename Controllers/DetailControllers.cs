using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

// Pages for one thing: a game's box score, a team, a character, and the all-time records.

[Route("games")]
public class GamesController(SluggersDbContext db) : Controller
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, CancellationToken ct)
    {
        var game = await db.Games.AsNoTracking()
            .Include(g => g.Season).Include(g => g.Field)
            .Include(g => g.HomeTeam).ThenInclude(t => t.Owner)
            .Include(g => g.AwayTeam).ThenInclude(t => t.Owner)
            .Include(g => g.StatLines).ThenInclude(l => l.Character)
            .AsSplitQuery()
            .FirstOrDefaultAsync(g => g.Id == id, ct);
        if (game is null) return NotFound();

        // Lines are stored in batting order, so id order is lineup order.
        BoxSide Side(Team team, int? score) =>
            new(team, score, game.StatLines.Where(l => l.TeamId == team.Id).OrderBy(l => l.Id).ToList());

        return View(new GamePage
        {
            Game = game,
            Away = Side(game.AwayTeam, game.AwayScore),
            Home = Side(game.HomeTeam, game.HomeScore),
        });
    }
}

[Route("teams")]
public class TeamsController(SluggersDbContext db, LeagueService league) : Controller
{
    private static readonly string[] PositionOrder = ["P", "SP", "C", "1B", "2B", "3B", "SS", "LF", "CF", "RF"];

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, CancellationToken ct)
    {
        var team = await db.Teams.AsNoTracking()
            .Include(t => t.Season).Include(t => t.Owner).Include(t => t.HomeField)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (team is null) return NotFound();
        var season = team.Season;

        var lines = await db.StatLines.AsNoTracking().Include(l => l.Character)
            .Where(l => l.TeamId == id).ToListAsync(ct);
        var rosters = await league.RostersAsync(season.Id, ct);

        var roster = (rosters.GetValueOrDefault(id) ?? [])
            .Select(c =>
            {
                var mine = lines.Where(l => l.CharacterId == c.Id).ToList();
                var position = mine.Where(l => l.Position is not null).GroupBy(l => l.Position)
                    .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
                return new RosterEntry(c, position, mine.Count(l => l.GameId is not null));
            })
            .OrderBy(r => r.Position is null ? 99 : Array.IndexOf(PositionOrder, r.Position) is var i and >= 0 ? i : 98)
            .ThenBy(r => r.Character.Name)
            .ToList();

        var playerRows = lines.GroupBy(l => l.CharacterId)
            .Select(g => new StatTableRow(g.First().Character.Name, Url.Action("Show", "Players", new { id = g.Key }),
                null, StatTotals.Of(g), season.InningsPerGame, Portrait: g.First().Character.Name))
            .OrderBy(r => r.Label).ToList();
        playerRows.Add(new StatTableRow("Team total", null, null, StatTotals.Of(lines), season.InningsPerGame, IsTotal: true));

        return View(new TeamPage
        {
            Team = team,
            SeasonTeams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id && t.League == League.Majors)
                .OrderBy(t => t.Name).ToListAsync(ct),
            Standing = (await league.StandingsAsync(season, ct)).FirstOrDefault(r => r.Team.Id == id),
            Roster = roster,
            Games = (await league.GamesAsync(season.Id, ct))
                .Where(g => g.HomeTeamId == id || g.AwayTeamId == id).ToList(),
            Players = new StatTable(playerRows),
            Moves = await db.RosterMoves.AsNoTracking()
                .Include(m => m.Character).Include(m => m.FromTeam).Include(m => m.ToTeam)
                .Where(m => m.Type != RosterMoveType.Draft && (m.FromTeamId == id || m.ToTeamId == id))
                .OrderBy(m => m.Week).ThenBy(m => m.Date).ThenBy(m => m.Id)
                .ToListAsync(ct),
        });
    }
}

[Route("players")]
public class PlayersController(SluggersDbContext db, LeagueService league) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var lines = await db.StatLines.AsNoTracking().Include(l => l.Character).Include(l => l.Season)
            .ToListAsync(ct);
        var current = await CurrentTeamsAsync(ct);

        var players = lines.GroupBy(l => l.CharacterId)
            .Select(g => new PlayerListItem(
                g.First().Character,
                string.Join(", ", g.Select(l => l.Season.Number).Distinct().Order()),
                current.GetValueOrDefault(g.Key)?.Name,
                StatTotals.Of(g)))
            .OrderBy(p => p.Character.Name).ToList();
        return View(new PlayersPage { Players = players });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id, CancellationToken ct)
    {
        var character = await db.Characters.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (character is null) return NotFound();

        var lines = await db.StatLines.AsNoTracking()
            .Include(l => l.Season).Include(l => l.Team)
            .Include(l => l.Game!).ThenInclude(g => g.HomeTeam)
            .Include(l => l.Game!).ThenInclude(g => g.AwayTeam)
            .Where(l => l.CharacterId == id)
            .AsSplitQuery()
            .ToListAsync(ct);

        // One row per season and team; a season split between teams also gets a total row.
        var rows = new List<StatTableRow>();
        foreach (var season in lines.GroupBy(l => l.SeasonId).Select(g => (Season: g.First().Season, Lines: g.ToList()))
                     .OrderBy(s => s.Season.Number))
        {
            // Group by id: no-tracking queries give every line its own Team object.
            var byTeam = season.Lines.GroupBy(l => l.TeamId)
                .OrderBy(g => g.Min(l => l.Game?.PlayedAt ?? DateTime.MinValue)).ToList();
            foreach (var team in byTeam)
                rows.Add(new StatTableRow($"Season {season.Season.Number}",
                    Url.Action("Show", "Teams", new { id = team.Key }), team.First().Team.Name,
                    StatTotals.Of(team), season.Season.InningsPerGame));
            if (byTeam.Count > 1)
                rows.Add(new StatTableRow($"Season {season.Season.Number}", null, "all teams",
                    StatTotals.Of(season.Lines), season.Season.InningsPerGame, IsTotal: true));
        }
        if (lines.Count > 0)
            rows.Add(new StatTableRow("Career", null, null, StatTotals.Of(lines), IsTotal: true));

        return View(new PlayerPage
        {
            Character = character,
            CurrentTeam = (await CurrentTeamsAsync(ct)).GetValueOrDefault(id),
            Seasons = new StatTable(rows, FirstColumn: "Season"),
            GameLog = lines.Where(l => l.Game is not null)
                .OrderBy(l => l.Season.Number).ThenBy(l => l.Game!.Stage).ThenBy(l => l.Game!.Week)
                .ThenBy(l => l.Game!.PlayedAt).ThenBy(l => l.GameId).ToList(),
        });
    }

    /// <summary>Character id → team they're on in the latest season with anything recorded.</summary>
    private async Task<Dictionary<int, Team>> CurrentTeamsAsync(CancellationToken ct)
    {
        var season = await league.FindSeasonAsync(null, ct);
        if (season is null) return [];
        var teams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id).ToDictionaryAsync(t => t.Id, ct);
        return (await league.RostersAsync(season.Id, ct))
            .SelectMany(r => r.Value.Select(c => (c.Id, Team: teams[r.Key])))
            .ToDictionary(x => x.Id, x => x.Team);
    }
}

[Route("records")]
public class RecordsController(SluggersDbContext db, LeagueService league) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var seasons = await league.SeasonsAsync(ct);
        var qualifiers = new Dictionary<int, Qualifiers>();
        foreach (var s in seasons) qualifiers[s.Number] = await league.QualifiersAsync(s, ct);

        // Single season: every character's season totals, all seasons together.
        var playerSeasons = await league.PlayerSeasonsAsync(null, ct);
        RecordGroup SeasonGroup(string name, StatCategory[] categories) => new(name, categories
            .Select(c => Record(c, Leaderboard.Top(playerSeasons, c, p => qualifiers[p.SeasonNumber], 1),
                p => (p.CharacterId, p.Name, $"Season {p.SeasonNumber}, {p.TeamNames}", (int?)null)))
            .Where(r => r is not null).ToList()!);

        // Single game: each box-score line on its own. Rate stats and W/L mean little for one game.
        var gameLines = await db.StatLines.AsNoTracking()
            .Include(l => l.Character).Include(l => l.Team).Include(l => l.Season)
            .Include(l => l.Game!).ThenInclude(g => g.HomeTeam)
            .Include(l => l.Game!).ThenInclude(g => g.AwayTeam)
            .Where(l => l.GameId != null).AsSplitQuery().ToListAsync(ct);
        var lineOf = new Dictionary<PlayerSeason, StatLine>(ReferenceEqualityComparer.Instance);
        foreach (var l in gameLines)
            lineOf[new PlayerSeason(l.CharacterId, l.Character.Name, l.Season.Number, l.Season.InningsPerGame,
                [l.Team], StatTotals.Of([l]))] = l;
        var none = Qualifiers.For(0);
        RecordGroup GameGroup(string name, StatCategory[] categories) => new(name, categories
            .Where(c => c.Qualifier == Qualifier.None && c.Label is not ("Wins" or "Losses"))
            .Select(c => Record(c, Leaderboard.Top(lineOf.Keys, c, _ => none, 1), p =>
            {
                var l = lineOf[p];
                var g = l.Game!;
                var opponent = g.HomeTeamId == l.TeamId ? $"vs {g.AwayTeam.Name}" : $"@ {g.HomeTeam.Name}";
                var when = g.Week is { } w ? $"week {w}" : $"{g.PlayoffRound}";
                return (p.CharacterId, p.Name, $"Season {p.SeasonNumber} {when}, {l.Team.Name} {opponent}", (int?)g.Id);
            }))
            .Where(r => r is not null).ToList()!);

        return View(new RecordsPage
        {
            SeasonRecords =
            [
                SeasonGroup("Batting", StatCategory.Batting), SeasonGroup("Pitching", StatCategory.Pitching),
                SeasonGroup("Fielding", StatCategory.Fielding), SeasonGroup("Hall of shame", StatCategory.Dubious),
            ],
            GameRecords =
            [
                GameGroup("Batting", StatCategory.Batting), GameGroup("Pitching", StatCategory.Pitching),
                GameGroup("Fielding", StatCategory.Fielding), GameGroup("Hall of shame", StatCategory.Dubious),
            ],
            QualifierNote = string.Join(" ", qualifiers.Where(q => q.Value.TeamGames > 0)
                .Select(q => $"Season {q.Key}: {q.Value.MinAtBats} AB / {Format.Innings(q.Value.MinOuts)} IP.")),
        });
    }

    private static RecordEntry? Record(
        StatCategory category, List<Leaderboard.Entry> top,
        Func<PlayerSeason, (int, string, string, int?)> holder)
    {
        if (top.Count == 0) return null;
        return new RecordEntry(category, category.Show(top[0].Value),
            top.Select(e => holder(e.Player)).Select(h => new RecordHolder(h.Item1, h.Item2, h.Item3, h.Item4)).ToList());
    }
}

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
public class TeamsController(SluggersDbContext db, LeagueService league, PostseasonService postseason, LineupService lineups) : Controller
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
                // Season 1 says SP where season 2 says P. A tie goes to where they played last.
                var position = mine.Where(l => l.Position is not null).GroupBy(l => l.Position == "SP" ? "P" : l.Position)
                    .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(l => l.GameId ?? 0))
                    .Select(g => g.Key).FirstOrDefault();
                // Season 1 kept only season totals, so its games can't be counted.
                var games = mine.Count(l => l.GameId is not null);
                return new RosterEntry(c, position, games == 0 && mine.Count > 0 ? null : games);
            })
            .OrderBy(r => r.Position is null ? 99 : Array.IndexOf(PositionOrder, r.Position) is var i and >= 0 ? i : 98)
            .ThenBy(r => r.Character.Name)
            .ToList();

        var playerRows = lines.GroupBy(l => l.CharacterId)
            .Select(g => new StatTableRow(g.First().Character.Name, Url.Action("Show", "Characters", new { id = g.Key }),
                null, StatTotals.Of(g), season.InningsPerGame, Portrait: g.First().Character.Name))
            .OrderBy(r => r.Label).ToList();
        playerRows.Add(new StatTableRow("Team total", null, null, StatTotals.Of(lines), season.InningsPerGame, IsTotal: true));
        var seasonGames = await league.GamesAsync(season.Id, ct);

        return View(new TeamPage
        {
            Team = team,
            SeasonTeams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id && t.League == League.Majors)
                .OrderBy(t => t.Name).ToListAsync(ct),
            Standing = (await league.StandingsAsync(season, ct)).FirstOrDefault(r => r.Team.Id == id),
            Roster = roster,
            Games = seasonGames.Where(g => g.HomeTeamId == id || g.AwayTeamId == id).ToList(),
            PlayoffFinish = await postseason.TeamFinishAsync(team, seasonGames, ct),
            Lineup = await lineups.LineupAsync(id, ct),
            PlayerTotals = lines.GroupBy(l => l.CharacterId).ToDictionary(g => g.Key, g => StatTotals.Of(g)),
            Players = new StatTable(playerRows),
            Moves = await db.RosterMoves.AsNoTracking()
                .Include(m => m.Character).Include(m => m.FromTeam).Include(m => m.ToTeam)
                .Where(m => m.Type != RosterMoveType.Draft && (m.FromTeamId == id || m.ToTeamId == id))
                .OrderBy(m => m.Week).ThenBy(m => m.Date).ThenBy(m => m.Id)
                .ToListAsync(ct),
        });
    }
}

[Route("records")]
public class RecordsController(SluggersDbContext db, LeagueService league) : Controller
{
    /// <summary><paramref name="type"/> picks the tab: game (the default), season or career.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(string? type, CancellationToken ct)
    {
        RecordsTab tab;
        switch (type?.ToLowerInvariant())
        {
            case null or "" or "game": tab = RecordsTab.Game; break;
            case "season": tab = RecordsTab.Season; break;
            case "career": tab = RecordsTab.Career; break;
            default: return NotFound();
        }

        var seasons = await league.SeasonsAsync(ct);
        var qualifiers = new Dictionary<int, Qualifiers>();
        foreach (var s in seasons) qualifiers[s.Number] = await league.QualifiersAsync(s, ct);
        // Career uses one full season's minimum (the biggest of the seasons'), like all-time Stats.
        var career = new Qualifiers(0, qualifiers.Values.Select(q => q.MinAtBats).DefaultIfEmpty(0).Max(),
            qualifiers.Values.Select(q => q.MinOuts).DefaultIfEmpty(0).Max());

        var groups = tab switch
        {
            RecordsTab.Game => await GameRecordsAsync(ct),
            RecordsTab.Season => await SeasonRecordsAsync(qualifiers, career,
                seasons.Where(s => s.Status == SeasonStatus.Complete).Select(s => s.Number).ToHashSet(), ct),
            _ => await CareerRecordsAsync(career, ct),
        };
        return View(new RecordsPage
        {
            Tab = tab,
            Groups = groups,
            QualifierNote = tab switch
            {
                RecordsTab.Game => "",
                RecordsTab.Season => $"Rate stats need {career.MinAtBats}+ at-bats or {Format.Innings(career.MinOuts)}+ innings " +
                    "in a finished season (one full season's minimum, so season 1's short schedule doesn't count).",
                _ => $"Rate stats need {career.MinAtBats}+ at-bats or {Format.Innings(career.MinOuts)}+ innings " +
                     "over a career (one full season's minimum).",
            },
        });
    }

    private static readonly (string Name, StatCategory[] Categories)[] Groups =
    [
        ("Batting", StatCategory.Batting), ("Pitching", StatCategory.Pitching),
        ("Fielding", StatCategory.Fielding), ("Hall of shame", StatCategory.Dubious),
    ];

    /// <summary>Each box-score line on its own. Rate stats and W/L mean little for one game.</summary>
    private async Task<List<RecordGroup>> GameRecordsAsync(CancellationToken ct)
    {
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
        return Groups.Select(g => Group(g.Name, g.Categories
            .Where(c => c.Qualifier == Qualifier.None && c.Label is not ("Wins" or "Losses"))
            .Select(c => Record(c, Leaderboard.Top(lineOf.Keys, c, _ => none, 1), p =>
            {
                var l = lineOf[p];
                var game = l.Game!;
                var opponent = game.HomeTeamId == l.TeamId ? $"vs {game.AwayTeam.Name}" : $"@ {game.HomeTeam.Name}";
                var when = game.Week is { } w ? $"week {w}" : $"{game.PlayoffRound}";
                return (p.CharacterId, p.Name, $"Season {p.SeasonNumber} {when}, {l.Team.Name} {opponent}", (int?)game.Id);
            })))).ToList();
    }

    /// <summary>
    /// Every character's season totals, all seasons together. A season still being played
    /// counts for counting stats but not rate stats: its minimum is tiny early on (2 AB after
    /// one game), so a hot first game would otherwise take the batting average record.
    /// </summary>
    private async Task<List<RecordGroup>> SeasonRecordsAsync(
        Dictionary<int, Qualifiers> qualifiers, Qualifiers fullSeason, HashSet<int> finished, CancellationToken ct)
    {
        var playerSeasons = await league.PlayerSeasonsAsync(null, ct);
        var never = new Qualifiers(0, int.MaxValue, int.MaxValue);
        // A record needs a full season's sample: season 1 was cut short (8 AB qualified), so
        // .875 on 16 AB would otherwise hold the batting average record.
        qualifiers = qualifiers.ToDictionary(q => q.Key, q => q.Value with
        {
            MinAtBats = Math.Max(q.Value.MinAtBats, fullSeason.MinAtBats),
            MinOuts = Math.Max(q.Value.MinOuts, fullSeason.MinOuts),
        });
        return Groups.Select(g => Group(g.Name, g.Categories
            .Select(c => Record(c, Leaderboard.Top(playerSeasons, c,
                p => finished.Contains(p.SeasonNumber) ? qualifiers[p.SeasonNumber] : never, 1),
                p => (p.CharacterId, p.Name, $"Season {p.SeasonNumber}, {p.TeamNames}", (int?)null))))).ToList();
    }

    /// <summary>Every character's totals across all seasons.</summary>
    private async Task<List<RecordGroup>> CareerRecordsAsync(Qualifiers career, CancellationToken ct)
    {
        var playerSeasons = await league.PlayerSeasonsAsync(null, ct);
        var seasonsOf = playerSeasons.GroupBy(p => p.CharacterId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.SeasonNumber).Order().ToList());
        var bySeason = playerSeasons.GroupBy(p => p.SeasonNumber).ToList();

        // Careers per category, from only the seasons that recorded it. Season 1 kept no hits,
        // walks or strikeouts against pitchers, so its innings would dilute career WHIP and K/7.
        List<PlayerSeason> CareersFor(StatCategory c)
        {
            var tracked = bySeason
                .Where(g => c.Value(StatTotals.Of(g.Select(p => p.Totals)), g.First().InningsPerGame) is > 0)
                .Select(g => g.Key).ToHashSet();
            return playerSeasons.Where(p => tracked.Contains(p.SeasonNumber)).GroupBy(p => p.CharacterId)
                .Select(g => new PlayerSeason(g.Key, g.First().Name, 0, g.First().InningsPerGame,
                    g.SelectMany(p => p.Teams).DistinctBy(t => t.Id).ToList(), StatTotals.Of(g.Select(p => p.Totals))))
                .ToList();
        }
        string Context(PlayerSeason p)
        {
            var s = seasonsOf[p.CharacterId];
            return s.Count == 1 ? $"Season {s[0]} only" : $"Seasons {string.Join(", ", s)}";
        }
        return Groups.Select(g => Group(g.Name, g.Categories
            .Select(c => Record(c, Leaderboard.Top(CareersFor(c), c, _ => career, 1),
                p => (p.CharacterId, p.Name, Context(p), (int?)null))))).ToList();
    }

    private static RecordGroup Group(string name, IEnumerable<RecordEntry?> records) =>
        new(name, records.Where(r => r is not null).ToList()!);

    private static RecordEntry? Record(
        StatCategory category, List<Leaderboard.Entry> top,
        Func<PlayerSeason, (int, string, string, int?)> holder)
    {
        if (top.Count == 0) return null;
        return new RecordEntry(category, category.Show(top[0].Value),
            top.Select(e => holder(e.Player)).Select(h => new RecordHolder(h.Item1, h.Item2, h.Item3, h.Item4)).ToList());
    }
}

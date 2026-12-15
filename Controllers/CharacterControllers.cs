using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

// The Stats table (one season or all-time), the Characters grid, and each character's own page.

[Route("stats")]
public class StatsController(SluggersDbContext db, LeagueService league) : Controller
{
    /// <summary>
    /// <paramref name="season"/> is a season number or "all". With none given it shows the
    /// newest season that has stats, or all-time if no season has any yet.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(string? season, CancellationToken ct)
    {
        var seasons = await league.SeasonsAsync(ct);
        var withStats = await db.StatLines.Select(l => l.SeasonId).Distinct().ToListAsync(ct);
        var listed = seasons.Where(s => withStats.Contains(s.Id)).ToList();

        Season? chosen;
        if (season == "all") chosen = null;
        else if (int.TryParse(season, out var number))
        {
            chosen = listed.FirstOrDefault(s => s.Number == number);
            if (chosen is null) return NotFound();
        }
        else if (!string.IsNullOrEmpty(season)) return NotFound();
        else chosen = listed.LastOrDefault();

        var query = db.StatLines.AsNoTracking().Include(l => l.Character).Include(l => l.Season).Include(l => l.Team);
        var lines = chosen is null
            ? await query.ToListAsync(ct)
            : await query.Where(l => l.SeasonId == chosen.Id).ToListAsync(ct);

        // One season shows the team(s) they played for in it; all-time shows the team they're on now.
        var current = chosen is null ? await CharacterControllerHelpers.CurrentTeamsAsync(db, league, ct) : [];
        var players = lines.GroupBy(l => l.CharacterId)
            .Select(g => new PlayerListItem(
                g.First().Character,
                string.Join(", ", g.Select(l => l.Season.Number).Distinct().Order()),
                chosen is null
                    ? current.GetValueOrDefault(g.Key)?.Name
                    : string.Join(" / ", g.GroupBy(l => l.TeamId).Select(t => t.First().Team.Name)),
                StatTotals.Of(g)))
            .OrderBy(p => p.Character.Name).ToList();

        // A single season uses its Leaders minimum. All-time uses one full season's minimum (the
        // biggest of the seasons'), so a single scoreless inning doesn't top the ERA sort.
        Qualifiers minimum;
        if (chosen is not null) minimum = await league.QualifiersAsync(chosen, ct);
        else
        {
            var minimums = new List<Qualifiers>();
            foreach (var s in listed) minimums.Add(await league.QualifiersAsync(s, ct));
            minimum = new Qualifiers(0, minimums.Select(q => q.MinAtBats).DefaultIfEmpty(0).Max(),
                minimums.Select(q => q.MinOuts).DefaultIfEmpty(0).Max());
        }

        return View(new StatsPage
        {
            Players = players, Minimum = minimum, Seasons = listed, Season = chosen,
            InningsPerGame = chosen?.InningsPerGame ?? 7,
        });
    }
}

[Route("characters")]
public class CharactersController(SluggersDbContext db, LeagueService league, PostseasonService postseason) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var characters = await db.Characters.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        var played = await db.StatLines
            .GroupBy(l => l.CharacterId)
            .Select(g => new
            {
                Id = g.Key,
                Seasons = g.Select(l => l.SeasonId).Distinct().Count(),
                Games = g.Where(l => l.GameId != null).Select(l => l.GameId).Distinct().Count(),
            })
            .ToDictionaryAsync(x => x.Id, ct);
        var current = await CharacterControllerHelpers.CurrentTeamsAsync(db, league, ct);

        return View(new CharactersPage
        {
            Cards = characters.Select(c => new CharacterCard(c, current.GetValueOrDefault(c.Id),
                played.GetValueOrDefault(c.Id)?.Seasons ?? 0, played.GetValueOrDefault(c.Id)?.Games ?? 0)).ToList(),
            Teams = current.Values.DistinctBy(t => t.Id).OrderBy(t => t.Name).ToList(),
            Season = await CharacterControllerHelpers.RosterSeasonAsync(db, ct),
        });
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
        // Honours: each season's go on its last row; the header counts the wins.
        var champion = await postseason.ChampionshipSeasonsAsync(id, ct);
        var allStar = await postseason.AllStarSeasonsAsync(id, ct);
        var awards = await postseason.AwardFinishesAsync(id, ct);
        string Schedule(int n) => Url.Action("Index", "Schedule", new { season = n })!;
        string Awards(int n, string? fragment = null) => Url.Action("Index", "Awards", new { season = n }, null, null, fragment)!;
        List<Honour> HonoursIn(int n) =>
        [
            .. champion.Where(s => s == n).Select(_ => new Honour($"{PlayoffNames.ChampionIcon} Champion", "gold", Schedule(n))),
            .. allStar.Where(s => s == n).Select(_ => new Honour($"{PlayoffNames.AllStarIcon} All-Star", null, Awards(n, "all-stars"))),
            .. awards.Where(a => a.SeasonNumber == n).OrderBy(a => a.Place).ThenBy(a => a.Award).Select(a => new Honour(
                $"{PlayoffNames.AwardIcon(a.Award)} {PlayoffNames.Award(a.Award)}" + (a.Place == 1 ? "" : $" {PlayoffNames.Ordinal(a.Place)}"),
                a.Place != 1 ? null : a.Award == AwardType.Lvp ? "shame" : "gold", Awards(n, $"award-{a.Award}"))),
        ];
        for (var i = 0; i < rows.Count; i++)
        {
            var isLastOfSeason = i == rows.Count - 1 || rows[i + 1].Label != rows[i].Label;
            if (isLastOfSeason && int.TryParse(rows[i].Label.Replace("Season ", ""), out var n))
                rows[i] = rows[i] with { Honours = HonoursIn(n) };
        }

        HonourCount? Count(string icon, string name, string? kind, List<int> seasons, Func<int, string> href) =>
            seasons.Count == 0 ? null
                : new HonourCount(icon, name, kind, seasons, seasons.Count == 1 ? href(seasons[0]) : "#by-season");
        var honours = new[]
        {
            Count(PlayoffNames.ChampionIcon, "Champion", "gold", champion, Schedule),
            Count(PlayoffNames.AllStarIcon, "All-Star", null, allStar, n => Awards(n, "all-stars")),
        }.Concat(Enum.GetValues<AwardType>().Select(award => Count(PlayoffNames.AwardIcon(award), PlayoffNames.Award(award),
            award == AwardType.Lvp ? "shame" : "gold",
            awards.Where(a => a.Award == award && a.Place == 1).Select(a => a.SeasonNumber).Order().ToList(),
            n => Awards(n, $"award-{award}"))))
        .OfType<HonourCount>().ToList();

        if (lines.Count > 0)
            rows.Add(new StatTableRow("Career", null, null, StatTotals.Of(lines), IsTotal: true));

        return View(new PlayerPage
        {
            Character = character,
            CurrentTeam = (await CharacterControllerHelpers.CurrentTeamsAsync(db, league, ct)).GetValueOrDefault(id),
            Ratings = await db.CharacterRatings.AsNoTracking().FirstOrDefaultAsync(r => r.CharacterId == id, ct),
            CharacterIds = await db.Characters.AsNoTracking().ToDictionaryAsync(x => x.Name, x => x.Id, ct),
            Seasons = new StatTable(rows, FirstColumn: "Season"),
            GameLog = lines.Where(l => l.Game is not null)
                .OrderBy(l => l.Season.Number).ThenBy(l => l.Game!.Stage).ThenBy(l => l.Game!.Week)
                .ThenBy(l => l.Game!.PlayedAt).ThenBy(l => l.GameId).ToList(),
            Honours = honours,
        });
    }
}

/// <summary>The old /players addresses, sent on to where those pages live now.</summary>
[Route("players")]
public class PlayersController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => RedirectToActionPermanent("Index", "Stats");

    [HttpGet("{id:int}")]
    public IActionResult Show(int id) => RedirectToActionPermanent("Show", "Characters", new { id });
}

internal static class CharacterControllerHelpers
{
    /// <summary>
    /// The season whose rosters count as "now": the newest one with a team in it. During a draft
    /// that's the new season even before any game is played.
    /// </summary>
    public static Task<Season?> RosterSeasonAsync(SluggersDbContext db, CancellationToken ct) =>
        db.Seasons.AsNoTracking().Where(s => db.Teams.Any(t => t.SeasonId == s.Id))
            .OrderByDescending(s => s.Number).FirstOrDefaultAsync(ct);

    /// <summary>Character id → the team they're on now.</summary>
    public static async Task<Dictionary<int, Team>> CurrentTeamsAsync(
        SluggersDbContext db, LeagueService league, CancellationToken ct)
    {
        var season = await RosterSeasonAsync(db, ct);
        if (season is null) return [];
        var teams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id).ToDictionaryAsync(t => t.Id, ct);
        return (await league.RostersAsync(season.Id, ct))
            .Where(r => teams.ContainsKey(r.Key))
            .SelectMany(r => r.Value.Select(c => (c.Id, Team: teams[r.Key])))
            .DistinctBy(x => x.Id)
            .ToDictionary(x => x.Id, x => x.Team);
    }
}

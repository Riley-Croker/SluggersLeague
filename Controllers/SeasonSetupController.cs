using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

/// <summary>Creating a season and setting up its teams and schedule.</summary>
[Authorize]
[Route("setup")]
public class SeasonSetupController(SluggersDbContext db, LeagueService league) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var seasons = await db.Seasons.AsNoTracking().OrderByDescending(s => s.Number)
            .Select(s => new
            {
                Season = s,
                Teams = db.Teams.Count(t => t.SeasonId == s.Id),
                Games = s.Games.Count,
                Played = s.Games.Count(g => g.HomeScore != null),
            }).ToListAsync(ct);
        return View(new SeasonSetupPage { Seasons = seasons.Select(s => (s.Season, s.Teams, s.Games, s.Played)).ToList() });
    }

    /// <summary>Starts the next season, optionally with last season's teams (names, owners, divisions, home fields).</summary>
    [HttpPost("seasons")]
    public async Task<IActionResult> Create(bool copyTeams, CancellationToken ct)
    {
        var last = await db.Seasons.OrderByDescending(s => s.Number).FirstOrDefaultAsync(ct);
        var season = new Season
        {
            Number = (last?.Number ?? 0) + 1, Status = SeasonStatus.Drafting,
            InningsPerGame = last?.InningsPerGame ?? 7,
        };
        db.Seasons.Add(season);
        if (copyTeams && last is not null)
            foreach (var t in await db.Teams.AsNoTracking().Where(t => t.SeasonId == last.Id).ToListAsync(ct))
                db.Teams.Add(new Team
                {
                    Season = season, Name = t.Name, OwnerId = t.OwnerId, Division = t.Division,
                    League = t.League, HomeFieldId = t.HomeFieldId,
                });
        await db.SaveChangesAsync(ct);

        TempData["Saved"] = $"Season {season.Number} created{(copyTeams && last is not null ? $" with season {last.Number}'s teams" : "")}.";
        return RedirectToAction("Teams", new { number = season.Number });
    }

    [HttpPost("seasons/{id:int}")]
    public async Task<IActionResult> Update(int id, SeasonStatus status, int inningsPerGame, CancellationToken ct)
    {
        var season = await db.Seasons.FindAsync([id], ct);
        if (season is null) return NotFound();
        season.Status = status;
        season.InningsPerGame = Math.Clamp(inningsPerGame, 1, 12);
        await db.SaveChangesAsync(ct);
        TempData["Saved"] = $"Season {season.Number} is now {status} ({season.InningsPerGame} innings a game).";
        return RedirectToAction("Index");
    }

    // ---- Teams -------------------------------------------------------------------------

    [HttpGet("seasons/{number:int}/teams")]
    public async Task<IActionResult> Teams(int number, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Number == number, ct);
        if (season is null) return NotFound();
        return View(await TeamsPageAsync(season, null, ct));
    }

    [HttpPost("seasons/{number:int}/teams")]
    public async Task<IActionResult> Teams(int number, List<TeamRow> rows, CancellationToken ct)
    {
        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Number == number, ct);
        if (season is null) return NotFound();

        var teams = await db.Teams.Where(t => t.SeasonId == season.Id).ToListAsync(ct);
        var filled = rows.Where(r => !string.IsNullOrWhiteSpace(r.Name)).ToList();
        foreach (var dup in filled.GroupBy(r => r.Name!.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            ModelState.AddModelError("", $"Two teams are called {dup.Key}. Team names must differ within a season.");
        if (!ModelState.IsValid) return View(await TeamsPageAsync(season, rows, ct));

        var owners = await db.Owners.ToListAsync(ct);
        Owner? OwnerNamed(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var owner = owners.FirstOrDefault(o => string.Equals(o.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (owner is null) { owner = new Owner { Name = name.Trim() }; owners.Add(owner); db.Owners.Add(owner); }
            return owner;
        }

        var characterIds = (await db.Characters.Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        foreach (var row in filled)
        {
            var team = row.Id is { } id ? teams.FirstOrDefault(t => t.Id == id) : null;
            if (team is null) { team = new Team { SeasonId = season.Id, Name = "" }; db.Teams.Add(team); }
            team.Name = row.Name!.Trim();
            team.Owner = OwnerNamed(row.Owner);
            team.Division = row.Division;
            team.HomeFieldId = row.HomeFieldId;
            team.PlayoffSeed = row.PlayoffSeed;
            team.FaceCharacterId = row.FaceCharacterId is { } face && characterIds.Contains(face) ? face : null;
        }

        // A row emptied out removes its team, as long as nothing refers to it yet.
        var inUse = await InUseAsync(season.Id, ct);
        var removed = rows.Where(r => string.IsNullOrWhiteSpace(r.Name) && r.Id is { } id && !inUse.Contains(id))
            .Select(r => teams.First(t => t.Id == r.Id)).ToList();
        db.Teams.RemoveRange(removed);
        await db.SaveChangesAsync(ct);

        TempData["Saved"] = $"Saved season {season.Number}'s teams." + (removed.Count > 0 ? $" Removed {string.Join(", ", removed.Select(t => t.Name))}." : "");
        return RedirectToAction("Teams", new { number });
    }

    private async Task<TeamsPage> TeamsPageAsync(Season season, List<TeamRow>? posted, CancellationToken ct)
    {
        var rows = posted ?? await db.Teams.AsNoTracking().Include(t => t.Owner)
            .Where(t => t.SeasonId == season.Id).OrderBy(t => t.Division).ThenBy(t => t.Name)
            .Select(t => new TeamRow
            {
                Id = t.Id, Name = t.Name, Owner = t.Owner == null ? null : t.Owner.Name, Division = t.Division,
                HomeFieldId = t.HomeFieldId, PlayoffSeed = t.PlayoffSeed, FaceCharacterId = t.FaceCharacterId,
            }).ToListAsync(ct);
        // Room to add teams: always a few blank rows at the end.
        while (rows.Count(r => r.Id is null && string.IsNullOrWhiteSpace(r.Name)) < 2) rows.Add(new TeamRow());

        return new TeamsPage
        {
            Season = season, Rows = rows,
            Fields = await db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync(ct),
            Owners = await db.Owners.AsNoTracking().OrderBy(o => o.Name).Select(o => o.Name).ToListAsync(ct),
            InUse = await InUseAsync(season.Id, ct),
            Rosters = await league.RostersAsync(season.Id, ct),
            CharacterNames = await db.Characters.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct),
        };
    }

    private async Task<HashSet<int>> InUseAsync(int seasonId, CancellationToken ct)
    {
        var ids = await db.Games.Where(g => g.SeasonId == seasonId).Select(g => g.HomeTeamId)
            .Concat(db.Games.Where(g => g.SeasonId == seasonId).Select(g => g.AwayTeamId))
            .Concat(db.StatLines.Where(l => l.SeasonId == seasonId).Select(l => l.TeamId))
            .Concat(db.RosterMoves.Where(m => m.SeasonId == seasonId && m.ToTeamId != null).Select(m => m.ToTeamId!.Value))
            .Concat(db.RosterMoves.Where(m => m.SeasonId == seasonId && m.FromTeamId != null).Select(m => m.FromTeamId!.Value))
            .Distinct().ToListAsync(ct);
        return ids.ToHashSet();
    }

    // ---- Schedule ----------------------------------------------------------------------

    [HttpGet("seasons/{number:int}/schedule")]
    public async Task<IActionResult> Schedule(int number, [FromQuery] NewGameForm? next, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Number == number, ct);
        if (season is null) return NotFound();
        return View(await SchedulePageAsync(season, next ?? new NewGameForm(), ct));
    }

    [HttpPost("seasons/{number:int}/schedule")]
    public async Task<IActionResult> AddGame(int number, NewGameForm form, CancellationToken ct)
    {
        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Number == number, ct);
        if (season is null) return NotFound();

        var teams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id).ToDictionaryAsync(t => t.Id, ct);
        if (!teams.ContainsKey(form.AwayTeamId) || !teams.ContainsKey(form.HomeTeamId))
            ModelState.AddModelError("", "Pick both teams.");
        else if (form.AwayTeamId == form.HomeTeamId)
            ModelState.AddModelError("", "A team can't play itself.");
        if (form.Stage == GameStage.RegularSeason && form.Week is null)
            ModelState.AddModelError("", "Regular-season games need a week.");
        if (form.Stage == GameStage.Playoffs && (form.PlayoffRound is null || form.SeriesGameNumber is null))
            ModelState.AddModelError("", "Playoff games need a round and a game number (1–3).");
        if (!ModelState.IsValid) return View("Schedule", await SchedulePageAsync(season, form, ct));

        var playoffs = form.Stage == GameStage.Playoffs;
        db.Games.Add(new Game
        {
            SeasonId = season.Id, Stage = form.Stage,
            Week = playoffs ? null : form.Week,
            PlayoffRound = playoffs ? form.PlayoffRound : null,
            SeriesGameNumber = playoffs ? form.SeriesGameNumber : null,
            AwayTeamId = form.AwayTeamId, HomeTeamId = form.HomeTeamId,
            FieldId = form.FieldId ?? teams[form.HomeTeamId].HomeFieldId,
            TimeOfDay = form.TimeOfDay,
        });
        await db.SaveChangesAsync(ct);

        TempData["Saved"] = $"Added {teams[form.AwayTeamId].Name} @ {teams[form.HomeTeamId].Name}.";
        // Keep the week or round filled in, so a whole week can be added in a row.
        return RedirectToAction("Schedule", new
        {
            number, form.Stage, form.Week, form.PlayoffRound,
            SeriesGameNumber = playoffs ? form.SeriesGameNumber : null,
        });
    }

    /// <summary>Removes a game from the schedule. Only unplayed games: clear a result first.</summary>
    [HttpPost("games/{id:int}/delete")]
    public async Task<IActionResult> DeleteGame(int id, CancellationToken ct)
    {
        var game = await db.Games.Include(g => g.Season).Include(g => g.HomeTeam).Include(g => g.AwayTeam)
            .FirstOrDefaultAsync(g => g.Id == id, ct);
        if (game is null) return NotFound();
        if (game.HomeScore is not null || await db.StatLines.AnyAsync(l => l.GameId == id, ct))
        {
            TempData["Saved"] = "That game has a result. Clear the result first (on its Edit page), then remove it.";
            return RedirectToAction("Schedule", new { number = game.Season.Number });
        }
        db.Games.Remove(game);
        await db.SaveChangesAsync(ct);
        TempData["Saved"] = $"Removed {game.AwayTeam.Name} @ {game.HomeTeam.Name} from the schedule.";
        return RedirectToAction("Schedule", new { number = game.Season.Number });
    }

    private async Task<SchedulePageForEditors> SchedulePageAsync(Season season, NewGameForm next, CancellationToken ct) => new()
    {
        Season = season, Next = next,
        Games = await db.Games.AsNoTracking()
            .Include(g => g.HomeTeam).Include(g => g.AwayTeam).Include(g => g.Field)
            .Where(g => g.SeasonId == season.Id)
            .OrderBy(g => g.Stage).ThenBy(g => g.Week).ThenBy(g => g.PlayoffRound).ThenBy(g => g.SeriesGameNumber).ThenBy(g => g.Id)
            .ToListAsync(ct),
        Teams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id)
            .OrderBy(t => t.Division).ThenBy(t => t.Name).ToListAsync(ct),
        Fields = await db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync(ct),
    };
}

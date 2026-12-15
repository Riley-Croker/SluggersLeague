using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

/// <summary>
/// Editors set a team's lineup: nine of its players, each with a batting spot and a position.
/// Saving replaces the whole lineup; clearing it goes back to the latest game's.
/// </summary>
[Authorize]
[Route("teams/{teamId:int}/lineup")]
public class LineupsController(SluggersDbContext db, LeagueService league, LineupService lineups) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Edit(int teamId, CancellationToken ct)
    {
        if (await TeamAsync(teamId, ct) is not { } team) return NotFound();
        var current = await lineups.LineupAsync(teamId, ct);
        var rows = Enumerable.Range(1, 9)
            .Select(i => current?.Entries.FirstOrDefault(e => e.Order == i) is { } e
                ? new LineupFormRow { CharacterId = e.Character.Id, Position = e.Position }
                : new LineupFormRow())
            .ToList();
        return View(await PageAsync(team, rows, current?.IsSaved == true, null, ct));
    }

    [HttpPost("")]
    public async Task<IActionResult> Edit(int teamId, LineupForm form, CancellationToken ct)
    {
        if (await TeamAsync(teamId, ct) is not { } team) return NotFound();
        var rows = form.Rows.Take(9).ToList();
        while (rows.Count < 9) rows.Add(new LineupFormRow());

        var roster = await RosterAsync(team, ct);
        var error = Validate(rows, roster);
        if (error is not null)
            return View(await PageAsync(team, rows, await db.LineupSpots.AnyAsync(l => l.TeamId == teamId, ct), error, ct));

        await db.LineupSpots.Where(l => l.TeamId == teamId).ExecuteDeleteAsync(ct);
        db.LineupSpots.AddRange(rows.Select((r, i) => new LineupSpot
        {
            TeamId = teamId, BattingOrder = i + 1, Position = r.Position!, CharacterId = r.CharacterId!.Value,
        }));
        await db.SaveChangesAsync(ct);

        TempData["Saved"] = $"Saved the {team.Name}' lineup.";
        return RedirectToAction("Show", "Teams", new { id = teamId });
    }

    [HttpPost("clear")]
    public async Task<IActionResult> Clear(int teamId, CancellationToken ct)
    {
        if (await TeamAsync(teamId, ct) is not { } team) return NotFound();
        await db.LineupSpots.Where(l => l.TeamId == teamId).ExecuteDeleteAsync(ct);
        TempData["Saved"] = $"Cleared the {team.Name}' lineup. The page shows their latest game's lineup again.";
        return RedirectToAction("Show", "Teams", new { id = teamId });
    }

    /// <returns>What's wrong with the lineup, or null if it can be saved.</returns>
    private static string? Validate(List<LineupFormRow> rows, IReadOnlyList<Character> roster)
    {
        if (rows.Any(r => r.CharacterId is null || string.IsNullOrEmpty(r.Position)))
            return "Fill in all nine spots: a player and a position for each.";
        if (rows.Any(r => !LineupService.Positions.Contains(r.Position)))
            return "Pick a position from the list for each spot.";
        if (rows.Select(r => r.CharacterId).Distinct().Count() < 9)
            return "Each player can only bat once. Someone is in the lineup twice.";
        var doubled = rows.GroupBy(r => r.Position).FirstOrDefault(g => g.Count() > 1);
        if (doubled is not null)
            return $"Only one player can play {doubled.Key}. Each of the nine positions needs exactly one player.";
        var offRoster = rows.Where(r => roster.All(c => c.Id != r.CharacterId)).ToList();
        if (offRoster.Count > 0)
            return "Everyone in the lineup has to be on the team's roster.";
        return null;
    }

    private Task<Team?> TeamAsync(int teamId, CancellationToken ct) =>
        db.Teams.AsNoTracking().Include(t => t.Season).FirstOrDefaultAsync(t => t.Id == teamId, ct);

    private async Task<IReadOnlyList<Character>> RosterAsync(Team team, CancellationToken ct) =>
        ((await league.RostersAsync(team.SeasonId, ct)).GetValueOrDefault(team.Id) ?? []).OrderBy(c => c.Name).ToList();

    private async Task<LineupEditPage> PageAsync(Team team, List<LineupFormRow> rows, bool isSaved, string? error, CancellationToken ct) => new()
    {
        Team = team, Roster = await RosterAsync(team, ct), Rows = rows, IsSaved = isSaved, Error = error,
    };
}

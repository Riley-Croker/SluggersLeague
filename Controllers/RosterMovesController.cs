using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

/// <summary>
/// Draft picks, pickups, drops and trades. Rosters aren't stored: they're worked out by
/// replaying these moves in order (LeagueService.RostersAsync), so recording a move is
/// the whole job, and undoing one is deleting it.
/// </summary>
[Authorize]
[Route("moves")]
public class RosterMovesController(SluggersDbContext db, LeagueService league) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? season, CancellationToken ct)
    {
        var seasons = await league.SeasonsAsync(ct);
        // Editors work on the newest season by default, even before it has any games.
        var s = season is null ? seasons.LastOrDefault() : seasons.FirstOrDefault(x => x.Number == season);
        if (s is null) return season is null ? RedirectToAction("Index", "SeasonSetup") : NotFound();

        var teams = await db.Teams.AsNoTracking().Include(t => t.Owner)
            .Where(t => t.SeasonId == s.Id).OrderBy(t => t.Division).ThenBy(t => t.Name).ToListAsync(ct);
        var rosters = await league.RostersAsync(s.Id, ct);
        var taken = rosters.Values.SelectMany(r => r).Select(c => c.Id).ToHashSet();
        var lastWeek = await db.Games.Where(g => g.SeasonId == s.Id && g.HomeScore != null).MaxAsync(g => g.Week, ct);

        return View(new RosterMovesPage
        {
            Season = s, Seasons = seasons, Teams = teams, Rosters = rosters,
            FreeAgents = await db.Characters.AsNoTracking().Where(c => !taken.Contains(c.Id)).OrderBy(c => c.Name).ToListAsync(ct),
            Moves = await db.RosterMoves.AsNoTracking()
                .Include(m => m.Character).Include(m => m.FromTeam).Include(m => m.ToTeam)
                .Where(m => m.SeasonId == s.Id)
                .OrderByDescending(m => m.Id).ToListAsync(ct),
            NextWeek = (lastWeek ?? 0) + 1,
        });
    }

    [HttpPost("draft")]
    public Task<IActionResult> Draft(SingleMoveForm form, CancellationToken ct) =>
        SingleAsync(form, RosterMoveType.Draft, ct);

    [HttpPost("pickup")]
    public Task<IActionResult> Pickup(SingleMoveForm form, CancellationToken ct) =>
        SingleAsync(form, RosterMoveType.Pickup, ct);

    [HttpPost("drop")]
    public Task<IActionResult> Drop(SingleMoveForm form, CancellationToken ct) =>
        SingleAsync(form, RosterMoveType.Drop, ct);

    private async Task<IActionResult> SingleAsync(SingleMoveForm form, RosterMoveType type, CancellationToken ct)
    {
        var season = await db.Seasons.FindAsync([form.SeasonId], ct);
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == form.TeamId && t.SeasonId == form.SeasonId, ct);
        var character = await db.Characters.FindAsync([form.CharacterId], ct);
        if (season is null || team is null || character is null || !ModelState.IsValid)
            return Fail("Pick a team and a character.", type, season);

        var rosters = await league.RostersAsync(season.Id, ct);
        var owner = rosters.FirstOrDefault(r => r.Value.Any(c => c.Id == character.Id)).Key;
        if (type == RosterMoveType.Drop && owner != team.Id)
            return Fail($"{character.Name} isn't on the {team.Name}, so they can't be dropped.", type, season);
        if (type != RosterMoveType.Drop && owner != 0)
            return Fail($"{character.Name} is already on the {(await db.Teams.FindAsync([owner], ct))!.Name}. Use a trade, or drop them first.", type, season);

        db.RosterMoves.Add(new RosterMove
        {
            SeasonId = season.Id, CharacterId = character.Id,
            FromTeamId = type == RosterMoveType.Drop ? team.Id : null,
            ToTeamId = type == RosterMoveType.Drop ? null : team.Id,
            Type = type,
            Week = type == RosterMoveType.Draft ? null : form.Week,
            Date = DateOnly.FromDateTime(DateTime.Today),
            DraftRound = type == RosterMoveType.Draft ? form.DraftRound : null,
            DraftPick = type == RosterMoveType.Draft ? form.DraftPick : null,
        });
        await db.SaveChangesAsync(ct);

        var verb = type switch { RosterMoveType.Draft => "drafted by", RosterMoveType.Pickup => "picked up by", _ => "dropped by" };
        return await DoneAsync($"{character.Name} {verb} the {team.Name}.", season, ct);
    }

    [HttpPost("trade")]
    public async Task<IActionResult> Trade(TradeForm form, CancellationToken ct)
    {
        var season = await db.Seasons.FindAsync([form.SeasonId], ct);
        var teamA = await db.Teams.FirstOrDefaultAsync(t => t.Id == form.TeamAId && t.SeasonId == form.SeasonId, ct);
        var teamB = await db.Teams.FirstOrDefaultAsync(t => t.Id == form.TeamBId && t.SeasonId == form.SeasonId, ct);
        if (season is null || teamA is null || teamB is null || teamA.Id == teamB.Id)
            return Fail("Pick two different teams for the trade.", RosterMoveType.Trade, season);
        if (form.AGives.Count == 0 && form.BGives.Count == 0)
            return Fail("Pick who each team is trading.", RosterMoveType.Trade, season);

        var rosters = await league.RostersAsync(season.Id, ct);
        var onA = rosters.GetValueOrDefault(teamA.Id, []);
        var onB = rosters.GetValueOrDefault(teamB.Id, []);
        if (form.AGives.Any(id => onA.All(c => c.Id != id)) || form.BGives.Any(id => onB.All(c => c.Id != id)))
            return Fail("Someone in the trade isn't on the team trading them. Reload the page and try again.", RosterMoveType.Trade, season);

        var group = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var (ids, from, to) in new[] { (form.AGives, teamA, teamB), (form.BGives, teamB, teamA) })
            foreach (var id in ids.Distinct())
                db.RosterMoves.Add(new RosterMove
                {
                    SeasonId = season.Id, CharacterId = id, FromTeamId = from.Id, ToTeamId = to.Id,
                    Type = RosterMoveType.Trade, Week = form.Week, Date = today, TradeGroupId = group,
                });
        await db.SaveChangesAsync(ct);

        string Names(List<int> ids, List<Character> roster) =>
            ids.Count == 0 ? "nothing" : string.Join(" + ", roster.Where(c => ids.Contains(c.Id)).Select(c => c.Name));
        return await DoneAsync($"Trade: {teamA.Name} send {Names(form.AGives, onA)} to the {teamB.Name} for {Names(form.BGives, onB)}.", season, ct);
    }

    /// <summary>Undo a move (a typo fix shouldn't need the database). A trade is undone as a whole.</summary>
    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var move = await db.RosterMoves.Include(m => m.Season).Include(m => m.Character).FirstOrDefaultAsync(m => m.Id == id, ct);
        if (move is null) return NotFound();

        var moves = move.TradeGroupId is { } group
            ? await db.RosterMoves.Where(m => m.TradeGroupId == group).ToListAsync(ct)
            : [move];
        db.RosterMoves.RemoveRange(moves);
        await db.SaveChangesAsync(ct);

        TempData["Saved"] = move.TradeGroupId is null
            ? $"Undid the {move.Type.ToString().ToLowerInvariant()} of {move.Character.Name}."
            : $"Undid the whole trade ({moves.Count} characters).";
        return RedirectToAction("Index", new { season = move.Season.Number });
    }

    private IActionResult Fail(string message, RosterMoveType type, Season? season)
    {
        TempData["MoveError"] = message;
        TempData["MoveTab"] = type.ToString();
        return RedirectToAction("Index", new { season = season?.Number });
    }

    /// <summary>Back to the page with a confirmation, noting any team now over the 10-character limit.</summary>
    private async Task<IActionResult> DoneAsync(string message, Season season, CancellationToken ct)
    {
        var rosters = await league.RostersAsync(season.Id, ct);
        var teams = await db.Teams.AsNoTracking().Where(t => t.SeasonId == season.Id).ToDictionaryAsync(t => t.Id, ct);
        var over = rosters.Where(r => r.Value.Count > RosterMovesPage.RosterSize && teams.ContainsKey(r.Key))
            .Select(r => $"The {teams[r.Key].Name} now have {r.Value.Count} characters (the limit is {RosterMovesPage.RosterSize}).");
        TempData["Saved"] = string.Join(" ", [message, .. over]);
        return RedirectToAction("Index", new { season = season.Number });
    }
}

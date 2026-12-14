using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using SluggersLeague.Entry;
using SluggersLeague.Import;
using SluggersLeague.Models;
using SluggersLeague.Stats;

namespace SluggersLeague.Controllers;

/// <summary>
/// Entering, fixing and removing a game's result. The game itself (teams, week, field) comes
/// from the schedule; this page records what happened: the score and one stat line per
/// character who played. The stats can be typed or filled in from a stat tracker file.
/// </summary>
[Authorize]
[Route("games")]
public class GameEntryController(SluggersDbContext db, LeagueService league) : Controller
{
    private static readonly string[] Positions = ["P", "SP", "C", "1B", "2B", "3B", "SS", "LF", "CF", "RF"];

    [HttpGet("{id:int}/enter")]
    public async Task<IActionResult> Enter(int id, CancellationToken ct)
    {
        var game = await GameAsync(id, ct);
        if (game is null) return NotFound();

        var form = new GameEntryForm
        {
            GameId = game.Id,
            AwayScore = game.AwayScore, HomeScore = game.HomeScore,
            FieldId = game.FieldId ?? game.HomeTeam.HomeFieldId,
            TimeOfDay = game.TimeOfDay,
            PlayedAt = game.PlayedAt ?? DateTime.Today,
            WinningCharacterId = game.StatLines.FirstOrDefault(l => l.IsWinningPitcher)?.CharacterId,
            LosingCharacterId = game.StatLines.FirstOrDefault(l => l.IsLosingPitcher)?.CharacterId,
        };
        var rosters = await league.RostersAsync(game.SeasonId, ct);
        form.Away = Rows(game, game.AwayTeamId, rosters);
        form.Home = Rows(game, game.HomeTeamId, rosters);
        return View("Enter", await PageAsync(game, form, [], ct));
    }

    /// <summary>"Fill from tracker file": reads the upload into the form and shows it again. Nothing is saved yet.</summary>
    [HttpPost("{id:int}/upload")]
    [RequestSizeLimit(2_000_000)]
    public async Task<IActionResult> Upload(int id, GameEntryForm form, IFormFile? trackerFile, CancellationToken ct)
    {
        var game = await GameAsync(id, ct);
        if (game is null) return NotFound();
        ModelState.Clear(); // The form is being refilled, not saved: don't show validation errors yet.

        if (trackerFile is null || trackerFile.Length == 0)
        {
            ModelState.AddModelError("", "Choose the .xlsx file the stat tracker saved, then press Fill from file.");
            return View("Enter", await PageAsync(game, form, [], ct));
        }

        TrackerFile file;
        try
        {
            await using var buffer = new MemoryStream();
            await trackerFile.CopyToAsync(buffer, ct);
            buffer.Position = 0;
            file = TrackerFile.Read(buffer);
        }
        catch (ImportException e)
        {
            ModelState.AddModelError("", e.Message);
            return View("Enter", await PageAsync(game, form, [], ct));
        }

        var notes = await FillFromTrackerAsync(game, form, file, ct);
        return View("Enter", await PageAsync(game, form, notes, ct));
    }

    [HttpPost("{id:int}/enter")]
    public async Task<IActionResult> Enter(int id, GameEntryForm form, CancellationToken ct)
    {
        var game = await GameAsync(id, ct);
        if (game is null) return NotFound();

        var rosters = await league.RostersAsync(game.SeasonId, ct);
        var lines = Validate(game, form, rosters);
        if (!ModelState.IsValid) return View("Enter", await PageAsync(game, form, [], ct));

        // Replace the game's stat lines wholesale: simpler and safer than matching up edits.
        // Saved in batting order, because the box score lists lines in id order.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.StatLines.RemoveRange(game.StatLines);
        await db.SaveChangesAsync(ct);

        game.AwayScore = form.AwayScore;
        game.HomeScore = form.HomeScore;
        game.FieldId = form.FieldId;
        game.TimeOfDay = form.TimeOfDay;
        game.PlayedAt = form.PlayedAt ?? DateTime.Today;
        game.EnteredByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        game.StatLines = lines;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        // Runs not credited to anyone happen (4 of season 2's games), so this is a note, not an error.
        var mismatches = new[] { (game.AwayTeam, form.Away, form.AwayScore), (game.HomeTeam, form.Home, form.HomeScore) }
            .Select(s => (s.Item1.Name, Runs: s.Item2.Where(l => l.Played).Sum(l => l.Runs), Score: s.Item3))
            .Where(s => s.Runs != s.Score)
            .Select(s => $"{s.Name}' players have {s.Runs} runs between them, but the score says {s.Score}.");
        TempData["Saved"] = string.Join(" ", ["Saved.", .. mismatches]);
        return RedirectToAction("Show", "Games", new { id });
    }

    /// <summary>Removes the score and stat lines, leaving the game on the schedule as unplayed.</summary>
    [HttpPost("{id:int}/clear")]
    public async Task<IActionResult> Clear(int id, CancellationToken ct)
    {
        var game = await GameAsync(id, ct);
        if (game is null) return NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.StatLines.RemoveRange(game.StatLines);
        game.HomeScore = game.AwayScore = null;
        game.PlayedAt = null;
        game.EnteredByUserId = null;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        TempData["Saved"] = $"Cleared the result of {game.AwayTeam.Name} @ {game.HomeTeam.Name}. It's back on the schedule as unplayed.";
        return RedirectToAction("Index", "Schedule", new { season = game.Season.Number });
    }

    // ---- Building the form -------------------------------------------------------------

    private async Task<Game?> GameAsync(int id, CancellationToken ct) =>
        await db.Games
            .Include(g => g.Season).Include(g => g.Field)
            .Include(g => g.HomeTeam).Include(g => g.AwayTeam)
            .Include(g => g.StatLines).ThenInclude(l => l.Character)
            .AsSplitQuery()
            .FirstOrDefaultAsync(g => g.Id == id, ct);

    private async Task<GameEntryPage> PageAsync(Game game, GameEntryForm form, List<string> notes, CancellationToken ct) =>
        new()
        {
            Game = game, Form = form, Notes = notes,
            Fields = await db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync(ct),
        };

    /// <summary>Who already has a line in this game (in batting order), then the rest of the team's roster, unticked.</summary>
    private static List<EntryLine> Rows(Game game, int teamId, Dictionary<int, List<Character>> rosters)
    {
        var rows = game.StatLines.Where(l => l.TeamId == teamId).OrderBy(l => l.Id).Select(ToRow).ToList();
        foreach (var c in rosters.GetValueOrDefault(teamId, []).OrderBy(c => c.Name))
            if (rows.All(r => r.CharacterId != c.Id))
                rows.Add(new EntryLine { CharacterId = c.Id, Name = c.Name });
        return rows;
    }

    private static EntryLine ToRow(StatLine l) => new()
    {
        CharacterId = l.CharacterId, Name = l.Character.Name, Played = true, Position = l.Position,
        AtBats = l.AtBats, Hits = l.Hits, Doubles = l.Doubles, Triples = l.Triples, HomeRuns = l.HomeRuns,
        Runs = l.Runs, RunsBattedIn = l.RunsBattedIn, Walks = l.Walks, Strikeouts = l.Strikeouts,
        GroundedIntoDoublePlays = l.GroundedIntoDoublePlays,
        Innings = l.OutsPitched == 0 && l.EarnedRuns == 0 && l.WalksHitsAllowed == 0 ? null : Format.Innings(l.OutsPitched),
        EarnedRuns = l.EarnedRuns, WalksHitsAllowed = l.WalksHitsAllowed, PitchingStrikeouts = l.PitchingStrikeouts,
        DoublePlays = l.DoublePlays, TriplePlays = l.TriplePlays, Errors = l.Errors, BuddyJumps = l.BuddyJumps,
        Assists = l.Assists, ItemErrors = l.ItemErrors,
    };

    /// <summary>Puts a tracker file's numbers into the form, and returns what the editor should check.</summary>
    private async Task<List<string>> FillFromTrackerAsync(Game game, GameEntryForm form, TrackerFile file, CancellationToken ct)
    {
        var notes = new List<string>();
        if (file.StartedDuringMatch)
            notes.Add("The tracker was started partway through this match, so early innings are missing. Check every line against the game.");
        if (file.QuitEarly)
            notes.Add("The tracker says this match was quit early.");
        if (file.Innings is { } innings && innings != game.Season.InningsPerGame)
            notes.Add($"The file says {innings} innings; this season's games are {game.Season.InningsPerGame}.");

        // Tracker names → characters, by the site's spelling or a known alias.
        var characters = await db.Characters.AsNoTracking().ToListAsync(ct);
        var byName = characters.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var a in await db.CharacterAliases.AsNoTracking().ToListAsync(ct))
            byName.TryAdd(a.Alias, characters.First(c => c.Id == a.CharacterId));
        Character? Find(string trackerName) =>
            byName.GetValueOrDefault(TrackerFile.SiteName(trackerName)) ?? byName.GetValueOrDefault(trackerName);

        var unknown = file.Sides.SelectMany(s => s.Lines).Where(l => Find(l.Name) is null).Select(l => l.Name).ToList();
        if (unknown.Count > 0)
            notes.Add($"Not matched to a character, so left out: {string.Join(", ", unknown)}. Add them by hand.");

        // The tracker's "away" is whoever was player 1 in Dolphin, which needn't match the schedule.
        // Pair each side of the file with the team whose roster it overlaps most.
        int Overlap(TrackerSide side, List<EntryLine> rows) =>
            side.Lines.Count(l => Find(l.Name) is { } c && rows.Any(r => r.CharacterId == c.Id));
        var swapped = Overlap(file.Away, form.Home) + Overlap(file.Home, form.Away)
                      > Overlap(file.Away, form.Away) + Overlap(file.Home, form.Home);
        var (forAway, forHome) = swapped ? (file.Home, file.Away) : (file.Away, file.Home);
        if (swapped)
            notes.Add($"In the file {game.HomeTeam.Name} batted first, so the file's teams were swapped to match the schedule " +
                      $"({game.AwayTeam.Name} away, {game.HomeTeam.Name} home). If they really did play the other way round, " +
                      "fix home and away on the schedule.");

        form.AwayScore = forAway.Score ?? form.AwayScore;
        form.HomeScore = forHome.Score ?? form.HomeScore;
        form.Away = Merge(form.Away, forAway, game.AwayTeam, Find, notes);
        form.Home = Merge(form.Home, forHome, game.HomeTeam, Find, notes);

        if (file.Stadium is { } stadium)
        {
            var fields = await db.Fields.AsNoTracking().ToListAsync(ct);
            if (fields.FirstOrDefault(f => string.Equals(f.Name, stadium, StringComparison.OrdinalIgnoreCase)) is { } field)
                form.FieldId = field.Id;
            else notes.Add($"The file's stadium, {stadium}, isn't one of the league's fields; pick the field by hand.");
        }
        if (file.Night is { } night) form.TimeOfDay = night ? TimeOfDay.Night : TimeOfDay.Day;

        // The tracker doesn't record decisions. When a team used one pitcher, that's the decision.
        form.WinningCharacterId = form.LosingCharacterId = null;
        if (form.AwayScore is { } away && form.HomeScore is { } home && away != home)
        {
            var (winners, losers) = away > home ? (form.Away, form.Home) : (form.Home, form.Away);
            static List<EntryLine> Pitchers(List<EntryLine> rows) => rows.Where(r => r.Played && r.Innings is not null).ToList();
            if (Pitchers(winners) is [var w]) form.WinningCharacterId = w.CharacterId;
            if (Pitchers(losers) is [var l]) form.LosingCharacterId = l.CharacterId;
        }
        if (form.WinningCharacterId is null || form.LosingCharacterId is null)
            notes.Add("The tracker doesn't record the winning and losing pitcher, and a team used more than one. Pick them in the W and L columns.");
        notes.Add("The tracker doesn't count errors or item errors (its \"bobbles\" aren't the same thing). Add any by hand.");
        return notes;
    }

    /// <summary>The file's batters in its batting order, then the rest of the roster unticked and blank.</summary>
    private static List<EntryLine> Merge(List<EntryLine> rows, TrackerSide side, Team team,
        Func<string, Character?> find, List<string> notes)
    {
        var merged = new List<EntryLine>();
        foreach (var t in side.Lines)
        {
            if (find(t.Name) is not { } c || merged.Any(m => m.CharacterId == c.Id)) continue;
            if (rows.All(r => r.CharacterId != c.Id))
                notes.Add($"{c.Name} isn't on the {team.Name} roster. If they joined the team, enter the roster move first, then upload again.");
            merged.Add(new EntryLine
            {
                CharacterId = c.Id, Name = c.Name, Played = true,
                Position = Positions.Contains(t.Position) ? t.Position : null,
                AtBats = t.AtBats, Hits = t.Hits, Doubles = t.Doubles, Triples = t.Triples, HomeRuns = t.HomeRuns,
                Runs = t.Runs, RunsBattedIn = t.RunsBattedIn, Walks = t.Walks, Strikeouts = t.Strikeouts,
                GroundedIntoDoublePlays = t.GroundedIntoDoublePlays,
                Innings = t.Pitched ? Format.Innings(t.OutsPitched) : null,
                EarnedRuns = t.EarnedRuns, WalksHitsAllowed = t.WalksHitsAllowed, PitchingStrikeouts = t.PitchingStrikeouts,
                DoublePlays = t.DoublePlays, TriplePlays = t.TriplePlays, Assists = t.Assists, BuddyJumps = t.BuddyJumps,
            });
        }
        foreach (var r in rows)
            if (merged.All(m => m.CharacterId != r.CharacterId))
                merged.Add(new EntryLine { CharacterId = r.CharacterId, Name = r.Name });
        return merged;
    }

    // ---- Checking before saving ----------------------------------------------------------

    /// <summary>Checks the form (errors go into ModelState) and returns the stat lines to save.</summary>
    private List<StatLine> Validate(Game game, GameEntryForm form, Dictionary<int, List<Character>> rosters)
    {
        if (form.AwayScore is null || form.HomeScore is null)
            ModelState.AddModelError("", "Enter both teams' scores.");
        else if (form.AwayScore == form.HomeScore)
            ModelState.AddModelError("", "Sluggers games can't end in a tie: check the score.");

        var lines = new List<StatLine>();
        var sides = new[] { (Team: game.AwayTeam, Rows: form.Away, Key: nameof(form.Away)),
                            (Team: game.HomeTeam, Rows: form.Home, Key: nameof(form.Home)) };
        foreach (var (team, rows, key) in sides)
        {
            var played = rows.Where(r => r.Played).ToList();
            if (played.Count == 0) ModelState.AddModelError("", $"Tick who played for {team.Name}.");

            // A character may appear only if they're on the roster now or were already in this game.
            var allowed = rosters.GetValueOrDefault(team.Id, []).Select(c => c.Id)
                .Concat(game.StatLines.Where(l => l.TeamId == team.Id).Select(l => l.CharacterId)).ToHashSet();

            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (!r.Played) continue;
                var who = $"{team.Name}: {r.Name}";
                if (!allowed.Contains(r.CharacterId))
                    ModelState.AddModelError("", $"{who} isn't on the {team.Name} roster. Enter the roster move first.");
                if (r.Position is { Length: > 0 } p && !Positions.Contains(p))
                    ModelState.AddModelError($"{key}[{i}].Position", $"{who}: \"{p}\" isn't a position.");
                if (r.Hits > r.AtBats)
                    ModelState.AddModelError($"{key}[{i}].Hits", $"{who} has more hits ({r.Hits}) than at-bats ({r.AtBats}).");
                if (r.Doubles + r.Triples + r.HomeRuns > r.Hits)
                    ModelState.AddModelError($"{key}[{i}].Hits", $"{who}'s doubles, triples and home runs add up to more than their hits.");

                var outs = 0;
                if (r.Innings is { Length: > 0 } ip)
                {
                    if (Outs(ip) is { } parsed) outs = parsed;
                    else ModelState.AddModelError($"{key}[{i}].Innings", $"{who}: innings \"{ip}\" should look like 4, 4.1 or 4.2.");
                }

                lines.Add(new StatLine
                {
                    SeasonId = game.SeasonId, TeamId = team.Id, CharacterId = r.CharacterId,
                    Position = r.Position is { Length: > 0 } ? r.Position : null,
                    AtBats = r.AtBats, Hits = r.Hits, Doubles = r.Doubles, Triples = r.Triples, HomeRuns = r.HomeRuns,
                    Runs = r.Runs, RunsBattedIn = r.RunsBattedIn, Walks = r.Walks, Strikeouts = r.Strikeouts,
                    GroundedIntoDoublePlays = r.GroundedIntoDoublePlays,
                    OutsPitched = outs, EarnedRuns = r.EarnedRuns, WalksHitsAllowed = r.WalksHitsAllowed,
                    PitchingStrikeouts = r.PitchingStrikeouts,
                    IsWinningPitcher = r.CharacterId == form.WinningCharacterId,
                    IsLosingPitcher = r.CharacterId == form.LosingCharacterId,
                    DoublePlays = r.DoublePlays, TriplePlays = r.TriplePlays, Errors = r.Errors,
                    BuddyJumps = r.BuddyJumps, Assists = r.Assists, ItemErrors = r.ItemErrors,
                });
            }
        }

        // Exactly one winning pitcher, on the winning team, and one losing pitcher on the losing team.
        if (form.AwayScore is { } a && form.HomeScore is { } h && a != h)
        {
            var (winner, loser) = a > h ? (game.AwayTeam, game.HomeTeam) : (game.HomeTeam, game.AwayTeam);
            CheckDecision(form.WinningCharacterId, "winning", winner, lines);
            CheckDecision(form.LosingCharacterId, "losing", loser, lines);
        }
        return lines;
    }

    private void CheckDecision(int? characterId, string kind, Team team, List<StatLine> lines)
    {
        var line = lines.FirstOrDefault(l => l.CharacterId == characterId);
        if (characterId is null)
            ModelState.AddModelError("", $"Pick the {kind} pitcher ({team.Name}).");
        else if (line is null)
            ModelState.AddModelError("", $"The {kind} pitcher must be ticked as having played.");
        else if (line.TeamId != team.Id)
            ModelState.AddModelError("", $"The {kind} pitcher must be on {team.Name}, who {(kind == "winning" ? "won" : "lost")}.");
    }

    /// <summary>"4" → 12, "4.1" → 13, "4.2" → 14. Null if it isn't a valid innings figure.</summary>
    private static int? Outs(string innings)
    {
        var parts = innings.Trim().Split('.');
        if (parts.Length > 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var whole)) return null;
        var thirds = 0;
        if (parts.Length == 2 && !(int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out thirds) && thirds <= 2)) return null;
        return whole * 3 + thirds;
    }
}

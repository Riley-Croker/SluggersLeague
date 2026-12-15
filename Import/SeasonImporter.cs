using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;
using static SluggersLeague.Import.Workbook;

namespace SluggersLeague.Import;

/// <summary>
/// One-off import of seasons 1 and 2 from the league's Google Sheet export (.xlsx).
///
/// Season 2: 30 regular-season games with full stat lines, the draft-day and final
/// rosters, the two trades, and (from LeagueHistory) the playoffs, award votes and All-Stars. Season 1: per-character season totals (that's all
/// the sheet has), stored as season-summary stat lines, plus the owner Miis and the games
/// written down in LeagueHistory. The sheet's 4 Minors games and
/// the "Undrafted" rows are skipped.
///
/// Everything runs in one transaction: any ImportException rolls back the lot, so the
/// database is never left half-imported.
/// </summary>
public class SeasonImporter(SluggersDbContext db, TextWriter log)
{
    private const string DatabaseSheet = "Database";
    private const string ScheduleSheet = "Schedule Results";
    private const string RostersSheet = "Current Rosters";

    private readonly List<string> _warnings = [];
    private Dictionary<string, int> _characterIds = null!;

    public async Task RunAsync(string path, bool replace, CancellationToken ct = default)
    {
        log.WriteLine($"Reading {path}");
        var book = Workbook.Open(path, DatabaseSheet, ScheduleSheet, RostersSheet);
        var rows = ReadStatRows(book.Sheet(DatabaseSheet));
        log.WriteLine($"  {rows.Count} stat rows in '{DatabaseSheet}'");

        _characterIds = await LoadCharacterNamesAsync(ct);
        RequireKnownCharacters(rows.Where(r => r.League == "Majors" && r.Team != "Undrafted").Select(r => r.Player));

        var seasons = await db.Seasons.Where(s => s.Number == 1 || s.Number == 2)
            .ToDictionaryAsync(s => s.Number, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await ClearExistingAsync([seasons[1].Id, seasons[2].Id], replace, ct);

        var owners = await db.Owners.ToDictionaryAsync(o => o.Name, StringComparer.OrdinalIgnoreCase, ct);
        var fields = await db.Fields.ToDictionaryAsync(f => f.Name, StringComparer.OrdinalIgnoreCase, ct);
        var season1Teams = AddTeams(seasons[1], LeagueHistory.Season1Teams, owners, fields);
        var season2Teams = AddTeams(seasons[2], LeagueHistory.Season2Teams, owners, fields);
        await db.SaveChangesAsync(ct); // gives the teams their ids

        var weekOfGame = ImportSeason2Games(book.Sheet(ScheduleSheet), rows, seasons[2], season2Teams, fields);
        ImportSeason2Rosters(book.Sheet(RostersSheet), rows, seasons[2], season2Teams, weekOfGame);
        ImportSeason2Postseason(rows, seasons[2], season2Teams, fields);
        ImportSeason1Summaries(rows, seasons[1], season1Teams);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        log.WriteLine();
        log.WriteLine("Imported:");
        log.WriteLine($"  teams        {await db.Teams.CountAsync(ct)}");
        log.WriteLine($"  games        {await db.Games.CountAsync(ct)}");
        log.WriteLine($"  stat lines   {await db.StatLines.CountAsync(s => !s.IsSeasonSummary, ct)} game lines, " +
                      $"{await db.StatLines.CountAsync(s => s.IsSeasonSummary, ct)} season-1 summary lines");
        log.WriteLine($"  roster moves {await db.RosterMoves.CountAsync(ct)}");
        if (_warnings.Count > 0)
        {
            log.WriteLine();
            log.WriteLine($"{_warnings.Count} warning(s) (imported anyway):");
            foreach (var w in _warnings) log.WriteLine($"  - {w}");
        }
    }

    // ---- Reading the Database tab ---------------------------------------------------------

    private record StatRow(
        int RowNumber, int Season, int GameId, DateTime? Date, string? Field, string League,
        string? TimeOfDay, string Team, string Player, string? Position,
        double AB, double H, double Doubles, double Triples, double HR, double R, double RBI,
        double BB, double SO, double GIDP, double IP, double ER, double WHA, double Ks,
        bool Win, bool Loss, double DP, double TP, double ERR, double BuddyJump, double Assist,
        double ItemError);

    private static List<StatRow> ReadStatRows(List<object?[]> sheet)
    {
        var h = Headers(sheet[0]);
        int Col(string name) => h.TryGetValue(name, out var i)
            ? i : throw new ImportException($"'{DatabaseSheet}' has no '{name}' column");

        int game = Col("GameID"), season = Col("Season"), date = Col("Date"), field = Col("Field"),
            league = Col("League"), dayNight = Col("Day/Night"), team = Col("Team"), player = Col("Player"),
            position = Col("Position"), ab = Col("AB"), hits = Col("H"), dbl = Col("2B"), tpl = Col("3B"),
            hr = Col("HR"), runs = Col("R"), rbi = Col("RBI"), bb = Col("BB"), so = Col("SO"),
            gidp = Col("GIDP"), ip = Col("IP"), er = Col("ER"), wha = Col("WHA"), ks = Col("Ks"),
            win = Col("Win"), loss = Col("Loss"), dp = Col("DP"), tp = Col("TP"), err = Col("ERR"),
            buddy = Col("Buddy Jump"), assist = Col("Assist"), item = Col("Item Error");

        var result = new List<StatRow>();
        for (var i = 1; i < sheet.Count; i++)
        {
            var r = sheet[i];
            if (Text(r, player) is not { } name || Cell(r, game) is null) continue;
            result.Add(new StatRow(
                i + 1, (int)Number(r, season), (int)Number(r, game), Date(r, date), Text(r, field),
                Text(r, league) ?? "Majors", Text(r, dayNight), Text(r, team) ?? "", name, Text(r, position),
                Number(r, ab), Number(r, hits), Number(r, dbl), Number(r, tpl), Number(r, hr), Number(r, runs),
                Number(r, rbi), Number(r, bb), Number(r, so), Number(r, gidp), Number(r, ip), Number(r, er),
                Number(r, wha), Number(r, ks), Number(r, win) >= 1, Number(r, loss) >= 1, Number(r, dp),
                Number(r, tp), Number(r, err), Number(r, buddy), Number(r, assist), Number(r, item)));
        }
        return result;
    }

    // ---- Characters ------------------------------------------------------------------------

    private async Task<Dictionary<string, int>> LoadCharacterNamesAsync(CancellationToken ct)
    {
        var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in await db.Characters.ToListAsync(ct)) names[c.Name] = c.Id;
        foreach (var a in await db.CharacterAliases.ToListAsync(ct)) names[a.Alias] = a.CharacterId;
        return names;
    }

    private void RequireKnownCharacters(IEnumerable<string> names)
    {
        var unknown = names.Select(Clean).Where(n => !_characterIds.ContainsKey(n)).Distinct().Order().ToList();
        if (unknown.Count > 0)
            throw new ImportException(
                "Unknown character name(s). Add each as a character or an alias, then re-run:\n  " +
                string.Join("\n  ", unknown));
    }

    private int CharacterId(string name) => _characterIds[Clean(name)];

    private static string Clean(string name) => string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    // ---- Re-running ---------------------------------------------------------------------------

    private async Task ClearExistingAsync(int[] seasonIds, bool replace, CancellationToken ct)
    {
        var existing = await db.Teams.CountAsync(t => seasonIds.Contains(t.SeasonId), ct);
        if (existing == 0) return;
        if (!replace)
            throw new ImportException(
                "Seasons 1–2 already have imported data. Re-run with --replace to delete it and import again.");

        // Children before parents: every foreign key is ON DELETE RESTRICT.
        await db.LineupSpots.Where(l => seasonIds.Contains(l.Team.SeasonId)).ExecuteDeleteAsync(ct);
        await db.AllStars.Where(a => seasonIds.Contains(a.SeasonId)).ExecuteDeleteAsync(ct);
        await db.AwardVotes.Where(a => seasonIds.Contains(a.SeasonId)).ExecuteDeleteAsync(ct);
        await db.PlayoffSeries.Where(p => seasonIds.Contains(p.SeasonId)).ExecuteDeleteAsync(ct);
        await db.StatLines.Where(s => seasonIds.Contains(s.SeasonId)).ExecuteDeleteAsync(ct);
        await db.RosterMoves.Where(m => seasonIds.Contains(m.SeasonId)).ExecuteDeleteAsync(ct);
        await db.Games.Where(g => seasonIds.Contains(g.SeasonId)).ExecuteDeleteAsync(ct);
        await db.Teams.Where(t => seasonIds.Contains(t.SeasonId)).ExecuteDeleteAsync(ct);
        log.WriteLine("  --replace: cleared existing season 1–2 teams, games, stat lines, roster moves, lineups, playoff series, awards and All-Stars");
    }

    // ---- Teams ---------------------------------------------------------------------------------

    private Dictionary<string, Team> AddTeams(
        Season season, LeagueHistory.TeamInfo[] teams,
        Dictionary<string, Owner> owners, Dictionary<string, Field> fields)
    {
        var result = new Dictionary<string, Team>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in teams)
        {
            var team = new Team
            {
                SeasonId = season.Id,
                Name = t.Name,
                OwnerId = owners.TryGetValue(t.Owner, out var o) ? o.Id
                    : throw new ImportException($"Owner '{t.Owner}' is not in the owners table"),
                Division = t.Division,
                PlayoffSeed = t.PlayoffSeed,
                HomeFieldId = t.HomeField is null ? null
                    : fields.TryGetValue(t.HomeField, out var f) ? f.Id
                    : throw new ImportException($"Field '{t.HomeField}' is not in the fields table"),
            };
            db.Teams.Add(team);
            result[t.Name] = team;
        }
        return result;
    }

    // ---- Season 2 games --------------------------------------------------------------------------

    /// <returns>Week number for each sheet GameID, for the roster check.</returns>
    private Dictionary<int, int> ImportSeason2Games(
        List<object?[]> schedule, List<StatRow> rows, Season season,
        Dictionary<string, Team> teams, Dictionary<string, Field> fields)
    {
        var teamByOwner = LeagueHistory.Season2Teams.ToDictionary(t => t.Owner, t => t.Name, StringComparer.OrdinalIgnoreCase);
        string TeamOf(string? owner) => owner is not null && teamByOwner.TryGetValue(owner, out var t)
            ? t : throw new ImportException($"'{ScheduleSheet}': unknown owner '{owner}'");

        // The sheet's games, in GameID order. Minors games are out of scope.
        var sheetGames = rows.Where(r => r.Season == 2 && r.League == "Majors")
            .GroupBy(r => r.GameId).OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.ToList());

        var h = Headers(schedule[0]);
        int week = h["Week"], away = h["Away"], home = h["Home"], score = h["Score"], winner = h["Winner"];

        var weekOfGame = new Dictionary<int, int>();
        for (var i = 1; i < schedule.Count && Cell(schedule[i], week) is double; i++)
        {
            var r = schedule[i];
            var weekNumber = (int)Number(r, week);
            string awayTeam = TeamOf(Text(r, away)), homeTeam = TeamOf(Text(r, home)), winningTeam = TeamOf(Text(r, winner));
            var label = $"Week {weekNumber} {awayTeam} @ {homeTeam}";

            // Each pair plays twice, so take the earliest unmatched game between them.
            var (gameId, lines) = sheetGames
                .Where(g => !weekOfGame.ContainsKey(g.Key)
                            && g.Value.Any(l => l.Team == awayTeam) && g.Value.Any(l => l.Team == homeTeam))
                .Select(g => (g.Key, g.Value)).FirstOrDefault();
            if (lines is null) throw new ImportException($"{label}: no game rows in '{DatabaseSheet}'");
            weekOfGame[gameId] = weekNumber;

            // Scores were typed as "5-1", and Sheets turned most into dates (5 Jan → "1-5"
            // read as May 1). Early weeks are away-home, later ones winner-first, so only
            // the pair is trusted; the Winner column says who got the higher number.
            var (x, y) = ParseScore(Cell(r, score), label);
            int high = Math.Max(x, y), low = Math.Min(x, y);

            var pitcherTeams = lines.Where(l => l.Win).Select(l => l.Team).Distinct().ToList();
            if (pitcherTeams is not [var pitcherTeam] || pitcherTeam != winningTeam)
                throw new ImportException(
                    $"{label}: Winner column says {winningTeam}, winning pitcher is on {string.Join("/", pitcherTeams)}");

            var runs = lines.GroupBy(l => l.Team).ToDictionary(g => g.Key, g => (int)g.Sum(l => l.R));
            var loser = winningTeam == homeTeam ? awayTeam : homeTeam;
            if (runs[winningTeam] != high || runs[loser] != low)
                _warnings.Add($"{label} (sheet game {gameId}): final {winningTeam} {high}-{low}, " +
                              $"but players' R column adds up to {runs[winningTeam]}-{runs[loser]}");

            var fieldName = lines[0].Field;
            int? fieldId = fieldName is not null && fields.TryGetValue(fieldName, out var f) ? f.Id : null;
            if (fieldId is null) _warnings.Add($"{label}: unknown field '{fieldName}', left blank");
            else if (fieldId != teams[homeTeam].HomeFieldId)
                _warnings.Add($"{label} (sheet game {gameId}): played at {fieldName}, not {homeTeam}'s home field");

            var game = new Game
            {
                SeasonId = season.Id,
                Week = weekNumber,
                Stage = GameStage.RegularSeason,
                HomeTeamId = teams[homeTeam].Id,
                AwayTeamId = teams[awayTeam].Id,
                HomeScore = winningTeam == homeTeam ? high : low,
                AwayScore = winningTeam == awayTeam ? high : low,
                FieldId = fieldId,
                TimeOfDay = Enum.TryParse<TimeOfDay>(lines[0].TimeOfDay, true, out var tod) ? tod : null,
                PlayedAt = lines[0].Date,
            };
            foreach (var line in lines)
            {
                if (!teams.TryGetValue(line.Team, out var team) || (team.Name != homeTeam && team.Name != awayTeam))
                    throw new ImportException($"{label}: row {line.RowNumber} is for team '{line.Team}'");
                game.StatLines.Add(ToStatLine(line, season.Id, team.Id, isSummary: false));
            }
            db.Games.Add(game);
        }

        var unmatched = sheetGames.Keys.Except(weekOfGame.Keys).ToList();
        if (unmatched.Count > 0)
            throw new ImportException($"Sheet games not on the schedule: {string.Join(", ", unmatched)}");
        log.WriteLine($"  season 2: {weekOfGame.Count} games matched to the schedule");
        return weekOfGame;
    }

    private static (int, int) ParseScore(object? cell, string label) => cell switch
    {
        string s when s.Split('-') is [var a, var b] && int.TryParse(a, out var x) && int.TryParse(b, out var y) => (x, y),
        DateTime d => (d.Month, d.Day),
        double d => (DateTime.FromOADate(d).Month, DateTime.FromOADate(d).Day),
        _ => throw new ImportException($"{label}: can't read score '{cell}'"),
    };

    // ---- Season 2 rosters and trades -------------------------------------------------------------

    private void ImportSeason2Rosters(
        List<object?[]> sheet, List<StatRow> rows, Season season,
        Dictionary<string, Team> teams, Dictionary<int, int> weekOfGame)
    {
        // The grid: an "Owner" row naming each column's owner, then a "Players" row and
        // the 9 rows under it (10 characters per team: 9 starters + 1 bench).
        var ownerRow = sheet.FindIndex(r => Text(r, 0) == "Owner");
        var playersRow = sheet.FindIndex(r => Text(r, 0) == "Players");
        if (ownerRow < 0 || playersRow < 0) throw new ImportException($"'{RostersSheet}': roster grid not found");

        // Rosters are sets of character ids, so "Bowser Jr" in the grid and "Bowser Junior"
        // in the games are the same character.
        var final = new Dictionary<string, HashSet<int>>();
        foreach (var t in LeagueHistory.Season2Teams)
        {
            var col = Array.FindIndex(sheet[ownerRow], c => c?.ToString()?.Trim() == t.Owner);
            if (col < 0) throw new ImportException($"'{RostersSheet}': no column for {t.Owner}");
            var names = Enumerable.Range(playersRow, 10).Select(i => Text(sheet[i], col)).OfType<string>().ToList();
            RequireKnownCharacters(names);
            final[t.Name] = names.Select(CharacterId).ToHashSet();
            if (final[t.Name].Count != 10)
                _warnings.Add($"{t.Name}: final roster has {final[t.Name].Count} characters, expected 10");
        }

        // Draft-day rosters = final rosters with the trades undone, newest first.
        var drafted = final.ToDictionary(kv => kv.Key, kv => kv.Value.ToHashSet());
        foreach (var trade in LeagueHistory.Season2Trades.Reverse())
            foreach (var (character, from, to) in trade.Moves)
            {
                if (!drafted[to].Remove(CharacterId(character)))
                    throw new ImportException($"Trade {trade.Date}: {character} isn't on the {to} final roster");
                drafted[from].Add(CharacterId(character));
            }

        foreach (var (team, characterIds) in drafted)
            foreach (var characterId in characterIds)
                db.RosterMoves.Add(new RosterMove
                {
                    SeasonId = season.Id, CharacterId = characterId,
                    Type = RosterMoveType.Draft, ToTeamId = teams[team].Id,
                });

        foreach (var trade in LeagueHistory.Season2Trades)
        {
            var group = Guid.NewGuid();
            foreach (var (character, from, to) in trade.Moves)
                db.RosterMoves.Add(new RosterMove
                {
                    SeasonId = season.Id, CharacterId = CharacterId(character), Type = RosterMoveType.Trade,
                    FromTeamId = teams[from].Id, ToTeamId = teams[to].Id,
                    Week = trade.Week, Date = trade.Date, TradeGroupId = group,
                });
        }

        // Every game line must be for the team that had the character that week.
        string TeamAt(int characterId, int week)
        {
            var team = drafted.SingleOrDefault(kv => kv.Value.Contains(characterId)).Key
                ?? throw new ImportException($"Character id {characterId} played in season 2 but is on no roster");
            foreach (var trade in LeagueHistory.Season2Trades.Where(t => t.Week <= week))
                foreach (var (character, from, to) in trade.Moves)
                    if (CharacterId(character) == characterId && from == team) team = to;
            return team;
        }
        foreach (var r in rows.Where(r => r.Season == 2 && r.League == "Majors"))
        {
            var expected = TeamAt(CharacterId(r.Player), weekOfGame[r.GameId]);
            if (expected != r.Team)
                throw new ImportException(
                    $"Sheet game {r.GameId}: {r.Player} played for {r.Team}, but the rosters put them on {expected}");
        }
        log.WriteLine($"  season 2: rosters for {drafted.Count} teams, {LeagueHistory.Season2Trades.Length} trades; every game line matches its roster");
    }

    // ---- Season 1 ---------------------------------------------------------------------------------

    private void ImportSeason1Summaries(List<StatRow> rows, Season season, Dictionary<string, Team> teams)
    {
        var season1 = rows.Where(r => r.Season == 1 && r.League == "Majors").ToList();
        var skipped = season1.Count(r => r.Team == "Undrafted");
        foreach (var r in season1.Where(r => r.Team != "Undrafted"))
        {
            if (!teams.TryGetValue(r.Team, out var team))
                throw new ImportException($"Season 1 row {r.RowNumber}: unknown team '{r.Team}'");
            db.StatLines.Add(ToStatLine(r, season.Id, team.Id, isSummary: true));
        }
        RequireKnownCharacters(LeagueHistory.Season1Miis.Select(m => m.Character));
        foreach (var m in LeagueHistory.Season1Miis)
        {
            if (season1.Any(r => r.Player == m.Character))
                throw new ImportException($"Season 1: {m.Character} is in the sheet now, so remove it from LeagueHistory.Season1Miis");
            db.StatLines.Add(new StatLine
            {
                SeasonId = season.Id, TeamId = teams[m.Team].Id, CharacterId = CharacterId(m.Character),
                Position = m.Position, IsSeasonSummary = true,
                AtBats = m.AB, Hits = m.H, RunsBattedIn = m.RBI, HomeRuns = m.HR, GroundedIntoDoublePlays = m.GIDP,
                OutsPitched = m.OutsPitched, EarnedRuns = m.ER, DoublePlays = m.DP, Errors = m.Errors, BuddyJumps = m.BuddyJumps,
            });
        }
        foreach (var g in LeagueHistory.Season1Games)
            db.Games.Add(new Game
            {
                SeasonId = season.Id, Week = g.Week, Stage = GameStage.RegularSeason,
                AwayTeamId = teams[g.Away].Id, HomeTeamId = teams[g.Home].Id,
                AwayScore = g.AwayScore, HomeScore = g.HomeScore, IsScoreEstimated = g.Estimated,
            });
        log.WriteLine($"  season 1: {LeagueHistory.Season1Games.Length} games from the league chat " +
                      $"({LeagueHistory.Season1Games.Count(g => g.Estimated)} with estimated scores)");
        log.WriteLine($"  season 1: {season1.Count - skipped} season-summary lines from the sheet + " +
                      $"{LeagueHistory.Season1Miis.Length} owner Miis ({skipped} 'Undrafted' rows skipped)");
    }

    // ---- Season 2 postseason (from LeagueHistory) -----------------------------------------------

    private void ImportSeason2Postseason(List<StatRow> rows, Season season,
        Dictionary<string, Team> teams, Dictionary<string, Field> fields)
    {
        Team TeamNamed(string name) => teams.TryGetValue(name, out var t) ? t
            : throw new ImportException($"Season 2 postseason: unknown team '{name}'");

        foreach (var s in LeagueHistory.Season2Playoffs)
        {
            db.PlayoffSeries.Add(new PlayoffSeries
            {
                Season = season, Round = s.Round, Division = s.Division,
                HigherSeedTeam = TeamNamed(s.HigherSeed), LowerSeedTeam = TeamNamed(s.LowerSeed),
                WinnerTeam = TeamNamed(s.Winner),
            });
            foreach (var g in s.Games)
                db.Games.Add(new Game
                {
                    Season = season, Stage = GameStage.Playoffs, PlayoffRound = s.Round, SeriesGameNumber = g.Game,
                    AwayTeam = TeamNamed(g.Away), HomeTeam = TeamNamed(g.Home),
                    AwayScore = g.AwayScore, HomeScore = g.HomeScore,
                    FieldId = g.Field is null ? null
                        : fields.TryGetValue(g.Field, out var f) ? f.Id
                        : throw new ImportException($"Season 2 postseason: unknown field '{g.Field}'"),
                });
        }

        // Each finalist is shown with the team they finished the season on: the team in their
        // last game in the sheet.
        RequireKnownCharacters(LeagueHistory.Season2Awards.Select(a => a.Character));
        var lastTeam = rows.Where(r => r.Season == 2 && r.League == "Majors" && teams.ContainsKey(r.Team))
            .GroupBy(r => CharacterId(r.Player))
            .ToDictionary(g => g.Key, g => g.MaxBy(r => r.GameId)!.Team);
        foreach (var a in LeagueHistory.Season2Awards)
        {
            var characterId = CharacterId(a.Character);
            db.AwardVotes.Add(new AwardVote
            {
                Season = season, Award = a.Award, CharacterId = characterId,
                Team = lastTeam.TryGetValue(characterId, out var team) ? teams[team] : null,
                Place = a.Place, Points = a.Points, FirstPlaceVotes = a.FirstPlace,
            });
        }
        RequireKnownCharacters(LeagueHistory.Season2AllStars.Select(a => a.Character));
        foreach (var (division, position, character) in LeagueHistory.Season2AllStars)
        {
            var characterId = CharacterId(character);
            db.AllStars.Add(new AllStar
            {
                Season = season, Division = division, Position = position, CharacterId = characterId,
                Team = lastTeam.TryGetValue(characterId, out var team) ? teams[team] : null,
            });
        }
        log.WriteLine($"  season 2: {LeagueHistory.Season2Playoffs.Length} playoff series " +
                      $"({LeagueHistory.Season2Playoffs.Sum(s => s.Games.Length)} games with scores), " +
                      $"{LeagueHistory.Season2Awards.Length} award finalists, {LeagueHistory.Season2AllStars.Length} All-Stars");
    }


    // ---- Stat line mapping --------------------------------------------------------------------------

    private StatLine ToStatLine(StatRow r, int seasonId, int teamId, bool isSummary) => new()
    {
        SeasonId = seasonId,
        TeamId = teamId,
        CharacterId = CharacterId(r.Player),
        Position = r.Position,
        IsSeasonSummary = isSummary,
        AtBats = Whole(r.AB), Hits = Whole(r.H), Doubles = Whole(r.Doubles), Triples = Whole(r.Triples),
        HomeRuns = Whole(r.HR), Runs = Whole(r.R), RunsBattedIn = Whole(r.RBI), Walks = Whole(r.BB),
        Strikeouts = Whole(r.SO), GroundedIntoDoublePlays = Whole(r.GIDP),
        // The sheet writes 6⅔ innings as 6.67 (sometimes 6.66 or 6.34); × 3 and rounded gives outs.
        OutsPitched = (int)Math.Round(r.IP * 3),
        EarnedRuns = Whole(r.ER), WalksHitsAllowed = Whole(r.WHA), PitchingStrikeouts = Whole(r.Ks),
        IsWinningPitcher = r.Win, IsLosingPitcher = r.Loss,
        DoublePlays = Whole(r.DP), TriplePlays = Whole(r.TP), Errors = Whole(r.ERR),
        BuddyJumps = Whole(r.BuddyJump), Assists = Whole(r.Assist), ItemErrors = Whole(r.ItemError),
    };

    private static int Whole(double value) =>
        value == Math.Floor(value) ? (int)value : throw new ImportException($"Expected a whole number, got {value}");
}

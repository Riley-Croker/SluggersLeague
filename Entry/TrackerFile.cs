using System.Globalization;
using System.Text.RegularExpressions;
using SluggersLeague.Import;

namespace SluggersLeague.Entry;

/// <summary>One character's line from a tracker file, before it's matched to the site's characters.</summary>
public sealed class TrackerLine
{
    public required string Name { get; init; }
    public string? Position { get; set; }

    public int AtBats, Hits, Doubles, Triples, HomeRuns, Runs, RunsBattedIn, Walks, Strikeouts, GroundedIntoDoublePlays;
    public int DoublePlays, TriplePlays, Assists, BuddyJumps;

    public bool Pitched;
    public int OutsPitched, EarnedRuns, WalksHitsAllowed, PitchingStrikeouts;
}

/// <summary>One team's side of a tracker file, in batting order.</summary>
public sealed class TrackerSide
{
    public string ShortName { get; set; } = "";
    public int? Score { get; set; }
    public List<TrackerLine> Lines { get; } = [];
}

/// <summary>
/// A game as saved by the Sluggers Stat Tracker (github.com/isThatC2/Sluggers-Stat-Tracker), which reads
/// Dolphin's memory during an Exhibition match and writes a workbook when the MVP screen appears:
/// <list type="bullet">
/// <item>"Stats": one row per batter, headed by name. Rows 2–10 are the away team, 12–20 the home team,
/// each followed by a totals row. The team's short name is in the "Team" column of its first row.</item>
/// <item>"Pitching": one row per pitcher who appeared, with the team's short name, then a totals row per team.
/// "Innings Pitched" is outs ÷ 3 (2.333… for 2⅓), so × 3 gives exact outs.</item>
/// <item>"Game Info": score, stadium and time of day, innings, and warning flags.</item>
/// </list>
/// Columns are found by header and the game info by its labels, so small layout changes don't break it.
/// </summary>
public sealed class TrackerFile
{
    public TrackerSide Away { get; } = new();
    public TrackerSide Home { get; } = new();
    public string? Stadium { get; private set; }
    public bool? Night { get; private set; }
    public int? Innings { get; private set; }
    public bool StartedDuringMatch { get; private set; }
    public bool QuitEarly { get; private set; }

    public IEnumerable<TrackerSide> Sides => [Away, Home];

    private static readonly string[] SheetNames = ["Game Info", "Stats", "Pitching"];

    /// <summary>Reads a tracker workbook. Throws <see cref="ImportException"/> if it isn't one.</summary>
    public static TrackerFile Read(Stream stream)
    {
        Workbook book;
        try { book = Workbook.Open(stream, SheetNames); }
        catch (ImportException) { throw; }
        catch (Exception e)
        {
            throw new ImportException($"That file couldn't be read as an Excel workbook ({e.GetType().Name}). " +
                                      "Upload the .xlsx the stat tracker saved in its output folder.");
        }

        var file = new TrackerFile();
        file.ReadBatting(book.Sheet("Stats"));
        file.ReadPitching(book.Sheet("Pitching"));
        file.ReadGameInfo(book.Sheet("Game Info"));
        if (file.Away.Lines.Count == 0 || file.Home.Lines.Count == 0)
            throw new ImportException("The file has no batters for one of the teams. Was the game tracked from the start?");
        return file;
    }

    private void ReadBatting(List<object?[]> rows)
    {
        var header = FindHeader(rows, "Player", "At-Bats");
        var h = Workbook.Headers(rows[header]);
        int Col(string name) => h.TryGetValue(name, out var i) ? i : throw new ImportException($"The Stats sheet has no \"{name}\" column.");

        // Away batters come first, then a totals row (its Position is "N/A"), then the home batters.
        var side = Away;
        foreach (var row in rows.Skip(header + 1))
        {
            var name = Workbook.Text(row, Col("Player"));
            if (name is null) continue;
            if (Workbook.Text(row, h.GetValueOrDefault("Position", -1)) == "N/A")
            {
                if (side == Home) break;
                side = Home;
                continue;
            }
            if (Workbook.Text(row, h.GetValueOrDefault("Team", -1)) is { } team && side.ShortName == "") side.ShortName = team;

            int N(string column) => h.TryGetValue(column, out var i) ? (int)Math.Round(Workbook.Number(row, i)) : 0;
            side.Lines.Add(new TrackerLine
            {
                Name = name,
                // "P, C" when a character moved during the game: the first is where they started.
                Position = Workbook.Text(row, h.GetValueOrDefault("Position", -1))?.Split(',')[0].Trim(),
                AtBats = N("At-Bats"), Hits = N("Hits"), Doubles = N("Doubles"), Triples = N("Triples"),
                HomeRuns = N("Home Runs"), Runs = N("Runs"), RunsBattedIn = N("RBI"), Walks = N("Walks"),
                Strikeouts = N("Strikeouts"), GroundedIntoDoublePlays = N("Double Plays Hit Into"),
                DoublePlays = N("Double Plays"), TriplePlays = N("Triple Plays"), Assists = N("Assists"),
                BuddyJumps = N("Buddy Jump Putouts"),
            });
        }
    }

    private void ReadPitching(List<object?[]> rows)
    {
        var header = FindHeader(rows, "Player", "Innings Pitched");
        var h = Workbook.Headers(rows[header]);
        int Col(string name) => h.TryGetValue(name, out var i) ? i : throw new ImportException($"The Pitching sheet has no \"{name}\" column.");

        foreach (var row in rows.Skip(header + 1))
        {
            var name = Workbook.Text(row, Col("Player"));
            var team = Workbook.Text(row, Col("Team"));
            if (name is null || name.EndsWith(" Totals", StringComparison.Ordinal)) continue;

            // Match the team by short name; if both teams share one (a mirror match), by who batted.
            var side = team == Home.ShortName && team != Away.ShortName ? Home
                : team == Away.ShortName && team != Home.ShortName ? Away
                : Home.Lines.Any(l => l.Name == name) && Away.Lines.All(l => l.Name != name) ? Home : Away;
            var line = side.Lines.FirstOrDefault(l => l.Name == name);
            if (line is null)
            {
                line = new TrackerLine { Name = name, Position = "P" };
                side.Lines.Add(line);
            }
            int N(string column) => h.TryGetValue(column, out var i) ? (int)Math.Round(Workbook.Number(row, i)) : 0;
            line.Pitched = true;
            line.OutsPitched = (int)Math.Round(Workbook.Number(row, Col("Innings Pitched")) * 3);
            line.EarnedRuns = N("Earned Runs");
            line.WalksHitsAllowed = N("Walks") + N("Hits Allowed");
            line.PitchingStrikeouts = N("Strikeouts");
        }
    }

    private void ReadGameInfo(List<object?[]> rows)
    {
        for (var r = 0; r < rows.Count; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                var text = Workbook.Text(rows[r], c);
                if (text is null) continue;

                if (text == "Stat Tracker Started During Match") StartedDuringMatch = true;
                else if (text == "Match Quit Early") QuitEarly = true;
                else if (Regex.Match(text, @"^Innings - (\d+)$") is { Success: true } innings)
                    Innings = int.Parse(innings.Groups[1].Value, CultureInfo.InvariantCulture);
                else if (Regex.Match(text, @"^(.+) - (Daytime|Nighttime)$") is { Success: true } place)
                {
                    Stadium = place.Groups[1].Value.Trim();
                    Night = place.Groups[2].Value == "Nighttime";
                }
                // The scores sit on the row below the team names, which has "VS" between them:
                // the first number is the away score and the last the home score.
                else if (text == "VS" && r + 1 < rows.Count)
                {
                    var numbers = rows[r + 1].Where(v => v is double).Select(v => (int)(double)v!).ToList();
                    if (numbers.Count >= 2) { Away.Score = numbers[0]; Home.Score = numbers[^1]; }
                }
            }
        }
    }

    private static int FindHeader(List<object?[]> rows, params string[] names)
    {
        for (var i = 0; i < Math.Min(rows.Count, 10); i++)
        {
            var h = Workbook.Headers(rows[i]);
            if (names.All(h.ContainsKey)) return i;
        }
        throw new ImportException($"This doesn't look like a stat tracker file: no row headed {string.Join(" and ", names)}.");
    }

    /// <summary>
    /// The tracker's name for a character, in the site's spelling: "Fire Bro." → "Fire Bro",
    /// "Red Mii (M)" → "Red Mii", "Koopa Troopa" → "Green Koopa". Names that already match pass through.
    /// </summary>
    public static string SiteName(string trackerName)
    {
        var name = Regex.Replace(trackerName.Trim(), @"\s*\((M|F)\)$", "").TrimEnd('.');
        return name switch
        {
            "Koopa Troopa" => "Green Koopa",
            "Red Koopa Troopa" => "Red Koopa",
            "Paratroopa" => "Red Parakoopa",
            "Green Paratroopa" => "Green Parakoopa",
            "Magikoopa" => "Blue Magikoopa",
            "Gray Shy Guy" => "Grey Shy Guy",
            _ => name,
        };
    }
}

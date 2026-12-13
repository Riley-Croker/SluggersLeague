using SluggersLeague.Data.Entities;
using SluggersLeague.Stats;

namespace SluggersLeague.Models;

// View models for the public pages. Each season-scoped page carries the season list
// so the season picker can link to the same page for another season.

public abstract class SeasonPage
{
    public required Season Season { get; init; }
    public required IReadOnlyList<Season> Seasons { get; init; }
}

public sealed class HomePage : SeasonPage
{
    public required IReadOnlyList<StandingRow> Standings { get; init; }
    public required IReadOnlyList<Game> LatestGames { get; init; }
    /// <summary>The headline characters across the top of the home page.</summary>
    public required IReadOnlyList<Character> Cast { get; init; }
    public required IReadOnlyList<(StatCategory Category, List<Leaderboard.Entry> Entries)> Leaders { get; init; }
}

public sealed class StandingsPage : SeasonPage
{
    public required IReadOnlyList<StandingRow> Rows { get; init; }
}

public sealed class SchedulePage : SeasonPage
{
    public required IReadOnlyList<Game> Games { get; init; }
}

public sealed class GamePage
{
    public required Game Game { get; init; }
    public required BoxSide Away { get; init; }
    public required BoxSide Home { get; init; }
}

public sealed record BoxSide(Team Team, int? Score, IReadOnlyList<StatLine> Lines)
{
    public StatTotals Totals => StatTotals.Of(Lines);

    /// <summary>Runs in the final score that no player's R column got credit for.</summary>
    public int UncreditedRuns => (Score ?? 0) - Totals.Runs;
}

public sealed class TeamPage
{
    public required Team Team { get; init; }
    public required IReadOnlyList<Team> SeasonTeams { get; init; }
    public StandingRow? Standing { get; init; }
    public required IReadOnlyList<RosterEntry> Roster { get; init; }
    public required IReadOnlyList<Game> Games { get; init; }
    public required StatTable Players { get; init; }
    public required IReadOnlyList<RosterMove> Moves { get; init; }
}

public sealed record RosterEntry(Character Character, string? Position, int Games);

public sealed class PlayersPage
{
    public required IReadOnlyList<PlayerListItem> Players { get; init; }
}

public sealed record PlayerListItem(Character Character, string Seasons, string? CurrentTeam, StatTotals Career);

public sealed class PlayerPage
{
    public required Character Character { get; init; }
    public Team? CurrentTeam { get; init; }
    public required StatTable Seasons { get; init; }
    public required IReadOnlyList<StatLine> GameLog { get; init; }
}

public sealed class LeadersPage : SeasonPage
{
    public required Qualifiers Qualifiers { get; init; }
    public required IReadOnlyList<(string Group, IReadOnlyList<(StatCategory Category, List<Leaderboard.Entry> Entries)> Boards)> Groups { get; init; }
}

public sealed class RecordsPage
{
    public required IReadOnlyList<RecordGroup> SeasonRecords { get; init; }
    public required IReadOnlyList<RecordGroup> GameRecords { get; init; }
    public required string QualifierNote { get; init; }
}

public sealed record RecordGroup(string Name, IReadOnlyList<RecordEntry> Records);

/// <summary>A record and everyone who holds it (ties share it).</summary>
public sealed record RecordEntry(StatCategory Category, string Value, IReadOnlyList<RecordHolder> Holders);

public sealed record RecordHolder(int CharacterId, string Name, string Context, int? GameId);

// ---- Stat tables shared by the team, player and box-score pages ----------------------

public sealed record StatTable(IReadOnlyList<StatTableRow> Rows, bool IsGameLine = false, string FirstColumn = "Player")
{
    public bool AnyBatting => Rows.Any(r => r.Totals.HasBatting);
    public bool AnyPitching => Rows.Any(r => r.Totals.HasPitching);
    public bool AnyFielding => Rows.Any(r => r.Totals.HasFielding);
}

public sealed record StatTableRow(
    string Label, string? Href, string? Note, StatTotals Totals, int InningsPerGame = 7, bool IsTotal = false,
    string? Portrait = null);

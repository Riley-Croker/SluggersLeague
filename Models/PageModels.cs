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
    /// <summary>The season's teams across the top of the home page, in standings order.</summary>
    public required IReadOnlyList<TeamCard> Teams { get; init; }
    public required IReadOnlyList<(StatCategory Category, List<Leaderboard.Entry> Entries)> Leaders { get; init; }
}

/// <summary>A team on the home page: its standings row and how many are on its roster.</summary>
public sealed record TeamCard(StandingRow Row, int RosterSize);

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

public sealed class StatsPage
{
    public required IReadOnlyList<PlayerListItem> Players { get; init; }
    /// <summary>At-bats / outs needed before AVG and ERA count in the sort.</summary>
    public required Qualifiers Minimum { get; init; }
    /// <summary>Seasons that have stats, oldest first.</summary>
    public required IReadOnlyList<Season> Seasons { get; init; }
    /// <summary>The season shown, or null for all-time.</summary>
    public Season? Season { get; init; }
    public int InningsPerGame { get; init; } = 7;
}

/// <summary>Team is the team now (all-time) or the team(s) played for that season.</summary>
public sealed record PlayerListItem(Character Character, string Seasons, string? Team, StatTotals Totals);

public sealed class CharactersPage
{
    public required IReadOnlyList<CharacterCard> Cards { get; init; }
    /// <summary>The teams in the current season, for the filter.</summary>
    public required IReadOnlyList<Team> Teams { get; init; }
    public Season? Season { get; init; }
}

public sealed record CharacterCard(Character Character, Team? Team, int SeasonsPlayed, int Games);

public sealed class PlayerPage
{
    public required Character Character { get; init; }
    public Team? CurrentTeam { get; init; }
    /// <summary>The game's ratings, or null (Miis).</summary>
    public CharacterRatings? Ratings { get; init; }
    /// <summary>Character name → id, for linking the chemistry lists.</summary>
    public IReadOnlyDictionary<string, int> CharacterIds { get; init; } = new Dictionary<string, int>();
    public required StatTable Seasons { get; init; }
    public required IReadOnlyList<StatLine> GameLog { get; init; }
}

public sealed class LeadersPage : SeasonPage
{
    public required Qualifiers Qualifiers { get; init; }
    public required IReadOnlyList<(string Group, IReadOnlyList<(StatCategory Category, List<Leaderboard.Entry> Entries)> Boards)> Groups { get; init; }
}

public enum RecordsTab { Game, Season, Career }

public sealed class RecordsPage
{
    public required RecordsTab Tab { get; init; }
    public required IReadOnlyList<RecordGroup> Groups { get; init; }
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

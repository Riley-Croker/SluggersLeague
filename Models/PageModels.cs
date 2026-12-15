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
    /// <summary>Who won the Championship, once it's decided.</summary>
    public Team? Champion { get; init; }
    public IReadOnlyList<AwardVote> AwardWinners { get; init; } = [];
}

/// <summary>A team on the home page: its standings row and how many are on its roster.</summary>
public sealed record TeamCard(StandingRow Row, int RosterSize);

public sealed class StandingsPage : SeasonPage
{
    public required IReadOnlyList<StandingRow> Rows { get; init; }

    /// <summary>Where the playoff seeds don't follow the table's order, and why.</summary>
    public IReadOnlyList<string> SeedNotes { get; init; } = [];
}

public sealed class SchedulePage : SeasonPage
{
    public required IReadOnlyList<Game> Games { get; init; }
    /// <summary>Null until the season has playoff series. Its games are shown in it, not in the week list.</summary>
    public Bracket? Bracket { get; init; }
}

public sealed class AwardsPage : SeasonPage
{
    public required IReadOnlyList<AwardResults> Awards { get; init; }
    public IReadOnlyList<AllStar> AllStars { get; init; } = [];
}

/// <summary>One award's vote: the winner first, then the other finalists.</summary>
public sealed record AwardResults(AwardType Award, IReadOnlyList<AwardVote> Finalists)
{
    public AwardVote Winner => Finalists[0];
}

/// <summary>Players to stand on the _Ballpark drawing. Caption is drawn on the field; Label is for screen readers.</summary>
/// <summary>Bench players sit in a dugout in the bottom-left corner (team lineups only).</summary>
public sealed record Ballpark(string? Caption, string Label, IReadOnlyList<BallparkSpot> Spots,
    IReadOnlyList<BallparkSpot>? Bench = null);

public sealed record BallparkSpot(string Position, int CharacterId, string Name, string Title);

/// <summary>The editor's lineup form: nine rows, in batting order.</summary>
public sealed class LineupEditPage
{
    public required Team Team { get; init; }
    public required IReadOnlyList<Character> Roster { get; init; }
    public required IReadOnlyList<LineupFormRow> Rows { get; init; }
    /// <summary>Whether the team has a saved lineup (so it can be cleared).</summary>
    public bool IsSaved { get; init; }
    public string? Error { get; init; }
}

public sealed class LineupForm
{
    public List<LineupFormRow> Rows { get; set; } = [];
}

public sealed class LineupFormRow
{
    public int? CharacterId { get; set; }
    public string? Position { get; set; }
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
    /// <summary>The last playoff series the team played, or null if it missed the playoffs.</summary>
    public BracketSeries? PlayoffFinish { get; init; }
    public Lineup? Lineup { get; init; }
    /// <summary>Each player's totals for this team (the batting order shows AVG and OPS).</summary>
    public IReadOnlyDictionary<int, StatTotals> PlayerTotals { get; init; } = new Dictionary<int, StatTotals>();
}

public sealed record RosterEntry(Character Character, string? Position, int? Games);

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
    /// <summary>Titles, All-Star picks and award wins, one chip per kind; the details are in the By season table.</summary>
    public IReadOnlyList<HonourCount> Honours { get; init; } = [];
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
    string? Portrait = null)
{
    /// <summary>What the player won that season (character pages: on the season's last row).</summary>
    public IReadOnlyList<Honour> Honours { get; init; } = [];
}

/// <summary>
/// One accolade. Kind is "gold" for a title or award won, "shame" for the LVP, or null for the rest
/// (All-Star, a vote finish).
/// </summary>
public sealed record Honour(string Text, string? Kind, string Href);

/// <summary>
/// A kind of honour on a character's header, counted across seasons ("2× All-Star"), with the
/// seasons it came in.
/// </summary>
public sealed record HonourCount(string Icon, string Name, string? Kind, IReadOnlyList<int> Seasons, string Href)
{
    public string Text => Seasons.Count > 1 ? $"{Icon} {Seasons.Count}× {Name}" : $"{Icon} {Name}";
    public string Title => Seasons.Count > 1 ? $"Seasons {string.Join(", ", Seasons)}" : $"Season {Seasons[0]}";
}

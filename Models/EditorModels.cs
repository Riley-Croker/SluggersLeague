using System.ComponentModel.DataAnnotations;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Models;

// Forms the editor pages post back. Kept apart from PageModels.cs, which holds the public pages.

/// <summary>One character's row on the Enter a game form.</summary>
public sealed class EntryLine
{
    public int CharacterId { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Unticked rows are ignored when saving (a bench player, or someone who didn't appear).</summary>
    public bool Played { get; set; }

    public string? Position { get; set; }

    [Range(0, 99)] public int AtBats { get; set; }
    [Range(0, 99)] public int Hits { get; set; }
    [Range(0, 99)] public int Doubles { get; set; }
    [Range(0, 99)] public int Triples { get; set; }
    [Range(0, 99)] public int HomeRuns { get; set; }
    [Range(0, 99)] public int Runs { get; set; }
    [Range(0, 99)] public int RunsBattedIn { get; set; }
    [Range(0, 99)] public int Walks { get; set; }
    [Range(0, 99)] public int Strikeouts { get; set; }
    [Range(0, 99)] public int GroundedIntoDoublePlays { get; set; }

    /// <summary>Innings as baseball writes them: "2.1" is 2⅓ (7 outs). Blank means didn't pitch.</summary>
    public string? Innings { get; set; }
    [Range(0, 99)] public int EarnedRuns { get; set; }
    [Range(0, 99)] public int WalksHitsAllowed { get; set; }
    [Range(0, 99)] public int PitchingStrikeouts { get; set; }

    [Range(0, 99)] public int DoublePlays { get; set; }
    [Range(0, 99)] public int TriplePlays { get; set; }
    [Range(0, 99)] public int Errors { get; set; }
    [Range(0, 99)] public int BuddyJumps { get; set; }
    [Range(0, 99)] public int Assists { get; set; }
    [Range(0, 99)] public int ItemErrors { get; set; }
}

/// <summary>The Enter a game form: the result of one scheduled game.</summary>
public sealed class GameEntryForm
{
    public int GameId { get; set; }

    [Range(0, 99)] public int? AwayScore { get; set; }
    [Range(0, 99)] public int? HomeScore { get; set; }
    public int? FieldId { get; set; }
    public TimeOfDay? TimeOfDay { get; set; }
    [DataType(DataType.Date)] public DateTime? PlayedAt { get; set; }

    /// <summary>The character credited with the win / loss (a character plays once per game, so the id is enough).</summary>
    public int? WinningCharacterId { get; set; }
    public int? LosingCharacterId { get; set; }

    public List<EntryLine> Away { get; set; } = [];
    public List<EntryLine> Home { get; set; } = [];
}

/// <summary>What the Enter a game page shows: the form plus the game it belongs to.</summary>
public sealed class GameEntryPage
{
    public required Game Game { get; init; }
    public required GameEntryForm Form { get; init; }
    public required IReadOnlyList<Field> Fields { get; init; }
    /// <summary>Things to check, e.g. from an uploaded tracker file. Not errors: the form can still be saved.</summary>
    public List<string> Notes { get; init; } = [];
    public bool HasResult => Game.HomeScore is not null;
}

/// <summary>The roster moves page: every team's roster now, the free agents, and the move log.</summary>
public sealed class RosterMovesPage : SeasonPage
{
    public required IReadOnlyList<Team> Teams { get; init; }
    public required Dictionary<int, List<Character>> Rosters { get; init; }
    public required IReadOnlyList<Character> FreeAgents { get; init; }
    public required IReadOnlyList<RosterMove> Moves { get; init; }
    /// <summary>Suggested week for new moves: the one after the latest week with a result.</summary>
    public int? NextWeek { get; init; }
    public const int RosterSize = 10;
}

public sealed class SingleMoveForm
{
    public int SeasonId { get; set; }
    public int TeamId { get; set; }
    public int CharacterId { get; set; }
    [Range(1, 99)] public int? Week { get; set; }
    [Range(1, 99)] public int? DraftRound { get; set; }
    [Range(1, 999)] public int? DraftPick { get; set; }
}

public sealed class TradeForm
{
    public int SeasonId { get; set; }
    public int TeamAId { get; set; }
    public int TeamBId { get; set; }
    /// <summary>Characters going from team A to team B, and from B to A.</summary>
    public List<int> AGives { get; set; } = [];
    public List<int> BGives { get; set; } = [];
    [Range(1, 99)] public int? Week { get; set; }
}

/// <summary>Season setup: every season with its status and how much is in it.</summary>
public sealed class SeasonSetupPage
{
    public required IReadOnlyList<(Season Season, int Teams, int Games, int Played)> Seasons { get; init; }
}

public sealed class TeamRow
{
    public int? Id { get; set; }
    [StringLength(40)] public string? Name { get; set; }
    [StringLength(40)] public string? Owner { get; set; }
    public Division? Division { get; set; }
    public int? HomeFieldId { get; set; }
    [Range(1, 20)] public int? PlayoffSeed { get; set; }
    /// <summary>The character pictured for the team; null lets the site pick.</summary>
    public int? FaceCharacterId { get; set; }
}

public sealed class TeamsPage
{
    public required Season Season { get; init; }
    public required List<TeamRow> Rows { get; init; }
    public required IReadOnlyList<Field> Fields { get; init; }
    public required IReadOnlyList<string> Owners { get; init; }
    /// <summary>Teams with games, stat lines or moves can't be removed (their history would go with them).</summary>
    public required IReadOnlySet<int> InUse { get; init; }
    /// <summary>Team id → who's on it now, for the team character dropdown.</summary>
    public required IReadOnlyDictionary<int, List<Character>> Rosters { get; init; }
    /// <summary>Character id → name, so a pick who has since left the roster still shows.</summary>
    public required IReadOnlyDictionary<int, string> CharacterNames { get; init; }
}

public sealed class NewGameForm
{
    public GameStage Stage { get; set; } = GameStage.RegularSeason;
    [Range(1, 99)] public int? Week { get; set; }
    public PlayoffRound? PlayoffRound { get; set; }
    [Range(1, 3)] public int? SeriesGameNumber { get; set; }
    public int AwayTeamId { get; set; }
    public int HomeTeamId { get; set; }
    public int? FieldId { get; set; }
    public TimeOfDay? TimeOfDay { get; set; }
}

public sealed class SchedulePageForEditors
{
    public required Season Season { get; init; }
    public required IReadOnlyList<Game> Games { get; init; }
    public required IReadOnlyList<Team> Teams { get; init; }
    public required IReadOnlyList<Field> Fields { get; init; }
    public required NewGameForm Next { get; init; }
}

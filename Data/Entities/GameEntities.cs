namespace SluggersLeague.Data.Entities;

// What happened: games, the stat lines that make them up, and roster moves.
// The final score is stored on the game (the one total kept): season 2 showed that
// players' R columns don't always add up to the real score. Everything else
// (standings' run totals aside, leaders, records, player and team stats) is
// calculated from stat lines.

public class Game
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    /// <summary>Regular-season week (1–10 in season 2). Null for playoff games.</summary>
    public int? Week { get; set; }

    public GameStage Stage { get; set; }

    /// <summary>Set only when Stage is Playoffs (enforced by a check constraint).</summary>
    public PlayoffRound? PlayoffRound { get; set; }

    /// <summary>1, 2 or 3 within a best-of-3 series. Null outside the playoffs.</summary>
    public int? SeriesGameNumber { get; set; }

    public int HomeTeamId { get; set; }
    public Team HomeTeam { get; set; } = null!;

    public int AwayTeamId { get; set; }
    public Team AwayTeam { get; set; } = null!;

    /// <summary>
    /// Final score: the source of truth for who won and for standings. Stored rather
    /// than summed from stat lines because runs sometimes score without being credited
    /// to a player (4 of season 2's 30 games). Null until the game is played.
    /// </summary>
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }

    /// <summary>
    /// The real score wasn't kept, only the winner and the margin (three season 1 games,
    /// pieced together from the league chat), so it's stored as a shutout by that margin.
    /// </summary>
    public bool IsScoreEstimated { get; set; }

    /// <summary>
    /// Whether any stat lines were kept for this game (season 1 and the playoffs have final
    /// scores only). Not stored: LeagueService.GamesAsync fills it in for game lists.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool HasBoxScore { get; set; }

    public int? FieldId { get; set; }
    public Field? Field { get; set; }

    public TimeOfDay? TimeOfDay { get; set; }

    public DateTime? PlayedAt { get; set; }

    /// <summary>The editor who entered it (null for imported games).</summary>
    public string? EnteredByUserId { get; set; }

    public List<StatLine> StatLines { get; set; } = [];
}

/// <summary>
/// One character's batting, pitching and fielding in one game: the same shape as a
/// row of the sheet's Database tab. A season-1 summary row has no game and
/// IsSeasonSummary = true (enforced by a check constraint).
/// </summary>
public class StatLine
{
    public int Id { get; set; }

    public int? GameId { get; set; }
    public Game? Game { get; set; }

    /// <summary>Repeated from the game so season totals don't need a join (and so
    /// season-summary rows, which have no game, still belong to a season).</summary>
    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    /// <summary>The team the character played for in this game: this is what makes
    /// traded characters' stats split correctly between teams.</summary>
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>P, SP, C, 1B, 2B, 3B, SS, LF, CF or RF. Null if the source didn't say.</summary>
    public string? Position { get; set; }

    public bool IsSeasonSummary { get; set; }

    // ---- Batting ----
    public int AtBats { get; set; }
    public int Hits { get; set; }
    public int Doubles { get; set; }
    public int Triples { get; set; }
    public int HomeRuns { get; set; }
    public int Runs { get; set; }
    public int RunsBattedIn { get; set; }
    public int Walks { get; set; }
    public int Strikeouts { get; set; }
    public int GroundedIntoDoublePlays { get; set; }

    // ---- Pitching ----
    /// <summary>Innings pitched × 3. 6⅔ IP = 20. Whole numbers keep ERA/WHIP exact.</summary>
    public int OutsPitched { get; set; }
    public int EarnedRuns { get; set; }
    /// <summary>Walks + hits allowed (the sheet's WHA), the top half of WHIP.</summary>
    public int WalksHitsAllowed { get; set; }
    public int PitchingStrikeouts { get; set; }
    public bool IsWinningPitcher { get; set; }
    public bool IsLosingPitcher { get; set; }

    // ---- Fielding ----
    public int DoublePlays { get; set; }
    public int TriplePlays { get; set; }
    public int Errors { get; set; }
    public int BuddyJumps { get; set; }
    public int Assists { get; set; }
    public int ItemErrors { get; set; }
}

/// <summary>
/// A change to a roster: a draft pick, one side of a trade, a free-agent pickup or a
/// drop. Current rosters are calculated by replaying these in order.
/// </summary>
public class RosterMove
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    public RosterMoveType Type { get; set; }

    /// <summary>Null for a draft pick or pickup (the character came from nowhere).</summary>
    public int? FromTeamId { get; set; }
    public Team? FromTeam { get; set; }

    /// <summary>Null for a drop.</summary>
    public int? ToTeamId { get; set; }
    public Team? ToTeam { get; set; }

    /// <summary>The week it took effect from; null for the pre-season draft.</summary>
    public int? Week { get; set; }
    public DateOnly? Date { get; set; }

    /// <summary>Only on draft moves. Null on imported drafts: the season 2 sheet records
    /// who was drafted, not in what order.</summary>
    public int? DraftRound { get; set; }
    public int? DraftPick { get; set; }

    /// <summary>Every move in one trade shares this value, so the transaction log can
    /// show "Boo + Peach for Waluigi + Green Toad" as one trade.</summary>
    public Guid? TradeGroupId { get; set; }
}

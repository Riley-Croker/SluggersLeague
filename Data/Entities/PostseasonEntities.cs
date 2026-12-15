namespace SluggersLeague.Data.Entities;

// How a season ended: who beat whom in the playoffs, and the awards the owners voted on.

/// <summary>
/// One playoff matchup (e.g. season 2's Left Division Series, Smarts v Rookies). Its
/// games are the playoff games of the same season and round between the same two teams, so
/// the score lives on the games. The winner is stored too, because some series were won
/// without their games being kept (season 2's two Division Championships).
/// </summary>
public class PlayoffSeries
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public PlayoffRound Round { get; set; }

    /// <summary>Which side of the bracket. Null for the Championship, which joins them.</summary>
    public Division? Division { get; set; }

    /// <summary>The better seed: home for game 1.</summary>
    public int HigherSeedTeamId { get; set; }
    public Team HigherSeedTeam { get; set; } = null!;

    public int LowerSeedTeamId { get; set; }
    public Team LowerSeedTeam { get; set; } = null!;

    /// <summary>Null until it's decided.</summary>
    public int? WinnerTeamId { get; set; }
    public Team? WinnerTeam { get; set; }
}

/// <summary>
/// A character's finish in one award vote (MVP, Cy Wiggler ...): the winner is Place 1, and the
/// other finalists the owners gave points to follow. Points come from the owners' ranked ballots.
/// </summary>
public class AwardVote
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public AwardType Award { get; set; }

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>The team they played for that season (the last one, if traded).</summary>
    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    /// <summary>1 = won the award.</summary>
    public int Place { get; set; }

    public int Points { get; set; }

    /// <summary>Null where the results post didn't say.</summary>
    public int? FirstPlaceVotes { get; set; }
}

/// <summary>
/// A spot on a season's All-Star team. Each division names one player per position, so a
/// season has a Left team and a Right team.
/// </summary>
public class AllStar
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public Division Division { get; set; }

    /// <summary>P, C, 1B, 2B, 3B, SS, LF, CF or RF.</summary>
    public required string Position { get; set; }

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>The team they finished the season on.</summary>
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
}

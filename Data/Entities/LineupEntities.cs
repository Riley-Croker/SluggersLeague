namespace SluggersLeague.Data.Entities;

/// <summary>
/// One of the nine spots in a team's lineup, as an editor set it: who bats where in the
/// order, and the position they play. A team with no saved spots shows the lineup from its
/// latest game instead (see LineupService).
/// </summary>
public class LineupSpot
{
    public int Id { get; set; }

    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    /// <summary>1–9.</summary>
    public int BattingOrder { get; set; }

    /// <summary>P, C, 1B, 2B, 3B, SS, LF, CF or RF.</summary>
    public required string Position { get; set; }

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;
}

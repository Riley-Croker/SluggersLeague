using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Stats;

/// <summary>One batter in a lineup.</summary>
public sealed record LineupEntry(int Order, string Position, Character Character);

/// <summary>
/// A team's lineup in batting order. Saved by an editor, or (when none is saved) taken from the
/// team's latest game: the sheet and the game entry form both list a game's players in batting order.
/// </summary>
public sealed record Lineup(IReadOnlyList<LineupEntry> Entries, bool IsSaved, Game? FromGame);

public class LineupService(SluggersDbContext db)
{
    /// <summary>The nine fielding positions, in the order the editor form lists them.</summary>
    public static readonly string[] Positions = ["P", "C", "1B", "2B", "3B", "SS", "LF", "CF", "RF"];

    /// <summary>The team's lineup, or null if it has neither a saved one nor a game with stat lines.</summary>
    public async Task<Lineup?> LineupAsync(int teamId, CancellationToken ct = default)
    {
        var saved = await db.LineupSpots.AsNoTracking().Include(l => l.Character)
            .Where(l => l.TeamId == teamId).OrderBy(l => l.BattingOrder).ToListAsync(ct);
        if (saved.Count > 0)
            return new Lineup(saved.Select(l => new LineupEntry(l.BattingOrder, l.Position, l.Character)).ToList(), true, null);

        var lines = await db.StatLines.AsNoTracking()
            .Include(l => l.Character)
            .Include(l => l.Game!).ThenInclude(g => g.HomeTeam)
            .Include(l => l.Game!).ThenInclude(g => g.AwayTeam)
            .Where(l => l.TeamId == teamId && l.GameId != null)
            .ToListAsync(ct);
        var latest = lines.GroupBy(l => l.GameId)
            .MaxBy(g => (g.First().Game!.Stage, g.First().Game!.Week ?? 0, g.First().Game!.PlayedAt ?? DateTime.MinValue, g.Key));
        if (latest is null) return null;

        // Lines are stored in the order they were entered, which is the batting order.
        var entries = latest.OrderBy(l => l.Id)
            .Select((l, i) => new LineupEntry(i + 1, l.Position == "SP" ? "P" : l.Position ?? "", l.Character))
            .ToList();
        return new Lineup(entries, false, latest.First().Game);
    }
}

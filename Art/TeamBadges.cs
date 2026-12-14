using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Art;

/// <summary>
/// Teams have no logos, so each team's badge shows its "face of the franchise": the character
/// an editor picked for it, else the one with the most at-bats for the team, else its first
/// draft pick (a new season before any games). A real logo dropped into wwwroot/img/teams/
/// (named after the team) wins over all of these. A few queries per request, cached.
/// </summary>
public class TeamBadges(SluggersDbContext db, ArtService art)
{
    private Dictionary<int, string>? _faces;

    public async Task<string?> FaceOfAsync(int teamId)
    {
        _faces ??= await LoadFacesAsync();
        return _faces.GetValueOrDefault(teamId);
    }

    private async Task<Dictionary<int, string>> LoadFacesAsync()
    {
        var faces = new Dictionary<int, string>();

        var firstPicks = await db.RosterMoves.AsNoTracking()
            .Where(m => m.Type == RosterMoveType.Draft && m.ToTeamId != null)
            .Select(m => new { TeamId = m.ToTeamId!.Value, m.Character.Name, m.DraftRound, m.DraftPick, m.Id })
            .ToListAsync();
        foreach (var g in firstPicks.GroupBy(m => m.TeamId))
            faces[g.Key] = g.OrderBy(m => m.DraftRound ?? int.MaxValue).ThenBy(m => m.DraftPick ?? int.MaxValue)
                .ThenBy(m => m.Id).First().Name;

        var mostAtBats = await db.StatLines.AsNoTracking()
            .GroupBy(s => new { s.TeamId, s.Character.Name })
            .Select(g => new { g.Key.TeamId, g.Key.Name, AtBats = g.Sum(s => s.AtBats), Lines = g.Count() })
            .ToListAsync();
        foreach (var g in mostAtBats.GroupBy(x => x.TeamId))
            faces[g.Key] = g.OrderByDescending(x => x.AtBats).ThenByDescending(x => x.Lines).ThenBy(x => x.Name).First().Name;

        var chosen = await db.Teams.AsNoTracking().Where(t => t.FaceCharacterId != null)
            .Select(t => new { t.Id, t.FaceCharacter!.Name }).ToListAsync();
        foreach (var t in chosen) faces[t.Id] = t.Name;

        return faces;
    }

    /// <summary>Picture for the badge: the team's own logo, else its face character's mugshot, else null.</summary>
    public async Task<(string? Src, string? Face)> PictureAsync(Team team)
    {
        if (art.Find(ArtKind.Team, team.Name) is { } logo) return (logo, null);
        var face = await FaceOfAsync(team.Id);
        return face is null ? (null, null) : (art.Find(ArtKind.Character, face), face);
    }
}

/// <summary>What _TeamBadge.cshtml draws: a team's picture in a ring of the team's colour.</summary>
public sealed record TeamBadge(Team Team, string Size = "sm");

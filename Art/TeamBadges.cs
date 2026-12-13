using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Art;

/// <summary>
/// Teams have no logos, so each team's badge shows its "face of the franchise": the
/// character with the most at-bats for that team. A real logo dropped into
/// wwwroot/img/teams/ (named after the team) wins over this. One query per request.
/// </summary>
public class TeamBadges(SluggersDbContext db, ArtService art)
{
    private Dictionary<int, string>? _faces;

    public async Task<string?> FaceOfAsync(int teamId)
    {
        _faces ??= (await db.StatLines.AsNoTracking()
                .GroupBy(s => new { s.TeamId, s.Character.Name })
                .Select(g => new { g.Key.TeamId, g.Key.Name, AtBats = g.Sum(s => s.AtBats), Lines = g.Count() })
                .ToListAsync())
            .GroupBy(x => x.TeamId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.AtBats).ThenByDescending(x => x.Lines).ThenBy(x => x.Name).First().Name);
        return _faces.GetValueOrDefault(teamId);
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

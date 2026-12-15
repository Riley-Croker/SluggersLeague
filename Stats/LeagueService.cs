using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Stats;

/// <summary>A team's place in the standings, from final scores of regular-season games.</summary>
public sealed record StandingRow(Team Team, int Wins, int Losses, int RunsFor, int RunsAgainst, string Streak)
{
    public int GamesPlayed => Wins + Losses;
    public double Pct => GamesPlayed == 0 ? 0 : (double)Wins / GamesPlayed;
    public int RunDiff => RunsFor - RunsAgainst;
    public double GamesBehind { get; init; }
}

/// <summary>One character's totals for one season, across every team they played for.</summary>
public sealed record PlayerSeason(
    int CharacterId, string Name, int SeasonNumber, int InningsPerGame,
    IReadOnlyList<Team> Teams, StatTotals Totals)
{
    public string TeamNames => string.Join(" / ", Teams.Select(t => t.Name));
}

/// <summary>Minimums for rate stats, scaled to how many games a team played that season.</summary>
public sealed record Qualifiers(double TeamGames, int MinAtBats, int MinOuts)
{
    public const double AtBatsPerTeamGame = 2;
    public const double InningsPerTeamGame = 1;

    public static Qualifiers For(double teamGames) =>
        new(teamGames, (int)Math.Ceiling(teamGames * AtBatsPerTeamGame), (int)Math.Ceiling(teamGames * InningsPerTeamGame * 3));

    public bool Meets(StatTotals t, Qualifier q) => q switch
    {
        Qualifier.Batting => t.AtBats >= MinAtBats,
        Qualifier.Pitching => t.OutsPitched >= MinOuts,
        _ => true,
    };

    public string Describe =>
        $"Rate stats need {MinAtBats}+ at-bats or {Format.Innings(MinOuts)}+ innings " +
        $"({AtBatsPerTeamGame:0} AB / {InningsPerTeamGame:0} IP per team game).";
}

/// <summary>The queries the public pages share.</summary>
public class LeagueService(SluggersDbContext db)
{
    public Task<List<Season>> SeasonsAsync(CancellationToken ct = default) =>
        db.Seasons.AsNoTracking().OrderBy(s => s.Number).ToListAsync(ct);

    /// <summary>The season asked for, or by default the latest one with anything recorded.</summary>
    public async Task<Season?> FindSeasonAsync(int? number, CancellationToken ct = default)
    {
        if (number is not null)
            return await db.Seasons.AsNoTracking().FirstOrDefaultAsync(s => s.Number == number, ct);

        return await db.Seasons.AsNoTracking()
                   .Where(s => s.Games.Any() || db.StatLines.Any(l => l.SeasonId == s.Id))
                   .OrderByDescending(s => s.Number).FirstOrDefaultAsync(ct)
               ?? await db.Seasons.AsNoTracking().OrderByDescending(s => s.Number).FirstOrDefaultAsync(ct);
    }

    /// <summary>The named characters, in the order given (unknown names are skipped).</summary>
    public async Task<List<Character>> CharactersAsync(IReadOnlyList<string> names, CancellationToken ct = default)
    {
        var found = await db.Characters.AsNoTracking().Where(c => names.Contains(c.Name)).ToListAsync(ct);
        return names.Select(n => found.FirstOrDefault(c => c.Name == n)).OfType<Character>().ToList();
    }

    /// <summary>
    /// The season's games: regular season by week, then the playoffs round by round. Sorted
    /// here rather than in SQL, where the enums are stored as names and would sort
    /// alphabetically (Playoffs before RegularSeason).
    /// </summary>
    public async Task<List<Game>> GamesAsync(int seasonId, CancellationToken ct = default)
    {
        var games = await db.Games.AsNoTracking()
            .Include(g => g.HomeTeam).Include(g => g.AwayTeam).Include(g => g.Field)
            .Where(g => g.SeasonId == seasonId)
            .ToListAsync(ct);
        var withLines = (await db.StatLines.Where(l => l.SeasonId == seasonId && l.GameId != null)
            .Select(l => l.GameId!.Value).Distinct().ToListAsync(ct)).ToHashSet();
        foreach (var g in games) g.HasBoxScore = withLines.Contains(g.Id);

        return games.OrderBy(g => g.Stage).ThenBy(g => g.Week).ThenBy(g => g.PlayoffRound)
            .ThenBy(g => g.SeriesGameNumber).ThenBy(g => g.PlayedAt).ThenBy(g => g.Id)
            .ToList();
    }

    /// <summary>
    /// Standings, best first. The league's tiebreaker for teams with the same record is run
    /// differential (SLUG-26); playoff seed, then name, only settle a tie on that too.
    /// </summary>
    public async Task<List<StandingRow>> StandingsAsync(Season season, CancellationToken ct = default)
    {
        var teams = await db.Teams.AsNoTracking().Include(t => t.Owner)
            .Where(t => t.SeasonId == season.Id && t.League == League.Majors).ToListAsync(ct);
        var games = (await GamesAsync(season.Id, ct))
            .Where(g => g.Stage == GameStage.RegularSeason && g.HomeScore is not null).ToList();

        var rows = teams.Select(team =>
        {
            int w = 0, l = 0, rf = 0, ra = 0;
            var results = new List<bool>();
            foreach (var g in games.Where(g => g.HomeTeamId == team.Id || g.AwayTeamId == team.Id))
            {
                var isHome = g.HomeTeamId == team.Id;
                int us = isHome ? g.HomeScore!.Value : g.AwayScore!.Value;
                int them = isHome ? g.AwayScore!.Value : g.HomeScore!.Value;
                rf += us; ra += them;
                if (us > them) w++; else l++;
                results.Add(us > them);
            }
            var streak = results.Count == 0 ? Format.None
                : (results[^1] ? "W" : "L") + results.AsEnumerable().Reverse().TakeWhile(r => r == results[^1]).Count();
            return new StandingRow(team, w, l, rf, ra, streak);
        });

        return rows
            .GroupBy(r => r.Team.Division)
            .SelectMany(division =>
            {
                var ordered = division.OrderByDescending(r => r.Pct).ThenByDescending(r => r.Wins)
                    .ThenByDescending(r => r.RunDiff)
                    .ThenBy(r => r.Team.PlayoffSeed ?? int.MaxValue).ThenBy(r => r.Team.Name).ToList();
                var leader = ordered[0];
                return ordered.Select(r => r with
                {
                    GamesBehind = ((leader.Wins - r.Wins) + (r.Losses - leader.Losses)) / 2.0,
                });
            })
            .OrderBy(r => r.Team.Division).ToList();
    }

    /// <summary>Per-character season totals, for one season or (seasonId null) all of them.</summary>
    public async Task<List<PlayerSeason>> PlayerSeasonsAsync(int? seasonId, CancellationToken ct = default)
    {
        var lines = await db.StatLines.AsNoTracking()
            .Include(l => l.Character).Include(l => l.Team).Include(l => l.Season)
            .Where(l => seasonId == null || l.SeasonId == seasonId)
            .ToListAsync(ct);

        return lines.GroupBy(l => (l.CharacterId, l.SeasonId))
            .Select(g => new PlayerSeason(
                g.Key.CharacterId, g.First().Character.Name, g.First().Season.Number,
                g.First().Season.InningsPerGame,
                g.OrderBy(l => l.GameId).Select(l => l.Team).DistinctBy(t => t.Id).ToList(),
                StatTotals.Of(g)))
            .ToList();
    }

    /// <summary>
    /// How many games a team played in the season, for the leaderboard minimums. Season 1
    /// has only totals, so its games are worked out from innings pitched instead.
    /// </summary>
    public async Task<Qualifiers> QualifiersAsync(Season season, CancellationToken ct = default)
    {
        // Playoff games have no stat lines, so only the regular season sets the bar.
        var played = await db.Games.Where(g => g.SeasonId == season.Id && g.HomeScore != null && g.Stage == GameStage.RegularSeason)
            .Select(g => new { g.HomeTeamId, g.AwayTeamId }).ToListAsync(ct);
        if (played.Count > 0)
            return Qualifiers.For(played.SelectMany(g => new[] { g.HomeTeamId, g.AwayTeamId })
                .GroupBy(t => t).Max(g => g.Count()));

        var teamOuts = await db.StatLines.Where(l => l.SeasonId == season.Id)
            .GroupBy(l => l.TeamId).Select(g => g.Sum(l => l.OutsPitched)).ToListAsync(ct);
        return Qualifiers.For(teamOuts.Count == 0 ? 0 : Math.Round(teamOuts.Max() / (3.0 * season.InningsPerGame)));
    }

    /// <summary>
    /// Who is on each team now: the draft, then every trade, pickup and drop in order.
    /// Seasons with no recorded moves (season 1) fall back to whoever played for the team.
    /// </summary>
    public async Task<Dictionary<int, List<Character>>> RostersAsync(int seasonId, CancellationToken ct = default)
    {
        var moves = await db.RosterMoves.AsNoTracking().Include(m => m.Character)
            .Where(m => m.SeasonId == seasonId).ToListAsync(ct);

        var rosters = new Dictionary<int, List<Character>>();
        List<Character> Roster(int teamId) =>
            rosters.TryGetValue(teamId, out var r) ? r : rosters[teamId] = [];

        if (moves.Count == 0)
        {
            var played = await db.StatLines.AsNoTracking().Include(l => l.Character)
                .Where(l => l.SeasonId == seasonId).ToListAsync(ct);
            foreach (var g in played.GroupBy(l => l.TeamId))
                Roster(g.Key).AddRange(g.Select(l => l.Character).DistinctBy(c => c.Id));
            return rosters;
        }

        foreach (var m in moves.OrderBy(m => m.Type == RosterMoveType.Draft ? 0 : 1)
                     .ThenBy(m => m.Week).ThenBy(m => m.Date).ThenBy(m => m.DraftPick).ThenBy(m => m.Id))
        {
            if (m.FromTeamId is { } from) Roster(from).RemoveAll(c => c.Id == m.CharacterId);
            if (m.ToTeamId is { } to && m.Type != RosterMoveType.Drop) Roster(to).Add(m.Character);
        }
        return rosters;
    }
}

/// <summary>Ranks player seasons in one category, keeping everyone tied with the last place shown.</summary>
public static class Leaderboard
{
    public sealed record Entry(int Rank, PlayerSeason Player, double Value);

    public static List<Entry> Top(
        IEnumerable<PlayerSeason> players, StatCategory category, Func<PlayerSeason, Qualifiers> qualifiers, int count)
    {
        var all = players.ToList();

        // A season where the whole league totals zero didn't record that stat (season 1 kept
        // no walks/hits allowed or strikeouts), so a 0.00 WHIP there means "unknown", not perfect.
        var tracked = all.GroupBy(p => p.SeasonNumber)
            .Where(g => category.Value(StatTotals.Of(g.Select(p => p.Totals)), g.First().InningsPerGame) is > 0)
            .Select(g => g.Key).ToHashSet();

        var ranked = all
            .Where(p => tracked.Contains(p.SeasonNumber) && qualifiers(p).Meets(p.Totals, category.Qualifier))
            .Select(p => (Player: p, Value: category.Value(p.Totals, p.InningsPerGame)))
            .Where(x => x.Value is not null && (category.Qualifier != Qualifier.None || x.Value > 0))
            .Select(x => (x.Player, Value: Math.Round(x.Value!.Value, 6)))
            .OrderBy(x => category.LowerIsBetter ? x.Value : -x.Value).ThenBy(x => x.Player.Name)
            .ToList();

        var result = new List<Entry>();
        for (var i = 0; i < ranked.Count; i++)
        {
            var rank = i > 0 && ranked[i].Value == ranked[i - 1].Value ? result[i - 1].Rank : i + 1;
            if (rank > count) break;
            result.Add(new Entry(rank, ranked[i].Player, ranked[i].Value));
        }
        return result;
    }
}

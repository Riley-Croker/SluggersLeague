using SluggersLeague.Data.Entities;

namespace SluggersLeague.Import;

/// <summary>
/// Facts about seasons 1 and 2 that the spreadsheet doesn't record reliably, so they're
/// written down here instead of parsed: who owned which team, divisions, home fields,
/// and the two season 2 trades (from the league's Discord, checked against the games).
/// </summary>
public static class LeagueHistory
{
    public record TeamInfo(string Name, string Owner, Division? Division, string? HomeField);

    public record Trade(DateOnly Date, int Week, (string Character, string From, string To)[] Moves);

    /// <summary>Season 1, matched from the draft-board picture. No divisions or home fields recorded.</summary>
    public static readonly TeamInfo[] Season1Teams =
    [
        new("Monsters", "Bear", null, null),
        new("Wilds", "Beau", null, null),
        new("Knights", "Ryan", null, null),
        new("Monkeys", "Riley", null, null),
        new("Bows", "Masyn", null, null),
        new("Muscles", "Griffin", null, null),
        new("Eggs", "Isaiah", null, null),
        new("Fireballs", "Brett", null, null),
    ];

    /// <summary>Season 2, from the Standings and Current Rosters tabs.</summary>
    public static readonly TeamInfo[] Season2Teams =
    [
        new("Rookies", "Brett", Division.Left, "Wario City"),
        new("Fireballs", "Jack", Division.Left, "Peach Ice Garden"),
        new("Smarts", "Caleb", Division.Left, "Yoshi Park"),
        new("Muscles", "Bear", Division.Right, "Daisy Cruiser"),
        new("Monsters", "Beau", Division.Right, "Mario Stadium"),
        new("Monkeys", "Riley", Division.Right, "DK Jungle"),
    ];

    /// <summary>
    /// Season 2 trades. Week = the first week the characters played for their new team.
    /// (A 3-way Rookies/Muscles/Fireballs proposal from 3 Jul never happened.)
    /// </summary>
    public static readonly Trade[] Season2Trades =
    [
        new(new DateOnly(2026, 6, 29), 4,
        [
            ("Red Kritter", "Monkeys", "Smarts"), ("Red Pianta", "Monkeys", "Smarts"),
            ("Funky Kong", "Smarts", "Monkeys"), ("Baby Peach", "Smarts", "Monkeys"),
        ]),
        new(new DateOnly(2026, 7, 3), 5,
        [
            ("Boo", "Muscles", "Smarts"), ("Peach", "Muscles", "Smarts"),
            ("Waluigi", "Smarts", "Muscles"), ("Green Toad", "Smarts", "Muscles"),
        ]),
    ];
}

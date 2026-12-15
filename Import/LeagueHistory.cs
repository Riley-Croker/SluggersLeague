using SluggersLeague.Data.Entities;

namespace SluggersLeague.Import;

/// <summary>
/// Facts about seasons 1 and 2 that the spreadsheet doesn't record reliably, so they're
/// written down here instead of parsed: who owned which team, divisions, home fields,
/// and the two season 2 trades (from the league's Discord, checked against the games).
/// </summary>
public static class LeagueHistory
{
    public record TeamInfo(string Name, string Owner, Division? Division, string? HomeField, int? PlayoffSeed = null);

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

    /// <summary>A season 1 summary line the season 2 sheet left out.</summary>
    public record Season1Line(
        string Team, string Character, string NameInSheet, string Position,
        int AB, int H, int RBI, int HR, int GIDP, int OutsPitched, int ER, int DP, int Errors, int BuddyJumps);

    /// <summary>
    /// Season 1's owner Miis. The season 2 sheet's copy of season 1 dropped them; these lines
    /// are from the original season 1 database ("ASS Stat Database.xlsx", Player Stats tab).
    /// The sheet names each Mii after a person, not a colour. The colours are guesses from the
    /// Mii chemistry chart (Riley, 14 Dec 2026): each is the colour with good chemistry
    /// with most of that team. Isaiah's Mii has 1 run earned but no innings, so it's left out.
    /// (That file also leaves Baby Mario without a team: he played for Isaiah's Eggs, then was
    /// dropped for Baby Peach, so the sheet's Eggs line for him is right.)
    /// </summary>
    public static readonly Season1Line[] Season1Miis =
    [
        new("Monsters",  "Black Mii",      "Bear Mii",    "CF", AB: 14, H: 5, RBI: 1, HR: 0, GIDP: 1, OutsPitched: 0, ER: 0, DP: 1, Errors: 1, BuddyJumps: 0), // Bowser
        new("Monkeys",   "Light Blue Mii", "Riley Mii",   "1B", AB: 9,  H: 5, RBI: 0, HR: 0, GIDP: 1, OutsPitched: 0, ER: 0, DP: 0, Errors: 1, BuddyJumps: 0), // Funky, Tiny
        new("Eggs",      "Pink Mii",       "Isaiah Mii",  "SS", AB: 12, H: 5, RBI: 3, HR: 0, GIDP: 2, OutsPitched: 0, ER: 0, DP: 3, Errors: 0, BuddyJumps: 0), // Toad, Toadette, Baby Peach
        new("Bows",      "White Mii",      "Masyn Mii",   "C",  AB: 10, H: 6, RBI: 1, HR: 0, GIDP: 1, OutsPitched: 0, ER: 0, DP: 0, Errors: 0, BuddyJumps: 0), // Boo, King Boo
        new("Knights",   "Orange Mii",     "Ryan Mii",    "RF", AB: 10, H: 3, RBI: 1, HR: 0, GIDP: 0, OutsPitched: 0, ER: 0, DP: 0, Errors: 0, BuddyJumps: 2), // Daisy, Baby Daisy
        new("Muscles",   "Purple Mii",     "Mao Zedong",  "1B", AB: 11, H: 3, RBI: 1, HR: 0, GIDP: 0, OutsPitched: 4, ER: 1, DP: 0, Errors: 0, BuddyJumps: 0), // Waluigi
        new("Wilds",     "Green Mii",      "Scooby Doo",  "C",  AB: 10, H: 4, RBI: 0, HR: 0, GIDP: 2, OutsPitched: 0, ER: 0, DP: 0, Errors: 0, BuddyJumps: 0), // Koopas, Goomba, Kritter
    ];

    public record Season1Game(int Week, string Away, string Home, int AwayScore, int HomeScore, bool Estimated = false);

    /// <summary>
    /// Season 1's games, from the league chat (Riley, 14 Dec 2026). Nobody recorded who was
    /// home, so the team named first in the chat is listed as away. The three estimated games
    /// only appear in the week 1 standings post (record and run differential): the winner and
    /// margin are known, so they're stored as shutouts by that margin. These 14 games are the
    /// whole season as far as anyone recorded it: the season 1 database's Standings tab and its
    /// innings totals stop at the same point. The posts disagree with each other by 2 runs
    /// (Isaiah +15 after week 1, but his opponents' margins only add up to +13).
    /// </summary>
    public static readonly Season1Game[] Season1Games =
    [
        new(1, "Fireballs", "Knights", 12, 9),   // the first game in league history
        new(1, "Fireballs", "Bows", 4, 2),
        new(1, "Monsters", "Monkeys", 1, 7),
        new(1, "Wilds", "Muscles", 8, 4),
        new(1, "Muscles", "Monkeys", 7, 2),
        new(1, "Monsters", "Wilds", 13, 0, Estimated: true),
        new(1, "Eggs", "Bows", 3, 0, Estimated: true),
        new(1, "Eggs", "Knights", 10, 0, Estimated: true),
        new(2, "Fireballs", "Eggs", 12, 2),
        new(2, "Bows", "Knights", 18, 7),
        new(2, "Monkeys", "Wilds", 10, 15),      // "Battle of the monkeys"
        new(2, "Muscles", "Monsters", 5, 11),
        new(2, "Fireballs", "Muscles", 13, 1),
        new(2, "Monsters", "Eggs", 10, 1),
    ];

    /// <summary>
    /// Season 2, from the Standings and Current Rosters tabs. Seeds are from the playoff
    /// bracket on the Schedule Results tab (the Left division finished in a 3-way 5–5 tie).
    /// </summary>
    public static readonly TeamInfo[] Season2Teams =
    [
        new("Fireballs", "Jack", Division.Left, "Peach Ice Garden", 1),
        new("Rookies", "Brett", Division.Left, "Wario City", 2),
        new("Smarts", "Caleb", Division.Left, "Yoshi Park", 3),
        new("Monkeys", "Riley", Division.Right, "DK Jungle", 1),
        new("Muscles", "Bear", Division.Right, "Daisy Cruiser", 2),
        new("Monsters", "Beau", Division.Right, "Mario Stadium", 3),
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

    // ---- Season 2 postseason -------------------------------------------------------------------

    /// <summary>A playoff game kept only as a score (the sheet has no playoff box scores).</summary>
    public record PlayoffGame(int Game, string Away, string Home, int AwayScore, int HomeScore, string? Field = null);

    /// <summary>A playoff series, better seed first. Games is empty when only the winner is known.</summary>
    public record PlayoffSeriesResult(
        PlayoffRound Round, Division? Division, string HigherSeed, string LowerSeed, string Winner, PlayoffGame[] Games);

    /// <summary>
    /// Season 2's playoffs, from the league chat (Riley, 14 Dec 2026). The Division Series were
    /// one game each. Nobody kept the Division Championship scores, only who went through.
    /// Both Division Series were at the 2 seed, per the league's preview post: Smarts at the Rookies
    /// (Wario City) and Monsters at the Muscles (Daisy Cruiser). The Rookies were seeded ahead of
    /// the Smarts on head-to-head (2–1), though the Smarts had the better run differential.
    /// </summary>
    public static readonly PlayoffSeriesResult[] Season2Playoffs =
    [
        new(PlayoffRound.DivisionSeries, Division.Left, "Rookies", "Smarts", "Rookies",
            [new(1, "Smarts", "Rookies", 1, 3, "Wario City")]),
        new(PlayoffRound.DivisionSeries, Division.Right, "Muscles", "Monsters", "Monsters",
            [new(1, "Monsters", "Muscles", 1, 0, "Daisy Cruiser")]),
        new(PlayoffRound.DivisionChampionship, Division.Left, "Fireballs", "Rookies", "Rookies", []),
        new(PlayoffRound.DivisionChampionship, Division.Right, "Monkeys", "Monsters", "Monkeys", []),
        new(PlayoffRound.Championship, null, "Monkeys", "Rookies", "Monkeys",
        [
            new(1, "Rookies", "Monkeys", 2, 5, "DK Jungle"),
            new(2, "Monkeys", "Rookies", 3, 2, "Wario City"),
        ]),
    ];

    /// <summary>
    /// Season 2's All-Stars, from the ALLSTARS block on the sheet's Standings tab. The sheet
    /// spells Kritter "Ritter".
    /// </summary>
    public static readonly (Division Division, string Position, string Character)[] Season2AllStars =
    [
        (Division.Left, "C", "Birdo"), (Division.Left, "1B", "King K. Rool"), (Division.Left, "2B", "Kritter"),
        (Division.Left, "SS", "Hammer Bro"), (Division.Left, "3B", "Mario"), (Division.Left, "RF", "Blue Dry Bones"),
        (Division.Left, "CF", "Toadette"), (Division.Left, "LF", "Daisy"), (Division.Left, "P", "Bowser Jr."),
        (Division.Right, "C", "Wario"), (Division.Right, "1B", "Red Magikoopa"), (Division.Right, "2B", "Waluigi"),
        (Division.Right, "SS", "Boomerang Bro"), (Division.Right, "3B", "Diddy Kong"), (Division.Right, "RF", "Green Parakoopa"),
        (Division.Right, "CF", "Yoshi"), (Division.Right, "LF", "Yellow Toad"), (Division.Right, "P", "Donkey Kong"),
    ];

    /// <summary>One finalist in an award vote. FirstPlace is null where the post didn't say.</summary>
    public record AwardResult(AwardType Award, int Place, string Character, int Points, int? FirstPlace = null);

    /// <summary>Season 2's awards, voted by the owners (results posted in the league chat).</summary>
    public static readonly AwardResult[] Season2Awards =
    [
        new(AwardType.Mvp, 1, "Birdo", 40, FirstPlace: 2),
        new(AwardType.Mvp, 2, "Boomerang Bro", 38, FirstPlace: 2),
        new(AwardType.Mvp, 3, "Donkey Kong", 35),
        new(AwardType.Mvp, 4, "Mario", 33),
        new(AwardType.Mvp, 5, "Wario", 10),
        new(AwardType.CyWiggler, 1, "Donkey Kong", 57, FirstPlace: 5),
        new(AwardType.CyWiggler, 2, "Bowser Jr.", 34),
        new(AwardType.CyWiggler, 3, "Boo", 31),
        new(AwardType.PlatinumGlove, 1, "Blue Kritter", 48, FirstPlace: 3),
        new(AwardType.PlatinumGlove, 2, "Boomerang Bro", 45),
        new(AwardType.PlatinumGlove, 3, "Yoshi", 29),
        new(AwardType.Lvp, 1, "Baby Mario", 47, FirstPlace: 6),
        new(AwardType.Lvp, 2, "Blue Mii", 25),
        new(AwardType.Lvp, 3, "Blue Magikoopa", 24),
    ];
}

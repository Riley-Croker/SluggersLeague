namespace SluggersLeague.Data.Entities;

// The "who and where" of the league: seasons, people, teams, characters, stadiums.
// Table and column names become snake_case (seasons.innings_per_game) via
// UseSnakeCaseNamingConvention in Program.cs.

public class Season
{
    public int Id { get; set; }

    /// <summary>1, 2, 3 … Unique.</summary>
    public int Number { get; set; }

    public SeasonStatus Status { get; set; }

    /// <summary>Scales ERA and K/x. Seven for every season so far.</summary>
    public int InningsPerGame { get; set; } = 7;

    public List<Team> Teams { get; set; } = [];
    public List<Game> Games { get; set; } = [];
}

/// <summary>A person in the league. Stays the same across seasons; their team does not.</summary>
public class Owner
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public List<Team> Teams { get; set; } = [];
}

public class Field
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

/// <summary>
/// One owner's team in one season. Team names are not identities: the Monsters were
/// Bear's in season 1 and Beau's in season 2, so "the Monsters" only means something
/// together with a season.
/// </summary>
public class Team
{
    public int Id { get; set; }

    public int SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    /// <summary>Null for teams nobody owns (e.g. future minor-league teams).</summary>
    public int? OwnerId { get; set; }
    public Owner? Owner { get; set; }

    public required string Name { get; set; }

    /// <summary>Null where a season had no divisions (season 1 data doesn't record them).</summary>
    public Division? Division { get; set; }

    public League League { get; set; } = League.Majors;

    public int? HomeFieldId { get; set; }
    public Field? HomeField { get; set; }

    /// <summary>
    /// Playoff seed within the division (1 = bye). Until the league picks a standings
    /// tiebreaker, teams with the same record are listed in seed order.
    /// </summary>
    public int? PlayoffSeed { get; set; }
}

/// <summary>A playable character: the canonical spelling every other table points at.</summary>
public class Character
{
    public int Id { get; set; }
    public required string Name { get; set; }

    /// <summary>Speed rating from the season 2 sheet (used later for WAR). Null if unknown.</summary>
    public int? Speed { get; set; }

    /// <summary>True for characters added by the custom-character mod.</summary>
    public bool IsCustom { get; set; }

    public List<CharacterAlias> Aliases { get; set; } = [];
}

/// <summary>
/// Other spellings of a character's name ("DK" → Donkey Kong). Only the importer uses
/// these, to map spreadsheet names onto the canonical list.
/// </summary>
public class CharacterAlias
{
    public int Id { get; set; }

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    public required string Alias { get; set; }
}

/// <summary>
/// Someone allowed to edit. UserId is common.users.id, the platform's shared identity
/// table. It's a plain column, not a foreign key, because MariaDB foreign keys can't
/// point into another database.
/// </summary>
public class Editor
{
    public int UserId { get; set; }
    public EditorRole Role { get; set; }
}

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

    /// <summary>
    /// The character pictured for the team (home page card and badges), picked by an editor.
    /// Null means "work it out": most at-bats for the team, else its first draft pick.
    /// </summary>
    public int? FaceCharacterId { get; set; }
    public Character? FaceCharacter { get; set; }

    /// <summary>Null where a season had no divisions (season 1 data doesn't record them).</summary>
    public Division? Division { get; set; }

    public League League { get; set; } = League.Majors;

    public int? HomeFieldId { get; set; }
    public Field? HomeField { get; set; }

    /// <summary>
    /// Playoff seed within the division (1 = bye), as the bracket was actually seeded. The
    /// standings break ties by run differential; the seed only matters if that ties too.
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

    /// <summary>The game's ratings for them, or null (Miis, or not imported yet).</summary>
    public CharacterRatings? Ratings { get; set; }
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
    /// <summary>common.users.id is a UUID stored as text (varchar(36)).</summary>
    public string UserId { get; set; } = "";
    public EditorRole Role { get; set; }
}

/// <summary>
/// A character's hidden ratings from the game's code (via sluggers.fyi), one row per character.
/// Loaded from Data/Seed/character-ratings.csv by "dotnet run -- import-ratings"; edit that
/// spreadsheet and re-run it to change them. Miis have none: their ratings depend on the Mii.
/// </summary>
public class CharacterRatings
{
    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>Power, Speed, Balanced or Technique.</summary>
    public required string Class { get; set; }
    public bool Captain { get; set; }
    public required string Bats { get; set; }
    public required string Throws { get; set; }
    public required string Ability { get; set; }
    /// <summary>Hitting trajectory: Low, Medium or High.</summary>
    public required string Trajectory { get; set; }

    // Out of 100 unless noted.
    public int SlapContact { get; set; }
    public int ChargeContact { get; set; }
    public int SlapPower { get; set; }
    public int ChargePower { get; set; }
    public int Bunting { get; set; }
    public int Speed { get; set; }
    public int ThrowSpeed { get; set; }
    public int Fielding { get; set; }
    /// <summary>Out of 200.</summary>
    public int FastballSpeed { get; set; }
    /// <summary>Out of 200.</summary>
    public int CurveballSpeed { get; set; }
    public int Curve { get; set; }
    public int Stamina { get; set; }
    /// <summary>0–4.</summary>
    public int Weight { get; set; }
    public int HitboxWidth { get; set; }
    public int HitboxHeight { get; set; }

    public string? StarSwing { get; set; }
    public string? StarPitch { get; set; }
    public string? ChemistryFamily { get; set; }
    /// <summary>Character names separated by "; ".</summary>
    public string? GoodChemistry { get; set; }
    /// <summary>Character names separated by "; ".</summary>
    public string? BadChemistry { get; set; }
}

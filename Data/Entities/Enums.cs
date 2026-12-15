namespace SluggersLeague.Data.Entities;

// Every enum is stored in MariaDB as its name (e.g. 'RegularSeason'), not a number,
// so the tables read sensibly in a SQL client. See SluggersDbContext.ConfigureConventions.

public enum SeasonStatus { Drafting, RegularSeason, Playoffs, Complete }

/// <summary>The league's two divisions (Left and Right).</summary>
public enum Division { Left, Right }

/// <summary>Majors for now; Minors is reserved for the minor-league teams idea.</summary>
public enum League { Majors, Minors }

public enum GameStage { RegularSeason, Playoffs }

/// <summary>
/// Playoff format: in each division, seed 1 has a bye and seeds 2 v 3 play the Division
/// Series; the winner plays seed 1 in the Division Championship; the two division
/// champions meet in the Championship. Every series is best of 3.
/// </summary>
public enum PlayoffRound { DivisionSeries, DivisionChampionship, Championship }

/// <summary>
/// The season awards owners vote on. Cy Wiggler is the league's pitching award; LVP ("least
/// valuable player") is the worst season, voted the same way as the others.
/// </summary>
public enum AwardType { Mvp, CyWiggler, PlatinumGlove, Lvp }

public enum TimeOfDay { Day, Night }

public enum RosterMoveType { Draft, Trade, Pickup, Drop }

public enum EditorRole { Admin, Editor }

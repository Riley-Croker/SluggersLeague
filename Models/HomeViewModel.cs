namespace SluggersLeague.Models;

public class HomeViewModel
{
    /// <summary>MariaDB's version string, or null if the database could not be reached.</summary>
    public string? DatabaseVersion { get; init; }
}

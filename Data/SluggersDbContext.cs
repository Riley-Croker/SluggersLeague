using Microsoft.EntityFrameworkCore;

namespace SluggersLeague.Data;

/// <summary>
/// The app's gateway to the `sluggers` database. Entity sets (Seasons, Games, StatLines …)
/// are added in Phase 3; for now it only proves the connection works.
/// </summary>
public class SluggersDbContext(DbContextOptions<SluggersDbContext> options) : DbContext(options)
{
    /// <summary>The database server's version string, e.g. "12.3.2-MariaDB".</summary>
    public Task<string> GetServerVersionAsync(CancellationToken cancellationToken = default) =>
        // SqlQuery<T> for a scalar expects the column to be named "Value".
        Database.SqlQuery<string>($"SELECT VERSION() AS Value").SingleAsync(cancellationToken);
}

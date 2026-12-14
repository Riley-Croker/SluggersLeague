using Microsoft.EntityFrameworkCore;

namespace SluggersLeague.Data;

/// <summary>
/// <c>dotnet SluggersLeague.dll migrate</c> (on the server: <c>docker compose run --rm sluggers migrate</c>)
///
/// Brings the database up to date with every migration in this build, the same as
/// <c>dotnet ef database update</c> but without the EF tools, which the runtime image doesn't
/// have. Safe to run every deploy: migrations already applied are skipped. The tables and
/// reference data (characters, fields) come from the migrations themselves.
/// </summary>
public static class MigrateCommand
{
    public static async Task<int> RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SluggersDbContext>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
        {
            Console.WriteLine("The database is up to date: no migrations to apply.");
            return 0;
        }
        Console.WriteLine($"Applying {pending.Count} migration(s):");
        foreach (var m in pending) Console.WriteLine($"  {m}");
        await db.Database.MigrateAsync();
        Console.WriteLine("Done.");
        return 0;
    }
}

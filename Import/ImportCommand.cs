using SluggersLeague.Data;

namespace SluggersLeague.Import;

/// <summary>
/// Entry point for: dotnet run -- import "path\to\sheet.xlsx" [--replace]
/// Runs the importer against the configured database and exits instead of starting
/// the web server.
/// </summary>
public static class ImportCommand
{
    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        var path = args.FirstOrDefault(a => !a.StartsWith("--"));
        var replace = args.Contains("--replace");
        if (path is null || !File.Exists(path))
        {
            Console.Error.WriteLine("Usage: dotnet run -- import \"path\\to\\sheet.xlsx\" [--replace]");
            if (path is not null) Console.Error.WriteLine($"File not found: {path}");
            return 2;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SluggersDbContext>();
        try
        {
            await new SeasonImporter(db, Console.Out).RunAsync(path, replace);
            Console.WriteLine("Done.");
            return 0;
        }
        catch (ImportException ex)
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine("Import stopped, nothing was saved:");
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}

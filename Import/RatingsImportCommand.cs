using System.Text;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Import;

/// <summary>
/// <c>dotnet run -- import-ratings [file.csv]</c>
///
/// Loads every character's game ratings from the spreadsheet (by default
/// Data/Seed/character-ratings.csv), replacing what's stored. Rows are matched by the
/// "Character" column, in the site's spelling; an unknown name stops the import before
/// anything is saved. Characters missing from the file lose their ratings.
/// </summary>
public static class RatingsImportCommand
{
    public static async Task<int> RunAsync(IServiceProvider services, string contentRoot, string[] args)
    {
        var path = args.FirstOrDefault() ?? Path.Combine(contentRoot, "Data", "Seed", "character-ratings.csv");
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"No such file: {path}");
            return 2;
        }

        List<Dictionary<string, string>> rows;
        try { rows = ReadCsv(await File.ReadAllTextAsync(path, Encoding.UTF8)); }
        catch (ImportException e) { Console.Error.WriteLine(e.Message); return 1; }

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SluggersDbContext>();
        var characters = await db.Characters.Include(c => c.Ratings).ToDictionaryAsync(c => c.Name, StringComparer.OrdinalIgnoreCase);

        var problems = new List<string>();
        var seen = new HashSet<int>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var line = i + 2; // +1 for the header, +1 because spreadsheets count from 1
            string Text(string column) => row.GetValueOrDefault(column, "").Trim();
            string? Optional(string column) => Text(column) is { Length: > 0 } s ? s : null;
            int Number(string column)
            {
                if (int.TryParse(Text(column), out var n)) return n;
                problems.Add($"Row {line}: \"{column}\" should be a whole number, not \"{Text(column)}\".");
                return 0;
            }

            var name = Text("Character");
            if (name.Length == 0) continue;
            if (!characters.TryGetValue(name, out var character))
            {
                problems.Add($"Row {line}: no character called \"{name}\" on the site.");
                continue;
            }
            if (!seen.Add(character.Id)) { problems.Add($"Row {line}: {name} is listed twice."); continue; }

            var r = character.Ratings ??= new CharacterRatings
            {
                Class = "", Bats = "", Throws = "", Ability = "", Trajectory = "",
            };
            r.Class = Text("Class");
            r.Captain = Text("Captain").Equals("Yes", StringComparison.OrdinalIgnoreCase);
            r.Bats = Text("Bats");
            r.Throws = Text("Throws");
            r.Ability = Text("Ability");
            r.Trajectory = Text("Trajectory");
            r.SlapContact = Number("Slap Contact");
            r.ChargeContact = Number("Charge Contact");
            r.SlapPower = Number("Slap Power");
            r.ChargePower = Number("Charge Power");
            r.Bunting = Number("Bunting");
            r.Speed = Number("Speed");
            r.ThrowSpeed = Number("Throw Speed");
            r.Fielding = Number("Fielding");
            r.FastballSpeed = Number("Fastball Speed");
            r.CurveballSpeed = Number("Curveball Speed");
            r.Curve = Number("Curve");
            r.Stamina = Number("Stamina");
            r.Weight = Number("Weight");
            r.HitboxWidth = Number("Hitbox Width");
            r.HitboxHeight = Number("Hitbox Height");
            r.StarSwing = Optional("Star Swing");
            r.StarPitch = Optional("Star Pitch");
            r.ChemistryFamily = Optional("Chemistry Family");
            r.GoodChemistry = Optional("Good Chemistry");
            r.BadChemistry = Optional("Bad Chemistry");
        }

        if (problems.Count > 0)
        {
            Console.Error.WriteLine("Nothing was saved. Fix these in the spreadsheet and run it again:");
            foreach (var p in problems) Console.Error.WriteLine("  " + p);
            return 1;
        }

        var removed = 0;
        foreach (var c in characters.Values.Where(c => c.Ratings is not null && !seen.Contains(c.Id)))
        {
            db.CharacterRatings.Remove(c.Ratings!);
            removed++;
        }
        await db.SaveChangesAsync();
        Console.WriteLine($"Saved ratings for {seen.Count} characters" + (removed > 0 ? $"; removed {removed} not in the file." : "."));
        var without = characters.Values.Where(c => !seen.Contains(c.Id)).Select(c => c.Name).Order().ToList();
        if (without.Count > 0) Console.WriteLine($"No ratings for: {string.Join(", ", without)}.");
        return 0;
    }

    /// <summary>
    /// Reads a CSV as Excel saves it: a header row, commas between cells, and quotes around
    /// any cell holding a comma, quote or line break ("" inside quotes is one quote).
    /// </summary>
    public static List<Dictionary<string, string>> ReadCsv(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else cell.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { record.Add(cell.ToString()); cell.Clear(); }
            else if (ch is '\r' or '\n')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                record.Add(cell.ToString()); cell.Clear();
                records.Add(record); record = [];
            }
            else cell.Append(ch);
        }
        if (cell.Length > 0 || record.Count > 0) { record.Add(cell.ToString()); records.Add(record); }

        records.RemoveAll(r => r.All(string.IsNullOrWhiteSpace));
        if (records.Count == 0) throw new ImportException("The spreadsheet is empty.");
        var header = records[0].Select(h => h.Trim().TrimStart('﻿')).ToList();
        if (!header.Contains("Character")) throw new ImportException("The first row needs a \"Character\" column.");
        return records.Skip(1)
            .Select(r => header.Select((h, i) => (h, v: i < r.Count ? r[i] : ""))
                .Where(x => x.h.Length > 0).GroupBy(x => x.h).ToDictionary(g => g.Key, g => g.First().v))
            .ToList();
    }
}

using System.Globalization;
using System.Text;
using ExcelDataReader;

namespace SluggersLeague.Import;

/// <summary>
/// Reads the sheets the importer needs from the league's .xlsx into plain rows of
/// cell values. Formula cells come back as their last calculated value.
/// </summary>
public sealed class Workbook
{
    private readonly Dictionary<string, List<object?[]>> _sheets;

    private Workbook(Dictionary<string, List<object?[]>> sheets) => _sheets = sheets;

    public static Workbook Open(string path, params string[] sheetNames)
    {
        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Open(stream, sheetNames);
    }

    /// <summary>Reads from any stream, e.g. an uploaded file. The stream must be seekable.</summary>
    public static Workbook Open(Stream stream, params string[] sheetNames)
    {
        // ExcelDataReader needs the legacy Windows code pages, which .NET doesn't load by default.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        using var reader = ExcelReaderFactory.CreateReader(stream);

        var sheets = new Dictionary<string, List<object?[]>>(StringComparer.OrdinalIgnoreCase);
        do
        {
            if (!sheetNames.Contains(reader.Name, StringComparer.OrdinalIgnoreCase)) continue;
            var rows = new List<object?[]>();
            while (reader.Read())
            {
                // GetValues is declared with non-null object[], but blank cells come back null.
                var values = new object[reader.FieldCount];
                reader.GetValues(values);
                rows.Add(values!);
            }
            sheets[reader.Name] = rows;
        } while (reader.NextResult());

        var missing = sheetNames.Where(n => !sheets.ContainsKey(n)).ToList();
        if (missing.Count > 0)
            throw new ImportException($"Workbook has no sheet named: {string.Join(", ", missing)}");
        return new Workbook(sheets);
    }

    public List<object?[]> Sheet(string name) => _sheets[name];

    // ---- Cell helpers ----------------------------------------------------------------

    public static object? Cell(object?[] row, int index) => index < row.Length ? row[index] : null;

    public static string? Text(object?[] row, int index) =>
        Cell(row, index) switch
        {
            null => null,
            double d => d.ToString(CultureInfo.InvariantCulture),
            var v => v.ToString()?.Trim() is { Length: > 0 } s ? s : null,
        };

    public static double Number(object?[] row, int index) =>
        Cell(row, index) switch
        {
            null => 0,
            double d => d,
            string s when string.IsNullOrWhiteSpace(s) => 0,
            string s => double.Parse(s, CultureInfo.InvariantCulture),
            var v => Convert.ToDouble(v, CultureInfo.InvariantCulture),
        };

    /// <summary>Excel stores dates as day counts; date-formatted cells may already be DateTime.</summary>
    public static DateTime? Date(object?[] row, int index) =>
        Cell(row, index) switch
        {
            DateTime d => d,
            double d => DateTime.FromOADate(d),
            _ => null,
        };

    /// <summary>Column index for each header name in the given row (trimmed, case-insensitive).</summary>
    public static Dictionary<string, int> Headers(object?[] headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headerRow.Length; i++)
            if (Text(headerRow, i) is { } name && !map.ContainsKey(name)) map[name] = i;
        return map;
    }
}

/// <summary>A problem with the source data that stops the import.</summary>
public class ImportException(string message) : Exception(message);

using System.Globalization;

namespace SluggersLeague.Stats;

/// <summary>How numbers are written on the site, in baseball style.</summary>
public static class Format
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public const string None = "—";

    /// <summary>Batting rates: .486, 1.086 (no leading zero under 1).</summary>
    public static string Rate(double? value) => value switch
    {
        null => None,
        < 1 and >= 0 => value.Value.ToString("0.000", Inv)[1..],
        _ => value.Value.ToString("0.000", Inv),
    };

    /// <summary>ERA, WHIP, K/7: 2.04.</summary>
    public static string Decimal2(double? value) => value is null ? None : value.Value.ToString("0.00", Inv);

    /// <summary>Innings from outs: 185 outs → "61.2" (61 innings and 2 outs, not 61.2 innings).</summary>
    public static string Innings(int outs) => $"{outs / 3}.{outs % 3}";

    /// <summary>Win percentage: .700, 1.000.</summary>
    public static string Pct(double value) => Rate(value);

    /// <summary>Games behind: "—" for the leader, then 1, 1.5, 2 ...</summary>
    public static string GamesBehind(double gb) => gb <= 0 ? None : gb.ToString("0.#", Inv);

    public static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString(Inv);
}

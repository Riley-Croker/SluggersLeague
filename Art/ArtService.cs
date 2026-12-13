using System.Text;

namespace SluggersLeague.Art;

public enum ArtKind { Character, Field, Team }

/// <summary>
/// Finds the picture for a character, stadium or team, if one has been added. Pictures
/// are plain files named after the thing (wwwroot/img/characters/red-kritter.png), so
/// adding one is just dropping a file in; anything without a picture gets a drawn
/// placeholder instead (see _Portrait.cshtml).
/// </summary>
public class ArtService(IWebHostEnvironment env)
{
    private static readonly string[] Extensions = [".webp", ".png", ".jpg", ".jpeg", ".gif", ".svg"];

    public static string Folder(ArtKind kind) => kind switch
    {
        ArtKind.Character => "characters",
        ArtKind.Field => "fields",
        _ => "teams",
    };

    /// <summary>"Bowser Jr." → "bowser-jr", "King K. Rool" → "king-k-rool".</summary>
    public static string Slug(string name)
    {
        var sb = new StringBuilder();
        foreach (var ch in name.ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }

    /// <summary>App-relative path ("~/img/...") of the picture, or null if there isn't one.</summary>
    public string? Find(ArtKind kind, string name) => FindIn(Folder(kind), name);

    /// <summary>
    /// A character's full-size render (img/characters/full/), for the big picture on their
    /// page. The circles use the small in-game mugshot instead.
    /// </summary>
    public string? FindFullArt(string characterName) => FindIn("characters/full", characterName);

    private string? FindIn(string folder, string name)
    {
        var slug = Slug(name);
        foreach (var ext in Extensions)
        {
            var path = $"img/{folder}/{slug}{ext}";
            if (env.WebRootFileProvider.GetFileInfo(path).Exists) return "~/" + path;
        }
        return null;
    }

    // ---- Placeholder colours ------------------------------------------------------------

    private static readonly (string Word, string Color)[] ColorWords =
    [
        ("light blue", "#7cc8f0"), ("light green", "#8fd16a"), ("red", "#e52521"), ("blue", "#2b6cd4"), ("green", "#43b047"),
        ("yellow", "#f2c200"), ("purple", "#8a4fc7"), ("pink", "#f27bb3"), ("black", "#2a2a2a"),
        ("white", "#c9cfd6"), ("brown", "#8b5a2b"), ("orange", "#f28a1c"), ("gray", "#8a8f98"),
    ];

    /// <summary>
    /// Background for a placeholder: the character's colour if their name has one
    /// ("Red Kritter" → red), otherwise a colour picked steadily from the name.
    /// </summary>
    public static string PlaceholderColor(string name)
    {
        var lower = name.ToLowerInvariant();
        foreach (var (word, color) in ColorWords)
            if (lower.StartsWith(word + " ")) return color;

        var hash = 0;
        foreach (var ch in name) hash = unchecked(hash * 31 + ch);
        return $"hsl({Math.Abs(hash % 360)} 62% 46%)";
    }

    /// <summary>"Red Kritter" → "K", "Donkey Kong" → "DK", "Mario" → "M": the name minus its colour word.</summary>
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var colour = ColorWords.FirstOrDefault(c => name.StartsWith(c.Word + " ", StringComparison.OrdinalIgnoreCase)).Word;
        if (colour is not null) words.RemoveRange(0, colour.Split(' ').Length);
        return string.Concat(words.Where(w => char.IsLetter(w[0])).Take(2).Select(w => char.ToUpperInvariant(w[0])));
    }
}

/// <summary>What _Portrait.cshtml draws: a picture if there is one, else initials on a colour.</summary>
public sealed record Portrait(string Name, ArtKind Kind = ArtKind.Character, string Size = "md");

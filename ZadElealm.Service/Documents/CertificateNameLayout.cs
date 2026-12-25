namespace ZadElealm.Service.Documents;

/// <summary>Puts a long student name on two balanced lines without splitting a compound name.</summary>
public static class CertificateNameLayout
{
    private const int SingleLineLength = 16;

    private static readonly HashSet<string> Prefixes =
        ["عبد", "أبو", "ابو", "أم", "ام", "بن", "ابن", "بنت", "آل"];

    public static IReadOnlyList<string> Split(string? name)
    {
        var parts = new List<string>();
        foreach (var word in (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (parts.Count > 0 && Prefixes.Contains(parts[^1].Split(' ')[^1]))
                parts[^1] += $" {word}";
            else
                parts.Add(word);
        }

        var full = string.Join(' ', parts);
        if (full.Length <= SingleLineLength || parts.Count < 2)
            return [full];

        // When two splits are equally balanced, the longer line goes first.
        return Enumerable.Range(1, parts.Count - 1)
            .Select(count => new[]
            {
                string.Join(' ', parts.Take(count)),
                string.Join(' ', parts.Skip(count))
            })
            .MinBy(lines => Math.Abs(lines[0].Length - lines[1].Length) + (lines[1].Length > lines[0].Length ? 0.5 : 0))!;
    }
}

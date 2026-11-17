using System.Text.RegularExpressions;

namespace Pathwise.Core;

public sealed class NameQuery
{
    private readonly string[] terms;
    private readonly Regex?[] patterns;
    public NameQuery(string text)
    {
        terms = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        foreach (var term in terms)
            foreach (string literal in term.Split(['*', '?'], StringSplitOptions.RemoveEmptyEntries)) AddTrigrams(required, literal);
        patterns = terms.Select(t => t.IndexOfAny(['*', '?']) < 0 ? null :
            new Regex("^" + Regex.Escape(t).Replace(@"\*", ".*").Replace(@"\?", ".") + "$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(100))).ToArray();
    }

    private readonly byte[] required = new byte[256];
    private static void AddTrigrams(byte[] bits, string text)
    {
        text = text.ToUpperInvariant();
        for (int i = 0; i + 2 < text.Length; i++)
        {
            uint hash = 2166136261;
            for (int j = 0; j < 3; j++) hash = (hash ^ text[i + j]) * 16777619;
            for (int j = 0; j < 3; j++)
            {
                int bit = (int)(hash & 2047);
                bits[bit >> 3] |= (byte)(1 << (bit & 7));
                hash = (hash >> 11) | (hash << 21);
            }
        }
    }
    public static string SummarizeNames(IEnumerable<string> names)
    {
        var bits = new byte[256];
        foreach (string name in names) AddTrigrams(bits, name);
        return Convert.ToBase64String(bits);
    }
    public bool CouldMatch(string? summary)
    {
        if (summary == null) return true;
        Span<byte> bits = stackalloc byte[256];
        if (!Convert.TryFromBase64String(summary, bits, out int count) || count != 256) return true;
        for (int i = 0; i < bits.Length; i++) if ((bits[i] & required[i]) != required[i]) return false;
        return true;
    }

    public bool Matches(string name)
    {
        for (int i = 0; i < terms.Length; i++)
            if (patterns[i] is { } pattern ? !pattern.IsMatch(name) : !name.Contains(terms[i], StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
}

using System.Text.RegularExpressions;

namespace Pathwise.Core;

public sealed class NameQuery
{
    private readonly string[] terms;
    private readonly Regex?[] patterns;
    private readonly int[] requiredOffsets;
    internal string? StorageLiteral { get; }
    public NameQuery(string text)
    {
        terms = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var literals = terms.SelectMany(term => term.Split(['*', '?'], StringSplitOptions.RemoveEmptyEntries))
            .Where(literal => literal.All(c => c <= 127)).ToArray();
        StorageLiteral = literals.OrderByDescending(literal => literal.Length).FirstOrDefault()?.ToUpperInvariant();
        foreach (string literal in literals) AddTrigrams(required, literal);
        requiredOffsets = Enumerable.Range(0, required.Length).Where(i => required[i] != 0).ToArray();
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
        if (summary == null || requiredOffsets.Length == 0) return true;
        Span<byte> bits = stackalloc byte[256];
        if (!Convert.TryFromBase64String(summary, bits, out int count) || count != 256) return true;
        foreach (int i in requiredOffsets) if ((bits[i] & required[i]) != required[i]) return false;
        return true;
    }

    public bool Matches(string name)
    {
        for (int i = 0; i < terms.Length; i++)
            if (patterns[i] is { } pattern ? !pattern.IsMatch(name) : !name.Contains(terms[i], StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
}

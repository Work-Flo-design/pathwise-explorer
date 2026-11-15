using System.Globalization;

namespace Pathwise.Core;

/// <summary>Incremental name selection with longest-prefix fallback, without filesystem access.</summary>
public sealed class NamePrefixSearch
{
    public string Query { get; private set; } = "";
    private string? scope;
    private long lastInput;
    public const int PauseMilliseconds = 1500;

    public void Reset() { Query = ""; scope = null; lastInput = 0; }

    public int Type(IReadOnlyList<string> names, string text, long timestamp, string? currentScope)
    {
        if (string.IsNullOrEmpty(text) || text.Any(char.IsControl)) return -1;
        if (!string.Equals(scope, currentScope, StringComparison.OrdinalIgnoreCase)
            || timestamp < lastInput || timestamp - lastInput > PauseMilliseconds) Query = "";
        scope = currentScope;
        lastInput = timestamp;
        Query += text;
        var starts = StringInfo.ParseCombiningCharacters(Query);
        for (int length = starts.Length; length > 0; length--)
        {
            string prefix = length == starts.Length ? Query : Query[..starts[length]];
            for (int index = 0; index < names.Count; index++)
                if (CultureInfo.CurrentCulture.CompareInfo.IsPrefix(names[index], prefix, CompareOptions.IgnoreCase))
                    return index;
        }
        return -1; // Keep the existing selection when not even the first letter matches.
    }
}
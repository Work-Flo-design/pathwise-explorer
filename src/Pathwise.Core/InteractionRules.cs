namespace Pathwise.Core;

public enum TransferAction { None, Copy, Move, Link }
public enum SortField { Name, Kind, Size, Created, Modified }

public static class InteractionRules
{
    public static bool IsRoot(string path) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)), Path.TrimEndingDirectorySeparator(Path.GetPathRoot(Path.GetFullPath(path))!), StringComparison.OrdinalIgnoreCase);
    public static bool SamePath(string? first, string? second) => first != null && second != null && string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)), StringComparison.OrdinalIgnoreCase);
    public static TransferAction ResolveTransfer(IReadOnlyList<string> sources, string? destination, bool control, bool shift, bool alt, Func<string, string?>? sourceIdentity = null)
    {
        if (sources.Count == 0 || string.IsNullOrWhiteSpace(destination)) return TransferAction.None;
        sourceIdentity ??= path => Path.GetPathRoot(path);
        var root = sourceIdentity(Path.GetFullPath(destination));
        var action = alt || (control && shift) ? TransferAction.Link : control ? TransferAction.Copy : shift ? TransferAction.Move : root != null && sources.All(s => string.Equals(root, sourceIdentity(Path.GetFullPath(s)), StringComparison.OrdinalIgnoreCase)) ? TransferAction.Move : TransferAction.Copy;
        if (action == TransferAction.Move && sources.All(p => SamePath(Path.GetDirectoryName(Path.GetFullPath(p)), destination))) return TransferAction.None;
        return action;
    }

    public static bool IsInsideOrSame(string candidate, string parent)
    {
        var child = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var root = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Equals(child, root, StringComparison.OrdinalIgnoreCase) || child.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    public static BrowserEntry[] Sort(IEnumerable<BrowserEntry> entries, SortField field, bool descending)
    {
        Func<BrowserEntry, IComparable?> key = field switch
        {
            SortField.Kind => e => e.Kind,
            SortField.Size => e => e.Length,
            SortField.Created => e => e.Created,
            SortField.Modified => e => e.Modified,
            _ => e => e.Name
        };
        var comparer = Comparer<IComparable?>.Create((a, b) => a is string first && b is string second ? StringComparer.CurrentCultureIgnoreCase.Compare(first, second) : a == null ? b == null ? 0 : -1 : a.CompareTo(b));
        // Parent first, then directories. Sorting never intermingles files and folders.
        var groups = entries.OrderByDescending(e => e.IsParent).ThenByDescending(e => e.IsDirectory);
        return (descending ? groups.ThenByDescending(key, comparer) : groups.ThenBy(key, comparer)).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}

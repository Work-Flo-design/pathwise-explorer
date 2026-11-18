namespace Pathwise.Core;

// Stable merge sort with cooperative cancellation, preserving the existing sort rules.
public static class SearchOrdering
{
    private readonly record struct Item(BrowserEntry Entry, IComparable? Key);
    public static BrowserEntry[] Sort(IReadOnlyList<BrowserEntry> entries, SortField field, bool descending, CancellationToken token)
    {
        var data = new Item[entries.Count];
        for (int i = 0; i < data.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var e = entries[i];
            IComparable? key = field switch
            {
                SortField.Kind => e.Kind, SortField.Size => e.Length, SortField.Created => e.Created,
                SortField.Modified => e.Modified, _ => e.Name
            };
            data[i] = new(e, key);
        }
        var buffer = new Item[data.Length];
        var names = StringComparer.CurrentCultureIgnoreCase;
        int Compare(Item a, Item b)
        {
            int group = b.Entry.IsParent.CompareTo(a.Entry.IsParent);
            if (group == 0) group = b.Entry.IsDirectory.CompareTo(a.Entry.IsDirectory);
            if (group != 0) return group;
            int key = a.Key is string first && b.Key is string second ? names.Compare(first, second)
                : a.Key == null ? b.Key == null ? 0 : -1 : a.Key.CompareTo(b.Key);
            if (key != 0) return descending ? -Math.Sign(key) : key;
            return names.Compare(a.Entry.Name, b.Entry.Name);
        }
        for (int width = 1; width < data.Length; width = width > data.Length / 2 ? data.Length : width * 2)
        {
            for (int start = 0; start < data.Length; start += width * 2)
            {
                int middle = Math.Min(start + width, data.Length), end = Math.Min(start + width * 2, data.Length);
                int left = start, right = middle;
                for (int k = start; k < end; k++)
                {
                    if ((k & 255) == 0) token.ThrowIfCancellationRequested();
                    buffer[k] = right >= end || (left < middle && Compare(data[left], data[right]) <= 0) ? data[left++] : data[right++];
                }
            }
            (data, buffer) = (buffer, data);
        }
        var result = new BrowserEntry[data.Length];
        for (int i = 0; i < data.Length; i++)
        {
            if ((i & 255) == 0) token.ThrowIfCancellationRequested();
            result[i] = data[i].Entry;
        }
        token.ThrowIfCancellationRequested();
        return result;
    }
}

namespace Pathwise.Core;

// Thread-safe LRU with both entry and weight limits. Values must be immutable.
public sealed class BoundedCache<TKey, TValue> where TKey : notnull
{
    private sealed record Item(TKey Key, TValue Value, long Weight);
    private readonly object gate = new();
    private readonly Dictionary<TKey, LinkedListNode<Item>> entries;
    private readonly LinkedList<Item> recent = new();
    private readonly int capacity;
    private readonly long maximumWeight;
    private long weight;

    public BoundedCache(int capacity, long maximumWeight, IEqualityComparer<TKey>? comparer = null)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (maximumWeight <= 0) throw new ArgumentOutOfRangeException(nameof(maximumWeight));
        this.capacity = capacity; this.maximumWeight = maximumWeight;
        entries = new(comparer);
    }

    public int Count { get { lock (gate) return entries.Count; } }
    public long Weight { get { lock (gate) return weight; } }

    public bool TryGet(TKey key, out TValue value)
    {
        lock (gate)
        {
            if (!entries.TryGetValue(key, out var node)) { value = default!; return false; }
            recent.Remove(node);
            recent.AddFirst(node);
            value = node.Value.Value;
            return true;
        }
    }

    public bool Remove(TKey key)
    {
        lock (gate)
        {
            if (!entries.Remove(key, out var node)) return false;
            recent.Remove(node); weight -= node.Value.Weight; return true;
        }
    }

    public void Set(TKey key, TValue value, long itemWeight)
    {
        if (itemWeight <= 0) throw new ArgumentOutOfRangeException(nameof(itemWeight));
        lock (gate)
        {
            if (entries.Remove(key, out var previous))
            {
                recent.Remove(previous);
                weight -= previous.Value.Weight;
            }
            if (itemWeight > maximumWeight) return;
            while (entries.Count >= capacity || weight > maximumWeight - itemWeight)
            {
                var oldest = recent.Last!;
                recent.RemoveLast();
                entries.Remove(oldest.Value.Key);
                weight -= oldest.Value.Weight;
            }
            var node = recent.AddFirst(new Item(key, value, itemWeight));
            entries.Add(key, node);
            weight += itemWeight;
        }
    }
}

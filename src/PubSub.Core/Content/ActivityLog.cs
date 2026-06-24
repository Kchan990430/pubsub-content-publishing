namespace PubSub.Core.Content;

/// <summary>Thread-safe, in-memory record of subscriber activity; the API reads it to display results.</summary>
public sealed class ActivityLog
{
    private readonly List<ActivityEntry> _entries = new();
    private readonly object _gate = new();

    public void Add(ActivityEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_gate)
        {
            _entries.Add(entry);
        }
    }

    public IReadOnlyList<ActivityEntry> GetAll()
    {
        lock (_gate)
        {
            return _entries.ToList();
        }
    }

    public int Count
    {
        get { lock (_gate) { return _entries.Count; } }
    }
}

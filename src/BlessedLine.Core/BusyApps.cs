namespace BlessedLine.Core;

/// <summary>
/// Picks the applications that are downloading heavily and keeps their order calm. Rates are smoothed,
/// an application leaves only after a quiet spell, and it overtakes another only by a clear and lasting margin.
/// </summary>
public sealed class BusyApps
{
    public const int Slots = 3;
    public const double EnterRate = 50_000;
    public const double LeaveRate = 10_000;
    public const double OvertakeFactor = 1.5;
    public static readonly TimeSpan OvertakeAfter = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan LeaveAfter = TimeSpan.FromSeconds(15);
    private const double SmoothingSeconds = 4;

    private sealed class Entry
    {
        public double Rate;
        public double QuietSeconds;
        public double LeadSeconds;
    }

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _order = new(Slots);

    /// <summary>Busy applications, the leader first.</summary>
    public IReadOnlyList<string> Order => _order;

    /// <summary>Smoothed download rate in bytes per second.</summary>
    public double Rate(string app) => _entries.TryGetValue(app, out var entry) ? entry.Rate : 0;

    public void Clear()
    {
        _entries.Clear();
        _order.Clear();
    }

    /// <summary>Adds what each application downloaded since the last sample. Applications left out downloaded nothing.</summary>
    public void Sample(IReadOnlyDictionary<string, long> received, double seconds)
    {
        if (seconds <= 0) return;
        foreach (var (app, bytes) in received)
            if (bytes > 0) _entries.TryAdd(app, new());

        var weight = 1 - Math.Exp(-seconds / SmoothingSeconds);
        foreach (var (app, entry) in _entries.ToArray())
        {
            entry.Rate += weight * (received.GetValueOrDefault(app) / seconds - entry.Rate);
            entry.QuietSeconds = entry.Rate < LeaveRate ? entry.QuietSeconds + seconds : 0;
            if (entry.Rate < 1 && !_order.Contains(app, StringComparer.OrdinalIgnoreCase)) _entries.Remove(app);
        }

        _order.RemoveAll(app => _entries[app].QuietSeconds >= LeaveAfter.TotalSeconds);
        foreach (var app in _entries.Keys.Where(app => _entries[app].Rate >= EnterRate && !Listed(app))
                     .OrderByDescending(Rate).ThenBy(app => app, StringComparer.OrdinalIgnoreCase).ToArray())
        {
            if (_order.Count < Slots) _order.Add(app);
            else if (Leads(app, _order[^1], seconds))
            {
                _order[^1] = app;
                Climb(Slots - 1);
            }
        }

        for (var i = 1; i < _order.Count; i++)
            if (Leads(_order[i], _order[i - 1], seconds)) Climb(i);
    }

    private bool Listed(string app) => _order.Contains(app, StringComparer.OrdinalIgnoreCase);

    private bool Leads(string app, string other, double seconds)
    {
        var entry = _entries[app];
        entry.LeadSeconds = entry.Rate > OvertakeFactor * _entries[other].Rate ? entry.LeadSeconds + seconds : 0;
        return entry.LeadSeconds >= OvertakeAfter.TotalSeconds;
    }

    // Goes straight past everyone it clearly beats, so a big download does not crawl up one place at a time.
    private void Climb(int from)
    {
        var app = _order[from];
        var to = from;
        while (to > 0 && _entries[app].Rate > OvertakeFactor * _entries[_order[to - 1]].Rate) to--;
        _order.RemoveAt(from);
        _order.Insert(to, app);
        _entries[app].LeadSeconds = 0;
    }
}

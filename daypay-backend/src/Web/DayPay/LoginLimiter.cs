using System.Collections.Concurrent;

namespace DayPay.Web.DayPay;

public sealed class LoginLimiter
{
    private readonly ConcurrentDictionary<string, Attempt> _attempts = new();
    private long _checks;
    private sealed class Attempt
    {
        public List<DateTimeOffset> Failures { get; } = [];
        public DateTimeOffset? BlockedUntil { get; set; }
        public DateTimeOffset LastSeen { get; set; } = DateTimeOffset.UtcNow;
    }

    public bool IsBlocked(string key)
    {
        if (Interlocked.Increment(ref _checks) % 256 == 0) Prune();
        var entry = _attempts.GetOrAdd(key, _ => new Attempt());
        lock (entry) { entry.LastSeen = DateTimeOffset.UtcNow; return entry.BlockedUntil > DateTimeOffset.UtcNow; }
    }

    public void Fail(string key)
    {
        var entry = _attempts.GetOrAdd(key, _ => new Attempt());
        lock (entry)
        {
            var now = DateTimeOffset.UtcNow;
            entry.LastSeen = now;
            entry.Failures.RemoveAll(x => x < now.AddMinutes(-15));
            entry.Failures.Add(now);
            if (entry.Failures.Count >= 5) entry.BlockedUntil = now.AddMinutes(15);
        }
    }

    public void Success(string key) => _attempts.TryRemove(key, out _);

    private void Prune()
    {
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(-30);
        foreach (var pair in _attempts)
        {
            lock (pair.Value)
            {
                if (pair.Value.LastSeen < cutoff) _attempts.TryRemove(pair.Key, out _);
            }
        }
    }
}

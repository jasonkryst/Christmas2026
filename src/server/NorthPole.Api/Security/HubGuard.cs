using System.Collections.Concurrent;

namespace NorthPole.Api.Security;

/// <summary>
/// Abuse limits for the real-time hub, which the HTTP rate limiter doesn't cover:
/// failed joins per IP (no guessing room codes) and messages per connection (no flooding a room).
/// </summary>
public sealed class HubGuard(TimeProvider time)
{
    public const int MaxFailedJoinsPerMinute = 20;
    public const double MessagesPerSecond = 40;
    public const double MessageBurst = 80;

    private readonly ConcurrentDictionary<string, (int Count, DateTimeOffset WindowStart)> _failedJoins = new();
    private readonly ConcurrentDictionary<string, (double Tokens, DateTimeOffset At)> _buckets = new();

    public bool JoinAllowed(string ip)
    {
        var now = time.GetUtcNow();
        return !_failedJoins.TryGetValue(ip, out var f) || now - f.WindowStart > TimeSpan.FromMinutes(1) || f.Count < MaxFailedJoinsPerMinute;
    }

    public void JoinFailed(string ip)
    {
        var now = time.GetUtcNow();
        _failedJoins.AddOrUpdate(ip, _ => (1, now), (_, f) => now - f.WindowStart > TimeSpan.FromMinutes(1) ? (1, now) : (f.Count + 1, f.WindowStart));
        if (_failedJoins.Count > 10_000) // stale entries from a scan: start over rather than grow forever
            foreach (var k in _failedJoins.Where(kv => now - kv.Value.WindowStart > TimeSpan.FromMinutes(1)).Select(kv => kv.Key).ToList()) _failedJoins.TryRemove(k, out _);
    }

    /// <summary>Token bucket per connection. False means drop this message.</summary>
    public bool MessageAllowed(string connectionId)
    {
        var now = time.GetUtcNow();
        var allowed = false;
        _buckets.AddOrUpdate(connectionId,
            _ => { allowed = true; return (MessageBurst - 1, now); },
            (_, b) =>
            {
                var tokens = Math.Min(MessageBurst, b.Tokens + (now - b.At).TotalSeconds * MessagesPerSecond);
                allowed = tokens >= 1;
                return (allowed ? tokens - 1 : tokens, now);
            });
        return allowed;
    }

    public void Forget(string connectionId) => _buckets.TryRemove(connectionId, out _);
}

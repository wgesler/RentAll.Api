using System.Collections.Concurrent;

namespace RentAll.Api.Services;

/// <summary>In-memory limit on anonymous requests (Contact Us, password reset): at most N per key within a time window.</summary>
public static class RequestRateLimiter
{
    private static readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> RequestsByKey = new();

    public static bool TryRecord(string bucket, string key, int maxRequests, TimeSpan window)
    {
        var now = DateTimeOffset.UtcNow;
        var requests = RequestsByKey.GetOrAdd(bucket + "|" + key.Trim().ToLowerInvariant(), _ => new Queue<DateTimeOffset>());
        lock (requests)
        {
            while (requests.Count > 0 && now - requests.Peek() > window)
                requests.Dequeue();
            if (requests.Count >= maxRequests)
                return false;
            requests.Enqueue(now);
            return true;
        }
    }
}

using System.Collections.Concurrent;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// Lets each user refresh quotes by hand once per <see cref="Window"/>: the free API plans count requests.
/// ponytail: in memory, so a restart forgets it; fine for one process.
/// </summary>
public sealed class QuoteRefreshThrottle(TimeProvider timeProvider)
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _last = new();

    public bool TryEnter(Guid userId)
    {
        var now = timeProvider.GetUtcNow();
        while (true)
        {
            if (!_last.TryGetValue(userId, out var last))
            {
                if (_last.TryAdd(userId, now)) return true;
                continue;
            }

            if (now - last < Window) return false;
            if (_last.TryUpdate(userId, now, last)) return true;
        }
    }
}

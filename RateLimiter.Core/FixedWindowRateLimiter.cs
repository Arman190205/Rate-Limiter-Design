using System;

namespace RateLimiter.Core;

/// <summary>
/// A thread-safe rate limiter implementation of the Fixed Window Counter algorithm.
/// </summary>
public class FixedWindowRateLimiter : IRateLimiter
{
    private readonly long _limit;
    private readonly TimeSpan _windowSize;
    private readonly object _lock = new();

    private long _currentWindowId;
    private long _count;

    /// <summary>
    /// Initializes a new instance of the <see cref="FixedWindowRateLimiter"/> class.
    /// </summary>
    /// <param name="limit">Max number of requests per window.</param>
    /// <param name="windowSize">The size of each fixed window.</param>
    public FixedWindowRateLimiter(long limit, TimeSpan windowSize)
    {
        _limit = limit;
        _windowSize = windowSize;
        _currentWindowId = GetWindowId(DateTime.UtcNow);
        _count = 0;
    }

    private long GetWindowId(DateTime time)
    {
        return time.Ticks / _windowSize.Ticks;
    }

    /// <summary>
    /// Evaluates if the request is within the allowed limits of the current fixed window.
    /// </summary>
    public bool AllowRequest()
    {
        lock (_lock)
        {
            long nowWindowId = GetWindowId(DateTime.UtcNow);
            if (nowWindowId > _currentWindowId)
            {
                _currentWindowId = nowWindowId;
                _count = 0;
            }

            if (_count < _limit)
            {
                _count++;
                return true;
            }
            return false;
        }
    }
}

using System;
using System.Collections.Generic;

namespace RateLimiter.Core;

/// <summary>
/// A thread-safe rate limiter implementation of the Sliding Window Log algorithm.
/// This algorithm stores every request's exact timestamp, providing precise rate limiting 
/// but at the cost of O(N) space where N is the number of requests in the window.
/// </summary>
public class SlidingLogRateLimiter : IRateLimiter
{
    private readonly long _limit;
    private readonly TimeSpan _windowSize;
    private readonly List<DateTime> _timestamps = new();
    private readonly object _lock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SlidingLogRateLimiter"/> class.
    /// </summary>
    /// <param name="limit">Max number of requests per sliding window.</param>
    /// <param name="windowSize">The size of the sliding window.</param>
    public SlidingLogRateLimiter(long limit, TimeSpan windowSize)
    {
        _limit = limit;
        _windowSize = windowSize;
    }

    /// <summary>
    /// Evaluates request allowance by keeping an exact timestamp log.
    /// </summary>
    public bool AllowRequest()
    {
        lock (_lock)
        {
            DateTime now = DateTime.UtcNow;
            DateTime cutoff = now - _windowSize;

            // Remove timestamps older than current window boundary
            _timestamps.RemoveAll(t => t < cutoff);

            if (_timestamps.Count < _limit)
            {
                _timestamps.Add(now);
                return true;
            }
            return false;
        }
    }
}

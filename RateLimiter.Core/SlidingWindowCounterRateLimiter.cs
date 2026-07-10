using System;

namespace RateLimiter.Core;

/// <summary>
/// A thread-safe rate limiter implementation of the Sliding Window Counter (Estimation) algorithm.
/// This algorithm approximates the rate over the sliding window in O(1) time and memory by
/// weighting the counts of the previous and current fixed windows.
/// </summary>
public class SlidingWindowCounterRateLimiter : IRateLimiter
{
    private readonly long _limit;
    private readonly TimeSpan _windowSize;
    private readonly object _lock = new();

    private DateTime _currentWindowStart;
    private long _previousWindowCount;
    private long _currentWindowCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="SlidingWindowCounterRateLimiter"/> class.
    /// </summary>
    /// <param name="limit">Max number of requests per sliding window.</param>
    /// <param name="windowSize">The size of the sliding window.</param>
    public SlidingWindowCounterRateLimiter(long limit, TimeSpan windowSize)
    {
        _limit = limit;
        _windowSize = windowSize;
        DateTime now = DateTime.UtcNow;
        _currentWindowStart = AlignToWindow(now);
        _previousWindowCount = 0;
        _currentWindowCount = 0;
    }

    private DateTime AlignToWindow(DateTime time)
    {
        long ticks = time.Ticks;
        long windowTicks = _windowSize.Ticks;
        return new DateTime(ticks - (ticks % windowTicks), DateTimeKind.Utc);
    }

    /// <summary>
    /// Evaluates if the request is within the allowed limits of the sliding window.
    /// </summary>
    public bool AllowRequest()
    {
        lock (_lock)
        {
            DateTime now = DateTime.UtcNow;
            DateTime windowStart = AlignToWindow(now);

            // Shift windows if we have crossed a window boundary
            if (windowStart > _currentWindowStart)
            {
                long windowsPassed = (windowStart.Ticks - _currentWindowStart.Ticks) / _windowSize.Ticks;
                if (windowsPassed == 1)
                {
                    _previousWindowCount = _currentWindowCount;
                }
                else
                {
                    _previousWindowCount = 0;
                }
                _currentWindowCount = 0;
                _currentWindowStart = windowStart;
            }

            // Estimate requests in the sliding window
            double timeOffsetTicks = (now - _currentWindowStart).Ticks;
            double windowSizeTicks = _windowSize.Ticks;
            double previousWeight = (windowSizeTicks - timeOffsetTicks) / windowSizeTicks;

            double estimatedCount = (_previousWindowCount * previousWeight) + _currentWindowCount;

            if (estimatedCount < _limit)
            {
                _currentWindowCount++;
                return true;
            }
            return false;
        }
    }
}

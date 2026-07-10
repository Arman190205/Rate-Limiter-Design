using System;

namespace RateLimiter.Core;

/// <summary>
/// Predefined names of built-in rate limiting algorithms.
/// </summary>
public static class RateLimitAlgorithms
{
    public const string FixedWindow = "FixedWindow";
    public const string SlidingWindowCounter = "SlidingWindowCounter";
    public const string SlidingLog = "SlidingLog";
}

/// <summary>
/// Configuration parameters for a rate limiting policy.
/// </summary>
public class RateLimitConfig
{
    /// <summary>
    /// The maximum number of requests allowed within the window.
    /// </summary>
    public long Limit { get; }

    /// <summary>
    /// The duration of the rate limiting window.
    /// </summary>
    public TimeSpan WindowSize { get; }

    /// <summary>
    /// The rate limiting algorithm name (e.g., "FixedWindow", "SlidingWindowCounter").
    /// </summary>
    public string AlgorithmType { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RateLimitConfig"/> class.
    /// </summary>
    /// <param name="limit">The maximum number of allowed requests.</param>
    /// <param name="windowSize">The duration of the window.</param>
    /// <param name="algorithmType">The algorithm name.</param>
    public RateLimitConfig(long limit, TimeSpan windowSize, string algorithmType)
    {
        if (limit <= 0)
        {
            throw new ArgumentException("Limit must be greater than zero.", nameof(limit));
        }
        if (windowSize <= TimeSpan.Zero)
        {
            throw new ArgumentException("Window size must be greater than zero.", nameof(windowSize));
        }
        if (string.IsNullOrWhiteSpace(algorithmType))
        {
            throw new ArgumentException("Algorithm type cannot be null or empty.", nameof(algorithmType));
        }

        Limit = limit;
        WindowSize = windowSize;
        AlgorithmType = algorithmType;
    }
}

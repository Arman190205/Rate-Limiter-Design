using System;
using System.Collections.Concurrent;

namespace RateLimiter.Core;

/// <summary>
/// Default implementation of IRateLimiterFactory.
/// Supports built-in algorithms and runtime registration of custom pluggable algorithms.
/// </summary>
public class RateLimiterFactory : IRateLimiterFactory
{
    private readonly ConcurrentDictionary<string, Func<RateLimitConfig, IRateLimiter>> _creators = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="RateLimiterFactory"/> class and registers the default algorithms.
    /// </summary>
    public RateLimiterFactory()
    {
        // Register built-in algorithms
        RegisterAlgorithm(RateLimitAlgorithms.FixedWindow, 
            cfg => new FixedWindowRateLimiter(cfg.Limit, cfg.WindowSize));
            
        RegisterAlgorithm(RateLimitAlgorithms.SlidingWindowCounter, 
            cfg => new SlidingWindowCounterRateLimiter(cfg.Limit, cfg.WindowSize));
            
        RegisterAlgorithm(RateLimitAlgorithms.SlidingLog, 
            cfg => new SlidingLogRateLimiter(cfg.Limit, cfg.WindowSize));
    }

    /// <summary>
    /// Registers a custom rate limiting algorithm factory method.
    /// </summary>
    /// <param name="algorithmType">The name of the algorithm.</param>
    /// <param name="creator">The function that instantiates the rate limiter.</param>
    public void RegisterAlgorithm(string algorithmType, Func<RateLimitConfig, IRateLimiter> creator)
    {
        if (string.IsNullOrWhiteSpace(algorithmType))
        {
            throw new ArgumentException("Algorithm type cannot be null or empty.", nameof(algorithmType));
        }
        _creators[algorithmType] = creator ?? throw new ArgumentNullException(nameof(creator));
    }

    /// <summary>
    /// Creates a rate limiter instance based on the configuration.
    /// </summary>
    public IRateLimiter CreateRateLimiter(RateLimitConfig config)
    {
        if (config == null)
        {
            throw new ArgumentNullException(nameof(config));
        }

        if (_creators.TryGetValue(config.AlgorithmType, out var creator))
        {
            return creator(config);
        }

        throw new NotSupportedException($"The rate limiting algorithm '{config.AlgorithmType}' is not supported or registered.");
    }
}

namespace RateLimiter.Core;

/// <summary>
/// Defines a factory interface for creating rate limiter instances.
/// </summary>
public interface IRateLimiterFactory
{
    /// <summary>
    /// Creates a rate limiter instance based on the provided configuration.
    /// </summary>
    /// <param name="config">The rate limit configuration.</param>
    /// <returns>An instance of IRateLimiter.</returns>
    IRateLimiter CreateRateLimiter(RateLimitConfig config);
}

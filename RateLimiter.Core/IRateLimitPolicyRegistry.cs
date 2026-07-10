namespace RateLimiter.Core;

/// <summary>
/// Defines the contract for registering and resolving rate limit configurations.
/// </summary>
public interface IRateLimitPolicyRegistry
{
    /// <summary>
    /// Gets the rate limiting configuration for the given key.
    /// </summary>
    /// <param name="key">The key identifying the rate limit bucket (e.g. tenant, client, provider).</param>
    /// <returns>The RateLimitConfig, or null if no policy exists for this key.</returns>
    RateLimitConfig? GetPolicy(string key);

    /// <summary>
    /// Registers a rate limiting configuration for a key.
    /// </summary>
    /// <param name="key">The key identifying the rate limit bucket.</param>
    /// <param name="config">The rate limit configuration.</param>
    void RegisterPolicy(string key, RateLimitConfig config);
}

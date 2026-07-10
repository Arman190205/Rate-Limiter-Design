namespace RateLimiter.Core;

/// <summary>
/// The main rate limiting service exposed to the internal business logic.
/// </summary>
public interface IRateLimiterService
{
    /// <summary>
    /// Checks if the request under the specified key is allowed to call the external resource.
    /// If allowed, consumes a token/slot and returns true. Otherwise, returns false.
    /// </summary>
    /// <param name="key">The rate limiting key (e.g. per user, tenant, API key, provider).</param>
    /// <returns>True if the request is within limits; false if rate-limited.</returns>
    bool AllowRequest(string key);
}

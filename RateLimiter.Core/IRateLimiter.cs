namespace RateLimiter.Core;

/// <summary>
/// Defines the contract for an individual rate limiter instance.
/// </summary>
public interface IRateLimiter
{
    /// <summary>
    /// Checks if a request is allowed by the rate limiter.
    /// If allowed, consumes one request slot and returns true. Otherwise, returns false.
    /// </summary>
    /// <returns>True if the request is allowed; false otherwise.</returns>
    bool AllowRequest();
}

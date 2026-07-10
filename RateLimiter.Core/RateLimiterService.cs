using System;
using System.Collections.Concurrent;

namespace RateLimiter.Core;

/// <summary>
/// Thread-safe implementation of the IRateLimiterService that manages and executes
/// rate limiters for active keys.
/// </summary>
public class RateLimiterService : IRateLimiterService
{
    private readonly ConcurrentDictionary<string, IRateLimiter> _limiters = new(StringComparer.OrdinalIgnoreCase);
    private readonly IRateLimitPolicyRegistry _policyRegistry;
    private readonly IRateLimiterFactory _limiterFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="RateLimiterService"/> class.
    /// </summary>
    /// <param name="policyRegistry">The registry holding key policies.</param>
    /// <param name="limiterFactory">The factory that constructs rate limiters.</param>
    public RateLimiterService(IRateLimitPolicyRegistry policyRegistry, IRateLimiterFactory limiterFactory)
    {
        _policyRegistry = policyRegistry ?? throw new ArgumentNullException(nameof(policyRegistry));
        _limiterFactory = limiterFactory ?? throw new ArgumentNullException(nameof(limiterFactory));
    }

    /// <summary>
    /// Evaluates if the external call for the given key is allowed.
    /// If no policy is found for the key, it defaults to allowing the request.
    /// </summary>
    public bool AllowRequest(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Rate limiting key cannot be null or empty.", nameof(key));
        }

        var config = _policyRegistry.GetPolicy(key);
        if (config == null)
        {
            // If no rate limiting policy is registered, default to allowed.
            return true;
        }

        // Retrieve or instantiate the rate limiter for this key.
        // We use GetOrAdd to guarantee thread-safe creation.
        var limiter = _limiters.GetOrAdd(key, k => _limiterFactory.CreateRateLimiter(config));
        return limiter.AllowRequest();
    }

    /// <summary>
    /// Resets/removes the rate limiter for a specific key (useful if the policy changes).
    /// </summary>
    /// <param name="key">The rate limiting key to remove.</param>
    public void ResetLimiter(string key)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            _limiters.TryRemove(key, out _);
        }
    }
}

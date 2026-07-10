using System;
using System.Collections.Concurrent;

namespace RateLimiter.Core;

/// <summary>
/// A thread-safe, in-memory implementation of the IRateLimitPolicyRegistry.
/// </summary>
public class InMemoryRateLimitPolicyRegistry : IRateLimitPolicyRegistry
{
    private readonly ConcurrentDictionary<string, RateLimitConfig> _policies = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Retrieves the policy for the given key.
    /// </summary>
    public RateLimitConfig? GetPolicy(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        return _policies.TryGetValue(key, out var config) ? config : null;
    }

    /// <summary>
    /// Registers a policy for the given key. Overwrites if it already exists.
    /// </summary>
    public void RegisterPolicy(string key, RateLimitConfig config)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Key cannot be null or empty.", nameof(key));
        }

        _policies[key] = config ?? throw new ArgumentNullException(nameof(config));
    }
}

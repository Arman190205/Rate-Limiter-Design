using System;
using System.Threading;
using RateLimiter.Core;

namespace RateLimiter.Demo;

public class Program
{
    private static IRateLimiterService _rateLimiterService;
    private static InMemoryRateLimitPolicyRegistry _policyRegistry;
    private static RateLimiterFactory _limiterFactory;

    public static void Main(string[] args)
    {
        Console.WriteLine("==================================================================");
        Console.WriteLine("        PLUGGABLE RATE LIMITING SYSTEM DEMO RUNNER                ");
        Console.WriteLine("==================================================================");

        // 1. Setup the Rate Limiting infrastructure (Dependency Injection style)
        _policyRegistry = new InMemoryRateLimitPolicyRegistry();
        _limiterFactory = new RateLimiterFactory();
        _rateLimiterService = new RateLimiterService(_policyRegistry, _limiterFactory);

        // Define a client ID and a policy: 5 requests per 3 seconds
        string clientKey = "T1";
        TimeSpan windowSize = TimeSpan.FromSeconds(3);
        long limit = 5;

        Console.WriteLine($"\n--- STEP 1: Configuring FIXED WINDOW rate limiting for {clientKey} ---");
        Console.WriteLine($"Policy: Max {limit} external calls per {windowSize.TotalSeconds} seconds.");
        
        _policyRegistry.RegisterPolicy(clientKey, new RateLimitConfig(limit, windowSize, RateLimitAlgorithms.FixedWindow));

        // 2. Simulate client requests
        // Scenario A: Client calls API, but business logic decides no external resource is needed.
        // No rate limiting checks should occur.
        Console.WriteLine("\n[Scenario A]: Sending requests that DO NOT require external resource calls:");
        for (int i = 1; i <= 3; i++)
        {
            ProcessClientRequest(clientKey, requestId: i, requiresExternalCall: false);
        }

        // Scenario B: Client calls API, business logic decides external call IS needed.
        Console.WriteLine("\n[Scenario B]: Sending a burst of requests that DO require external calls (Fixed Window):");
        for (int i = 1; i <= 7; i++)
        {
            ProcessClientRequest(clientKey, requestId: i, requiresExternalCall: true);
            // Small sleep to space out requests slightly
            Thread.Sleep(100);
        }

        // Scenario C: Wait for window boundary transition, then try again.
        Console.WriteLine($"\n[Scenario C]: Sleeping for {windowSize.TotalSeconds + 0.5} seconds to cross the Fixed Window boundary...");
        Thread.Sleep(windowSize + TimeSpan.FromMilliseconds(500));

        Console.WriteLine("Sending requests in the new Fixed Window:");
        for (int i = 8; i <= 10; i++)
        {
            ProcessClientRequest(clientKey, requestId: i, requiresExternalCall: true);
        }

        // 3. Dynamic Algorithm Switch without modifying business logic
        Console.WriteLine($"\n--- STEP 2: Dynamically switching {clientKey} to SLIDING WINDOW COUNTER ---");
        Console.WriteLine("Updating configuration in policy registry and resetting cache...");

        // Simply update the registry and tell the service to reset the limiter cache for this client.
        // The business logic/service code remains entirely untouched!
        _policyRegistry.RegisterPolicy(clientKey, new RateLimitConfig(limit, windowSize, RateLimitAlgorithms.SlidingWindowCounter));
        ((RateLimiterService)_rateLimiterService).ResetLimiter(clientKey);

        Console.WriteLine("\n[Scenario D]: Sending requests under the new Sliding Window Counter algorithm:");
        for (int i = 11; i <= 17; i++)
        {
            ProcessClientRequest(clientKey, requestId: i, requiresExternalCall: true);
            Thread.Sleep(150); // spaced requests
        }

        // 4. Pluggable Algorithm Extensibility
        Console.WriteLine("\n--- STEP 3: Plugging in a completely new algorithm (Token Bucket) at runtime ---");
        Console.WriteLine("Registering 'TokenBucket' creator function with the factory...");

        // Register the new algorithm name and its instantiation factory method.
        _limiterFactory.RegisterAlgorithm("TokenBucket", cfg => new DummyTokenBucketLimiter(cfg.Limit, cfg.WindowSize));

        string customerT2 = "T2";
        Console.WriteLine($"Registering policy for new client '{customerT2}' using Token Bucket...");
        _policyRegistry.RegisterPolicy(customerT2, new RateLimitConfig(3, TimeSpan.FromSeconds(2), "TokenBucket"));

        Console.WriteLine($"\n[Scenario E]: Executing requests for {customerT2} (Token Bucket, 3 reqs per 2s limit):");
        for (int i = 1; i <= 5; i++)
        {
            ProcessClientRequest(customerT2, requestId: i, requiresExternalCall: true);
            Thread.Sleep(100);
        }

        Console.WriteLine("\n==================================================================");
        Console.WriteLine("        DEMO COMPLETED SUCCESSFULLY                               ");
        Console.WriteLine("==================================================================");
    }

    /// <summary>
    /// Simulates a single client API request entering the backend system.
    /// Shows the separation of business logic and the rate limiting point-of-call.
    /// </summary>
    private static void ProcessClientRequest(string clientId, int requestId, bool requiresExternalCall)
    {
        Console.Write($"[{DateTime.UtcNow:HH:mm:ss.fff}] [Req #{requestId} from {clientId}] ");

        // Step 1: Internal business logic runs first
        // (In a real system, this is database querying, calculation, parameter validation, etc.)
        
        if (!requiresExternalCall)
        {
            // Request processed without calling the paid external resource
            Console.WriteLine("-> Success: Processed internally (No external resource called).");
            return;
        }

        // Step 2: Rate limit check is performed ONLY at the point where we are about to call the external resource.
        bool allowed = _rateLimiterService.AllowRequest(clientId);

        if (allowed)
        {
            // Rate limiter allowed the call. Invoke the external resource.
            Console.WriteLine("-> Success: [Rate Limiter: ALLOWED] -> Calling paid external API...");
        }
        else
        {
            // Rate limiter blocked the call. Reject or handle gracefully.
            Console.WriteLine("-> Rejected: [Rate Limiter: DENIED] -> Blocked call to paid external API to save quota.");
        }
    }
}

/// <summary>
/// A dummy implementation of a Token Bucket rate limiter to demonstrate the pluggability of the system.
/// </summary>
public class DummyTokenBucketLimiter : IRateLimiter
{
    private readonly double _capacity;
    private readonly double _refillRatePerMs;
    private readonly object _lock = new();

    private double _tokens;
    private DateTime _lastRefillTime;

    public DummyTokenBucketLimiter(long limit, TimeSpan windowSize)
    {
        _capacity = limit;
        _tokens = limit;
        _refillRatePerMs = (double)limit / windowSize.TotalMilliseconds;
        _lastRefillTime = DateTime.UtcNow;
    }

    public bool AllowRequest()
    {
        lock (_lock)
        {
            Refill();

            if (_tokens >= 1.0)
            {
                _tokens -= 1.0;
                return true;
            }
            return false;
        }
    }

    private void Refill()
    {
        DateTime now = DateTime.UtcNow;
        double elapsedMs = (now - _lastRefillTime).TotalMilliseconds;
        _lastRefillTime = now;

        double refilled = elapsedMs * _refillRatePerMs;
        _tokens = Math.Min(_capacity, _tokens + refilled);
    }
}

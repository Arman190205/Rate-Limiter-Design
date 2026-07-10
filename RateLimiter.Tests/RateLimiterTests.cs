using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using RateLimiter.Core;

namespace RateLimiter.Tests;

public class RateLimiterTests
{
    [Fact]
    public void FixedWindowRateLimiter_ShouldEnforceLimit()
    {
        // Arrange
        var limit = 3;
        var window = TimeSpan.FromSeconds(1);
        var limiter = new FixedWindowRateLimiter(limit, window);

        // Act & Assert
        // First 3 requests should be allowed
        Assert.True(limiter.AllowRequest());
        Assert.True(limiter.AllowRequest());
        Assert.True(limiter.AllowRequest());

        // 4th request should be denied
        Assert.False(limiter.AllowRequest());
    }

    [Fact]
    public void FixedWindowRateLimiter_ShouldResetAfterWindowCloses()
    {
        // Arrange
        var limit = 2;
        var window = TimeSpan.FromMilliseconds(500);
        var limiter = new FixedWindowRateLimiter(limit, window);

        // Act
        Assert.True(limiter.AllowRequest());
        Assert.True(limiter.AllowRequest());
        Assert.False(limiter.AllowRequest()); // Blocked

        // Wait for window to reset
        Thread.Sleep(TimeSpan.FromMilliseconds(600));

        // Assert - should be allowed again
        Assert.True(limiter.AllowRequest());
    }

    [Fact]
    public void SlidingLogRateLimiter_ShouldEnforceLimitAndSlidingBehavior()
    {
        // Arrange
        var limit = 2;
        var window = TimeSpan.FromMilliseconds(500);
        var limiter = new SlidingLogRateLimiter(limit, window);

        // Act
        Assert.True(limiter.AllowRequest()); // Request 1 at t=0
        Thread.Sleep(200);
        Assert.True(limiter.AllowRequest()); // Request 2 at t=200ms
        Assert.False(limiter.AllowRequest()); // Request 3 at t=200ms (Blocked)

        // Wait 350ms (total 550ms since first, so Request 1 falls out of sliding window)
        Thread.Sleep(350);

        // Request 1 is out of window, but Request 2 (t=200ms) is still within window (cutoff is now t=550ms - 500ms = 50ms)
        // So we can make exactly 1 more request.
        Assert.True(limiter.AllowRequest()); // Allowed
        Assert.False(limiter.AllowRequest()); // Blocked (since Request 2 at 200ms and Request 3 at 550ms are in window)
    }

    [Fact]
    public void SlidingWindowCounter_ShouldEnforceLimit()
    {
        // Arrange
        var limit = 5;
        var window = TimeSpan.FromSeconds(1);
        var limiter = new SlidingWindowCounterRateLimiter(limit, window);

        // Act & Assert
        for (int i = 0; i < limit; i++)
        {
            Assert.True(limiter.AllowRequest());
        }
        Assert.False(limiter.AllowRequest()); // 6th should be blocked
    }

    [Fact]
    public void RateLimiterService_ShouldDefaultToAllow_WhenNoPolicyRegistered()
    {
        // Arrange
        var registry = new InMemoryRateLimitPolicyRegistry();
        var factory = new RateLimiterFactory();
        var service = new RateLimiterService(registry, factory);

        // Act & Assert
        Assert.True(service.AllowRequest("NonExistentKey"));
    }

    [Fact]
    public async Task RateLimiters_ShouldBeThreadSafe_UnderConcurrency()
    {
        // Arrange
        var limit = 100;
        var window = TimeSpan.FromSeconds(5);
        var fixedLimiter = new FixedWindowRateLimiter(limit, window);
        var slidingLimiter = new SlidingWindowCounterRateLimiter(limit, window);
        var logLimiter = new SlidingLogRateLimiter(limit, window);

        // Test concurrent requests for all three algorithms
        await TestConcurrency(fixedLimiter, limit);
        await TestConcurrency(slidingLimiter, limit);
        await TestConcurrency(logLimiter, limit);
    }

    private async Task TestConcurrency(IRateLimiter limiter, int limit)
    {
        var tasks = new List<Task<bool>>();
        var totalAttempts = limit * 3; // attempt way more than limit

        // Act: Start many tasks concurrently
        for (int i = 0; i < totalAttempts; i++)
        {
            tasks.Add(Task.Run(() => limiter.AllowRequest()));
        }

        var results = await Task.WhenAll(tasks);

        // Assert: The number of successes must be exactly equal to the limit
        int successCount = 0;
        foreach (var success in results)
        {
            if (success) successCount++;
        }

        Assert.Equal(limit, successCount);
    }

    [Fact]
    public void System_ShouldAllowPluggingInCustomAlgorithm()
    {
        // Arrange
        var registry = new InMemoryRateLimitPolicyRegistry();
        var factory = new RateLimiterFactory();
        var service = new RateLimiterService(registry, factory);

        // Define a custom algorithm class inside the test
        factory.RegisterAlgorithm("CustomAlgorithm", cfg => new CustomMockRateLimiter());

        // Register policy using custom algorithm
        var key = "CustomUser";
        registry.RegisterPolicy(key, new RateLimitConfig(10, TimeSpan.FromMinutes(1), "CustomAlgorithm"));

        // Act & Assert
        // Our custom mock returns alternating true/false
        Assert.True(service.AllowRequest(key));
        Assert.False(service.AllowRequest(key));
        Assert.True(service.AllowRequest(key));
        Assert.False(service.AllowRequest(key));
    }

    private class CustomMockRateLimiter : IRateLimiter
    {
        private int _counter = 0;

        public bool AllowRequest()
        {
            return _counter++ % 2 == 0;
        }
    }
}

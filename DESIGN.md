# System Architecture & UML Design

This document details the architectural design and structural patterns used to implement the pluggable Rate Limiting system.

---

## 📐 UML Class Diagram

This diagram shows the relationships, interfaces, and concrete classes in the system. The design conforms to **SOLID** principles, utilizing **Strategy** (for pluggable algorithms), **Factory** (for instantiation decoupling), and **Dependency Inversion** patterns.

```mermaid
classDiagram
    direction TB

    class IRateLimiter {
        <<interface>>
        +AllowRequest() bool
    }

    class FixedWindowRateLimiter {
        -long _limit
        -TimeSpan _windowSize
        -object _lock
        -long _currentWindowId
        -long _count
        +AllowRequest() bool
        -GetWindowId(DateTime) long
    }

    class SlidingWindowCounterRateLimiter {
        -long _limit
        -TimeSpan _windowSize
        -object _lock
        -DateTime _currentWindowStart
        -long _previousWindowCount
        -long _currentWindowCount
        +AllowRequest() bool
        -AlignToWindow(DateTime) DateTime
    }

    class SlidingLogRateLimiter {
        -long _limit
        -TimeSpan _windowSize
        -List~DateTime~ _timestamps
        -object _lock
        +AllowRequest() bool
    }

    class IRateLimiterFactory {
        <<interface>>
        +CreateRateLimiter(RateLimitConfig config) IRateLimiter
    }

    class RateLimiterFactory {
        -ConcurrentDictionary~string, Func~RateLimitConfig, IRateLimiter~~ _creators
        +RegisterAlgorithm(string algorithmType, Func~RateLimitConfig, IRateLimiter~ creator) void
        +CreateRateLimiter(RateLimitConfig config) IRateLimiter
    }

    class IRateLimitPolicyRegistry {
        <<interface>>
        +GetPolicy(string key) RateLimitConfig?
        +RegisterPolicy(string key, RateLimitConfig config) void
    }

    class InMemoryRateLimitPolicyRegistry {
        -ConcurrentDictionary~string, RateLimitConfig~ _policies
        +GetPolicy(string key) RateLimitConfig?
        +RegisterPolicy(string key, RateLimitConfig config) void
    }

    class IRateLimiterService {
        <<interface>>
        +AllowRequest(string key) bool
    }

    class RateLimiterService {
        -ConcurrentDictionary~string, IRateLimiter~ _limiters
        -IRateLimitPolicyRegistry _policyRegistry
        -IRateLimiterFactory _limiterFactory
        +AllowRequest(string key) bool
        +ResetLimiter(string key) void
    }

    class RateLimitConfig {
        +long Limit
        +TimeSpan WindowSize
        +string AlgorithmType
    }

    %% Interfaces implementations
    IRateLimiter <|.. FixedWindowRateLimiter
    IRateLimiter <|.. SlidingWindowCounterRateLimiter
    IRateLimiter <|.. SlidingLogRateLimiter
    IRateLimiterFactory <|.. RateLimiterFactory
    IRateLimitPolicyRegistry <|.. InMemoryRateLimitPolicyRegistry
    IRateLimiterService <|.. RateLimiterService

    %% Relations
    RateLimiterService --> IRateLimitPolicyRegistry : resolves policy
    RateLimiterService --> IRateLimiterFactory : instantiates limiters
    RateLimiterService --> IRateLimiter : caches & delegates to
    InMemoryRateLimitPolicyRegistry --> RateLimitConfig : stores
    RateLimiterFactory ..> IRateLimiter : creates
    RateLimiterFactory ..> RateLimitConfig : configures with
```

---

## 🔄 Interaction / Sequence Diagram

The following sequence diagram outlines a request lifecycle:
1. Client calls an API on our internal service.
2. The internal service executes business logic.
3. If an external paid resource call is needed, the service consults the `RateLimiterService`.
4. The limiter service checks if an active limiter instance is cached for the key, creates it via the factory if not, and evaluates the rate limit.

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant IS as Internal Service
    participant RLS as RateLimiterService
    participant Reg as InMemoryRateLimitPolicyRegistry
    participant Fact as RateLimiterFactory
    participant Lim as IRateLimiter (Concrete Algorithm)
    participant Ext as Paid External Resource

    Client->>IS: API Request
    Note over IS: Run Business Logic
    
    alt External Resource NOT Required
        IS-->>Client: Success Response (Processed Internally)
    else External Resource Required
        IS->>RLS: AllowRequest(key)
        
        RLS->>Reg: GetPolicy(key)
        Reg-->>RLS: RateLimitConfig (e.g. FixedWindow, 5/min)
        
        alt Limiter NOT cached for key
            RLS->>Fact: CreateRateLimiter(config)
            Fact->>Lim: new ConcreteRateLimiter(...)
            Lim-->>Fact: instance
            Fact-->>RLS: instance (cached)
        end
        
        RLS->>Lim: AllowRequest()
        Lim-->>RLS: bool (Allowed or Denied)
        
        alt Rate Limit Allowed
            RLS-->>IS: true
            IS->>Ext: Invoke Paid API Call
            Ext-->>IS: Response Data
            IS-->>Client: Success Response (with external data)
        else Rate Limit Denied
            RLS-->>IS: false
            IS-->>Client: 429 Too Many Requests (or Graceful Recovery)
        end
    end
```

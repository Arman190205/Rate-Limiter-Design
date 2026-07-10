# Pluggable Rate Limiting System for External Resource Usage

This repository contains a complete, thread-safe, and highly extensible Rate Limiting System designed in C# (.NET 8). It throtles calls to paid external resources from internal services rather than client-facing APIs, adhering to the requirements.

---

## 🏛️ Project Architecture

The solution consists of three main projects:
1. **`RateLimiter.Core`**: Class library implementing the core interfaces, registry, factory, and rate limiting algorithms:
   - **Fixed Window Counter**
   - **Sliding Window Counter** (approximates the sliding window using a low-overhead, memory-efficient estimation formula)
   - **Sliding Log** (tracks exact timestamps of requests for high-precision rate limiting)
2. **`RateLimiter.Demo`**: A console application simulating client API requests, dynamic algorithm switching, and registering custom algorithms at runtime.
3. **`RateLimiter.Tests`**: A suite of xUnit tests verifying each algorithm's correctness, sliding behavior, thread safety (via concurrency tests), and extensibility.

---

## 🚦 How to Run the Project

Since the .NET 8 SDK is installed on your system, you can use standard CLI commands. Open a terminal in the root directory:

### 1. Run Automated Unit Tests
To run the full suite of unit tests verifying correctness, thread-safety, and extensibility:
```powershell
dotnet test
```

### 2. Run the Demo Simulation
To execute the console demo showcasing request lifecycles, dynamic switches, and registering a custom Token Bucket algorithm:
```powershell
dotnet run --project RateLimiter.Demo
```

---

## 📐 SOLID Design & Extensibility

- **Strategy Pattern / Liskov Substitution**: All rate limiter algorithms implement the `IRateLimiter` interface. They can be dynamically switched without changes to client code.
- **Open-Closed Principle (OCP)**: The system supports plugging in any future algorithm (like Token Bucket, Leaky Bucket, Sliding Log) at runtime by registering a creation handler inside the `RateLimiterFactory`:
  ```csharp
  // Registering a custom algorithm at runtime:
  factory.RegisterAlgorithm("CustomAlgoName", cfg => new CustomRateLimiter(cfg.Limit, cfg.WindowSize));
  ```
- **Thread Safety**: 
  - `ConcurrentDictionary` is utilized inside `RateLimiterService` and `InMemoryRateLimitPolicyRegistry` to support high-performance lookup and thread-safe dynamic allocation.
  - Per-key lock isolation minimizes thread-blocking contention across different client keys.

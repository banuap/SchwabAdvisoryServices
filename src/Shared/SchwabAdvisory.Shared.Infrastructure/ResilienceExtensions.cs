using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Extensions.Http;
using System.Collections.Concurrent;

namespace SchwabAdvisory.Shared.Infrastructure.Resilience;

// Chaos injection handler that works at the HTTP transport level
public class ChaosInjectionHandler : DelegatingHandler
{
    private readonly ILogger<ChaosInjectionHandler> _logger;
    private static readonly Random _random = new();
    
    // Static configuration for chaos - can be controlled externally
    public static bool IsEnabled { get; set; } = false;
    public static string ExperimentType { get; set; } = "none";
    public static double FaultRate { get; set; } = 0.3; // 30% fault injection rate
    public static double LatencyRate { get; set; } = 0.2; // 20% latency injection rate

    public ChaosInjectionHandler(ILogger<ChaosInjectionHandler> logger)
    {
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, 
        CancellationToken cancellationToken)
    {
        // Only inject chaos if enabled
        if (!IsEnabled)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        // Inject chaos based on experiment type
        switch (ExperimentType.ToLower())
        {
            case "fault":
                await InjectFaultChaos(request);
                break;
            case "latency":
                await InjectLatencyChaos(request);
                break;
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private async Task InjectFaultChaos(HttpRequestMessage request)
    {
        if (_random.NextDouble() < FaultRate)
        {
            var eventInfo = new ResilienceEvent
            {
                Type = "Chaos",
                Message = $"Injecting HTTP fault for {request.RequestUri}",
                Timestamp = DateTime.UtcNow,
                Details = new { requestUri = request.RequestUri?.ToString(), type = "fault" }
            };
            
            ResilienceExtensions.ResilienceEvents.Enqueue(eventInfo);
            _logger.LogWarning("[Chaos] Injecting HTTP fault for {RequestUri}", request.RequestUri);
            
            // Throw exception that Polly will catch and retry
            throw new HttpRequestException("Chaos-injected network failure");
        }
    }

    private async Task InjectLatencyChaos(HttpRequestMessage request)
    {
        if (_random.NextDouble() < LatencyRate)
        {
            // Inject delays that will trigger timeout policies
            var delay = _random.Next(12000, 20000); // 12-20 seconds (timeout policy is 10s)
            
            var eventInfo = new ResilienceEvent
            {
                Type = "Chaos",
                Message = $"Injecting {delay}ms latency for {request.RequestUri}",
                Timestamp = DateTime.UtcNow,
                Details = new { requestUri = request.RequestUri?.ToString(), delayMs = delay, type = "latency" }
            };
            
            ResilienceExtensions.ResilienceEvents.Enqueue(eventInfo);
            _logger.LogWarning("[Chaos] Injecting {Delay}ms latency for {RequestUri}", delay, request.RequestUri);
            
            await Task.Delay(delay);
        }
    }
}

public static class ResilienceExtensions
{
    // Store resilience events that can be accessed by controllers
    public static readonly ConcurrentQueue<ResilienceEvent> ResilienceEvents = new();
    
    // Add a static logger that can be used from static methods
    private static ILogger? _logger;

    public static IServiceCollection AddResilienceServices(this IServiceCollection services, bool enableChaos = false)
    {
        // Add logging services if not already added
        services.AddLogging();

        // Register the chaos injection handler
        services.AddTransient<ChaosInjectionHandler>();

        // HTTP Client with Polly resilience policies for Account Service
        services.AddHttpClient("AccountService", client =>
        {
            client.BaseAddress = new Uri("http://accountservice:9090");
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy())
        .AddPolicyHandler(GetTimeoutPolicy())
        .AddHttpMessageHandler<ChaosInjectionHandler>(); // Add chaos handler AFTER Polly policies

        // HTTP Client with Polly resilience policies for Portfolio Service
        services.AddHttpClient("PortfolioService", client =>
        {
            client.BaseAddress = new Uri("http://portfolioservice:9091");
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy())
        .AddPolicyHandler(GetTimeoutPolicy())
        .AddHttpMessageHandler<ChaosInjectionHandler>(); // Add chaos handler AFTER Polly policies

        return services;
    }

    // Method to set the logger from the service provider
    public static void SetLogger(ILogger logger)
    {
        _logger = logger;
    }

    // Method to enable/disable chaos engineering
    public static void ConfigureChaos(bool enabled, string experimentType = "none", double faultRate = 0.3, double latencyRate = 0.2)
    {
        ChaosInjectionHandler.IsEnabled = enabled;
        ChaosInjectionHandler.ExperimentType = experimentType;
        ChaosInjectionHandler.FaultRate = faultRate;
        ChaosInjectionHandler.LatencyRate = latencyRate;
        
        var eventInfo = new ResilienceEvent
        {
            Type = "Chaos",
            Message = $"Chaos engineering {(enabled ? "enabled" : "disabled")} - Type: {experimentType}",
            Timestamp = DateTime.UtcNow,
            Details = new { enabled, experimentType, faultRate, latencyRate }
        };
        
        ResilienceEvents.Enqueue(eventInfo);
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError() // Handles HttpRequestException, TaskCanceledException, and HTTP 5xx/408 responses
            .Or<HttpRequestException>() // Specifically handle HttpRequestException from chaos
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt =>
                    TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)), // Exponential backoff: 2, 4, 8 seconds
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    var eventInfo = new ResilienceEvent
                    {
                        Type = "Retry",
                        Message = $"Retry attempt {retryCount} after {timespan.TotalSeconds}s delay",
                        Timestamp = DateTime.UtcNow,
                        Details = new { retryCount, delaySeconds = timespan.TotalSeconds, exception = outcome.Exception?.Message }
                    };
                    
                    ResilienceEvents.Enqueue(eventInfo);
                    
                    // Keep only last 100 events
                    while (ResilienceEvents.Count > 100)
                    {
                        ResilienceEvents.TryDequeue(out _);
                    }
                    
                    // Enhanced logging - log to console immediately for visibility
                    var logMessage = $"🔄 [Polly Retry] Attempt {retryCount} after {timespan.TotalSeconds}s delay - Exception: {outcome.Exception?.Message}";
                    Console.WriteLine(logMessage);
                    Console.Out.Flush(); // Ensure immediate output
                    
                    // Also log via structured logging
                    _logger?.LogWarning("Polly Retry: Attempt {RetryCount} after {DelaySeconds}s - {Exception}", 
                        retryCount, timespan.TotalSeconds, outcome.Exception?.Message);
                });
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<HttpRequestException>() // Specifically handle HttpRequestException from chaos
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (exception, duration) =>
                {
                    var eventInfo = new ResilienceEvent
                    {
                        Type = "CircuitBreaker",
                        Message = $"Circuit breaker opened for {duration.TotalSeconds} seconds",
                        Timestamp = DateTime.UtcNow,
                        Details = new { durationSeconds = duration.TotalSeconds, exception = exception.Exception?.Message }
                    };
                    
                    ResilienceEvents.Enqueue(eventInfo);
                    
                    while (ResilienceEvents.Count > 100)
                    {
                        ResilienceEvents.TryDequeue(out _);
                    }
                    
                    var logMessage = $"🚨 [Polly Circuit Breaker] OPENED for {duration.TotalSeconds} seconds - Exception: {exception.Exception?.Message}";
                    Console.WriteLine(logMessage);
                    Console.Out.Flush();
                    _logger?.LogError("Polly Circuit Breaker opened for {DurationSeconds}s - {Exception}", 
                        duration.TotalSeconds, exception.Exception?.Message);
                },
                onReset: () =>
                {
                    var eventInfo = new ResilienceEvent
                    {
                        Type = "CircuitBreaker",
                        Message = "Circuit breaker reset - requests will flow again",
                        Timestamp = DateTime.UtcNow,
                        Details = new { action = "reset" }
                    };
                    
                    ResilienceEvents.Enqueue(eventInfo);
                    
                    while (ResilienceEvents.Count > 100)
                    {
                        ResilienceEvents.TryDequeue(out _);
                    }
                    
                    var logMessage = "✅ [Polly Circuit Breaker] RESET - requests will flow again";
                    Console.WriteLine(logMessage);
                    Console.Out.Flush();
                    _logger?.LogInformation("Polly Circuit Breaker reset - requests will flow again");
                });
    }

    private static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy()
    {
        return Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10), (context, timespan, task) =>
        {
            var eventInfo = new ResilienceEvent
            {
                Type = "Timeout",
                Message = $"Request timed out after {timespan.TotalSeconds} seconds",
                Timestamp = DateTime.UtcNow,
                Details = new { timeoutSeconds = timespan.TotalSeconds }
            };
            
            ResilienceEvents.Enqueue(eventInfo);
            
            while (ResilienceEvents.Count > 100)
            {
                ResilienceEvents.TryDequeue(out _);
            }
            
            var logMessage = $"[Polly Timeout] Request timed out after {timespan.TotalSeconds} seconds";
            Console.WriteLine(logMessage);
            _logger?.LogWarning(logMessage);
            
            return Task.CompletedTask;
        });
    }

    // Simulated chaos engineering for demonstration
    public static async Task SimulateChaosAsync()
    {
        var random = new Random();
        
        // 10% chance of latency injection
        if (random.NextDouble() < 0.1)
        {
            var delay = TimeSpan.FromMilliseconds(random.Next(1000, 3000));
            var eventInfo = new ResilienceEvent
            {
                Type = "Chaos",
                Message = $"Injecting {delay.TotalMilliseconds}ms latency",
                Timestamp = DateTime.UtcNow,
                Details = new { delayMs = delay.TotalMilliseconds, type = "latency" }
            };
            
            ResilienceEvents.Enqueue(eventInfo);
            Console.WriteLine($"[Simulated Chaos] Injecting {delay.TotalMilliseconds}ms latency");
            await Task.Delay(delay);
        }
        
        // 5% chance of fault injection
        if (random.NextDouble() < 0.05)
        {
            var eventInfo = new ResilienceEvent
            {
                Type = "Chaos",
                Message = "Injecting fault",
                Timestamp = DateTime.UtcNow,
                Details = new { type = "fault" }
            };
            
            ResilienceEvents.Enqueue(eventInfo);
            Console.WriteLine("[Simulated Chaos] Injecting fault");
            throw new HttpRequestException("Simulated chaos fault");
        }
    }
}

// Model to capture resilience events
public class ResilienceEvent
{
    public string Type { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime Timestamp { get; set; }
    public object? Details { get; set; }
}
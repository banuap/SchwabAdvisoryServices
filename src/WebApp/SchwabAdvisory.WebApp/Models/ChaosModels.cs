namespace SchwabAdvisory.WebApp.Models;

public class ChaosDashboardViewModel
{
    public ChaosSettings ChaosSettings { get; set; } = new();
    public List<ExperimentResult> RecentExperiments { get; set; } = new();
    public ChaosMetrics CurrentMetrics { get; set; } = new();
}

public class ChaosSettings
{
    public bool LatencyEnabled { get; set; }
    public int LatencyPercentage { get; set; }
    public int LatencyMinMs { get; set; }
    public int LatencyMaxMs { get; set; }
    public bool FaultEnabled { get; set; }
    public int FaultPercentage { get; set; }
    public bool TimeoutEnabled { get; set; }
    public int TimeoutMs { get; set; }
    public bool CircuitBreakerEnabled { get; set; }
    public bool RetryEnabled { get; set; }
    public int RetryCount { get; set; }
}

public class ExperimentConfig
{
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TargetService { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public int DurationSeconds { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
}

public class ExperimentRequest
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // latency, fault, circuit-breaker, load-test, service-down
    public string TargetService { get; set; } = string.Empty; // AccountService, PortfolioService
    public string Endpoint { get; set; } = string.Empty;
    public int RequestCount { get; set; } = 10;
    public int DurationSeconds { get; set; } = 30;
    public Dictionary<string, object> Parameters { get; set; } = new();
}

public class ExperimentResult
{
    public string ExperimentId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Add missing Type property
    public string Status { get; set; } = string.Empty; // Running, Completed, Failed
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration => EndTime != default ? EndTime - StartTime : DateTime.UtcNow - StartTime;
    public string? ErrorMessage { get; set; }
    
    // Results
    public List<RequestResult> RequestResults { get; set; } = new();
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public double AverageResponseTime { get; set; }
    public double Throughput { get; set; }
    public int MinResponseTime { get; set; }
    public int MaxResponseTime { get; set; }
    
    // Explicitly exposed properties for JSON serialization
    public double SuccessRate => RequestResults.Any() ? (double)SuccessCount / RequestResults.Count * 100 : 0;
    public double FailureRate => RequestResults.Any() ? (double)FailureCount / RequestResults.Count * 100 : 0;
}

public class RequestResult
{
    public string RequestId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public int ResponseTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public bool WasRetried { get; set; }
    public int RetryCount { get; set; }
    public bool CircuitBreakerTriggered { get; set; }
}

public class ChaosMetrics
{
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    
    // Service Health
    public string AccountServiceStatus { get; set; } = "Unknown";
    public string PortfolioServiceStatus { get; set; } = "Unknown";
    public int AccountServiceResponseTime { get; set; }
    public int PortfolioServiceResponseTime { get; set; }
    
    // Overall Stats
    public int TotalRequests { get; set; }
    public int SuccessfulRequests { get; set; }
    public int FailedRequests { get; set; }
    public double AverageResponseTime { get; set; }
    
    // Polly Stats
    public int RetryAttempts { get; set; }
    public int CircuitBreakerTrips { get; set; }
    public int TimeoutOccurrences { get; set; }
    
    // Chaos Stats
    public int LatencyInjections { get; set; }
    public int FaultInjections { get; set; }
}

public class ServiceMetrics
{
    public string ServiceName { get; set; } = string.Empty;
    public string Status { get; set; } = "Unknown";
    public int ResponseTime { get; set; }
    public DateTime LastCheck { get; set; }
    public List<int> ResponseTimeHistory { get; set; } = new();
    public int RequestCount { get; set; }
    public int ErrorCount { get; set; }
    public double ErrorRate => RequestCount > 0 ? (double)ErrorCount / RequestCount * 100 : 0;
}
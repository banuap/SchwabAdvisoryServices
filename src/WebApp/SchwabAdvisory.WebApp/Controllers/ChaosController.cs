using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using SchwabAdvisory.WebApp.Models;
using SchwabAdvisory.Shared.Infrastructure.Resilience;
using SchwabAdvisory.Shared.Infrastructure.Data;
using SchwabAdvisory.Shared.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace SchwabAdvisory.WebApp.Controllers;

[Route("[controller]")]
public class ChaosController : Controller
{
    private static readonly ConcurrentDictionary<string, ExperimentState> _experiments = new();
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ChaosController> _logger;
    private readonly SchwabAdvisoryDbContext _dbContext;

    public ChaosController(IHttpClientFactory httpClientFactory, ILogger<ChaosController> logger, SchwabAdvisoryDbContext dbContext)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _dbContext = dbContext;
    }

    [HttpGet("Dashboard")]
    public IActionResult Dashboard()
    {
        return View();
    }

    [HttpPost("StartExperiment")]
    public async Task<IActionResult> StartExperiment([FromBody] StartExperimentRequest request)
    {
        try
        {
            _logger.LogInformation("Received start experiment request: {ExperimentType}", request?.ExperimentType);
            
            if (request == null || string.IsNullOrEmpty(request.ExperimentType))
            {
                return BadRequest("Invalid experiment request");
            }

            var experimentId = Guid.NewGuid().ToString("N")[..8];
            var experiment = new ExperimentState
            {
                Id = experimentId,
                Type = request.ExperimentType,
                Status = "running",
                StartTime = DateTime.UtcNow,
                RequestCount = 0,
                SuccessCount = 0,
                FailureCount = 0,
                TotalResponseTime = 0
            };

            _experiments[experimentId] = experiment;
            _logger.LogInformation("Started experiment {ExperimentId} of type {Type}", experimentId, request.ExperimentType);

            // Enable chaos injection at the HTTP transport level
            ResilienceExtensions.ConfigureChaos(
                enabled: true,
                experimentType: request.ExperimentType,
                faultRate: 0.4,  // 40% fault rate for more visible effects
                latencyRate: 0.3 // 30% latency rate
            );

            // Start the experiment in the background
            _ = Task.Run(() => RunExperiment(experiment));

            return Ok(new { experimentId, status = "started" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting experiment");
            return BadRequest($"Failed to start experiment: {ex.Message}");
        }
    }

    [HttpPost("StopExperiment/{experimentId}")]
    public IActionResult StopExperiment(string experimentId)
    {
        try
        {
            if (_experiments.TryGetValue(experimentId, out var experiment))
            {
                experiment.Status = "stopped";
                
                // Disable chaos injection
                ResilienceExtensions.ConfigureChaos(enabled: false);
                
                _logger.LogInformation("Stopped experiment {ExperimentId}", experimentId);
                return Ok(new { experimentId, status = "stopped" });
            }
            
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping experiment {ExperimentId}", experimentId);
            return BadRequest($"Failed to stop experiment: {ex.Message}");
        }
    }

    [HttpGet("status/{experimentId}")]
    public IActionResult GetStatus(string experimentId)
    {
        _logger.LogInformation("Getting status for experiment: {ExperimentId}", experimentId);
        
        if (!_experiments.TryGetValue(experimentId, out var experiment))
        {
            _logger.LogWarning("Experiment {ExperimentId} not found", experimentId);
            return NotFound();
        }

        var result = new
        {
            id = experiment.Id,
            status = experiment.Status,
            type = experiment.Type,
            requestCount = experiment.RequestCount,
            successCount = experiment.SuccessCount,
            failureCount = experiment.FailureCount,
            successRate = experiment.RequestCount > 0 ? (double)experiment.SuccessCount / experiment.RequestCount * 100 : 0,
            avgResponseTime = experiment.RequestCount > 0 ? experiment.TotalResponseTime / experiment.RequestCount : 0,
            duration = (DateTime.UtcNow - experiment.StartTime).TotalSeconds
        };

        return Ok(result);
    }

    [HttpGet("health")]
    public async Task<IActionResult> GetHealthStatus()
    {
        _logger.LogInformation("Checking service health");
        
        var health = new
        {
            accountService = await CheckServiceHealth("AccountService", "/api/accounts"),
            portfolioService = await CheckServiceHealth("PortfolioService", "/api/portfolios"),
            timestamp = DateTime.UtcNow
        };

        return Ok(health);
    }

    [HttpGet("resilience-events")]
    public IActionResult GetResilienceEvents()
    {
        var events = ResilienceExtensions.ResilienceEvents
            .OrderByDescending(e => e.Timestamp)
            .Take(50)
            .ToArray();
        
        return Ok(events);
    }

    [HttpPost("test-resilience")]
    public async Task<IActionResult> TestResilience()
    {
        try
        {
            _logger.LogInformation("Starting resilience test - this will trigger Polly policies");
            
            // Enable fault injection for the test
            ResilienceExtensions.ConfigureChaos(
                enabled: true,
                experimentType: "fault",
                faultRate: 0.8, // High fault rate to ensure Polly is triggered
                latencyRate: 0.0
            );

            var accountClient = _httpClientFactory.CreateClient("AccountService");
            var portfolioClient = _httpClientFactory.CreateClient("PortfolioService");

            // Make multiple requests that will trigger retries and potentially circuit breaker
            var tasks = new List<Task>();
            
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(TestRequest(accountClient, "/api/accounts", $"Account-{i}"));
                tasks.Add(TestRequest(portfolioClient, "/api/portfolios", $"Portfolio-{i}"));
                
                // Small delay between requests
                await Task.Delay(200);
            }

            await Task.WhenAll(tasks);

            // Disable chaos after test
            ResilienceExtensions.ConfigureChaos(enabled: false);

            return Ok(new { message = "Resilience test completed - check resilience events and logs" });
        }
        catch (Exception ex)
        {
            ResilienceExtensions.ConfigureChaos(enabled: false);
            return BadRequest($"Test failed: {ex.Message}");
        }
    }

    private async Task TestRequest(HttpClient client, string endpoint, string requestId)
    {
        try
        {
            _logger.LogInformation("[Test] Making request {RequestId} to {Endpoint}", requestId, endpoint);
            var response = await client.GetAsync(endpoint);
            _logger.LogInformation("[Test] Request {RequestId} succeeded: {StatusCode}", requestId, response.StatusCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("[Test] Request {RequestId} failed: {Message}", requestId, ex.Message);
        }
    }

    private async Task<object> CheckServiceHealth(string clientName, string endpoint)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(clientName);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var response = await client.GetAsync(endpoint);
            stopwatch.Stop();

            return new
            {
                status = response.IsSuccessStatusCode ? "healthy" : "unhealthy",
                responseTime = stopwatch.ElapsedMilliseconds,
                statusCode = (int)response.StatusCode
            };
        }
        catch (Exception ex)
        {
            return new
            {
                status = "error",
                responseTime = 0,
                error = ex.Message
            };
        }
    }

    private async Task RunExperiment(ExperimentState experiment)
    {
        try
        {
            var totalRequests = 20;
            var requestTasks = new List<Task>();

            for (int i = 0; i < totalRequests; i++)
            {
                // Alternate between services
                if (i % 2 == 0)
                {
                    requestTasks.Add(MakeExperimentRequest(experiment, "AccountService", "/api/accounts", i));
                }
                else
                {
                    requestTasks.Add(MakeExperimentRequest(experiment, "PortfolioService", "/api/portfolios", i));
                }
                
                // Small delay between requests
                await Task.Delay(1000);
            }

            await Task.WhenAll(requestTasks);
            
            // Save experiment to database when completed
            var experimentHistory = new ExperimentHistory
            {
                ExperimentId = experiment.Id,
                Type = experiment.Type,
                Status = "completed",
                StartTime = experiment.StartTime,
                EndTime = DateTime.UtcNow,
                RequestCount = experiment.RequestCount,
                SuccessCount = experiment.SuccessCount,
                FailureCount = experiment.FailureCount,
                TotalResponseTime = experiment.TotalResponseTime
            };

            _dbContext.ExperimentHistory.Add(experimentHistory);
            await _dbContext.SaveChangesAsync();
            
            // Disable chaos when experiment completes
            ResilienceExtensions.ConfigureChaos(enabled: false);
            experiment.Status = "completed";
            
            _logger.LogInformation("Experiment {ExperimentId} completed and saved to database", experiment.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Experiment {ExperimentId} failed", experiment.Id);
            
            // Save failed experiment to database
            try
            {
                var experimentHistory = new ExperimentHistory
                {
                    ExperimentId = experiment.Id,
                    Type = experiment.Type,
                    Status = "failed",
                    StartTime = experiment.StartTime,
                    EndTime = DateTime.UtcNow,
                    RequestCount = experiment.RequestCount,
                    SuccessCount = experiment.SuccessCount,
                    FailureCount = experiment.FailureCount,
                    TotalResponseTime = experiment.TotalResponseTime,
                    ErrorMessage = ex.Message
                };

                _dbContext.ExperimentHistory.Add(experimentHistory);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception dbEx)
            {
                _logger.LogError(dbEx, "Failed to save experiment {ExperimentId} failure to database", experiment.Id);
            }
            
            ResilienceExtensions.ConfigureChaos(enabled: false);
            experiment.Status = "failed";
        }
    }

    private async Task MakeExperimentRequest(ExperimentState experiment, string clientName, string endpoint, int requestIndex)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient(clientName);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            _logger.LogInformation("[Experiment] Making request {RequestIndex} to {ClientName}{Endpoint}", 
                requestIndex, clientName, endpoint);
            
            // Make the request - this will go through the chaos handler and Polly policies
            var response = await httpClient.GetAsync(endpoint);
            
            stopwatch.Stop();

            // Update experiment stats (thread-safe)
            lock (experiment)
            {
                experiment.RequestCount++;
                experiment.TotalResponseTime += stopwatch.ElapsedMilliseconds;
                
                if (response.IsSuccessStatusCode)
                {
                    experiment.SuccessCount++;
                    _logger.LogInformation("[Experiment] Request {RequestIndex} succeeded: {StatusCode} in {ResponseTime}ms", 
                        requestIndex, response.StatusCode, stopwatch.ElapsedMilliseconds);
                }
                else
                {
                    experiment.FailureCount++;
                    _logger.LogWarning("[Experiment] Request {RequestIndex} failed: {StatusCode} in {ResponseTime}ms", 
                        requestIndex, response.StatusCode, stopwatch.ElapsedMilliseconds);
                }
            }
        }
        catch (Exception ex)
        {
            lock (experiment)
            {
                experiment.RequestCount++;
                experiment.FailureCount++;
            }
            
            _logger.LogWarning("[Experiment] Request {RequestIndex} failed with exception: {Message}", requestIndex, ex.Message);
        }
    }

    [HttpGet("experiment-history")]
    public async Task<IActionResult> GetExperimentHistory()
    {
        var history = await _dbContext.ExperimentHistory
            .OrderByDescending(h => h.StartTime)
            .Take(50)
            .Select(h => new
            {
                id = h.ExperimentId,
                type = h.Type,
                status = h.Status,
                startTime = h.StartTime,
                endTime = h.EndTime,
                requestCount = h.RequestCount,
                successCount = h.SuccessCount,
                failureCount = h.FailureCount,
                totalResponseTime = h.TotalResponseTime,
                errorMessage = h.ErrorMessage
            })
            .ToListAsync();
        
        return Ok(history);
    }
}

// Simple models for the chaos studio
public class ExperimentState
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime StartTime { get; set; }
    public int RequestCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public long TotalResponseTime { get; set; }
}

public class StartExperimentRequest
{
    public string ExperimentType { get; set; } = "";
}
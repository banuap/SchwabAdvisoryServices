using Microsoft.AspNetCore.Mvc;
using SchwabAdvisory.WebApp.Models;
using SchwabAdvisory.Shared.Infrastructure.Models;
using System.Diagnostics;
using System.Text.Json;

namespace SchwabAdvisory.WebApp.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public HomeController(ILogger<HomeController> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            var dashboardData = new DashboardViewModel();

            // Get accounts from Account Service with Polly resilience
            var accountClient = _httpClientFactory.CreateClient("AccountService");
            var accountResponse = await accountClient.GetAsync("api/accounts");
            
            if (accountResponse.IsSuccessStatusCode)
            {
                var accountsJson = await accountResponse.Content.ReadAsStringAsync();
                dashboardData.Accounts = JsonSerializer.Deserialize<List<Account>>(accountsJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Account>();
            }

            // Get portfolios from Portfolio Service with Polly resilience
            var portfolioClient = _httpClientFactory.CreateClient("PortfolioService");
            var portfolioResponse = await portfolioClient.GetAsync("api/portfolios");
            
            if (portfolioResponse.IsSuccessStatusCode)
            {
                var portfoliosJson = await portfolioResponse.Content.ReadAsStringAsync();
                dashboardData.Portfolios = JsonSerializer.Deserialize<List<Portfolio>>(portfoliosJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Portfolio>();
            }

            return View(dashboardData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading dashboard data");
            return View(new DashboardViewModel());
        }
    }

    public async Task<IActionResult> Accounts()
    {
        try
        {
            var accountClient = _httpClientFactory.CreateClient("AccountService");
            var response = await accountClient.GetAsync("api/accounts");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var accounts = JsonSerializer.Deserialize<List<Account>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Account>();
                
                return View(accounts);
            }
            
            ViewBag.Error = "Unable to load accounts. Service may be unavailable.";
            return View(new List<Account>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading accounts");
            ViewBag.Error = "Error loading accounts: " + ex.Message;
            return View(new List<Account>());
        }
    }

    public async Task<IActionResult> Portfolios()
    {
        try
        {
            var portfolioClient = _httpClientFactory.CreateClient("PortfolioService");
            var response = await portfolioClient.GetAsync("api/portfolios");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var portfolios = JsonSerializer.Deserialize<List<Portfolio>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Portfolio>();
                
                return View(portfolios);
            }
            
            ViewBag.Error = "Unable to load portfolios. Service may be unavailable.";
            return View(new List<Portfolio>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading portfolios");
            ViewBag.Error = "Error loading portfolios: " + ex.Message;
            return View(new List<Portfolio>());
        }
    }

    public async Task<IActionResult> PortfolioDetails(int id)
    {
        try
        {
            var portfolioClient = _httpClientFactory.CreateClient("PortfolioService");
            
            // Get portfolio details
            var portfolioResponse = await portfolioClient.GetAsync($"api/portfolios/{id}");
            if (!portfolioResponse.IsSuccessStatusCode)
            {
                return NotFound();
            }

            var portfolioJson = await portfolioResponse.Content.ReadAsStringAsync();
            var portfolio = JsonSerializer.Deserialize<Portfolio>(portfolioJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            // Get performance data (demonstrating multiple service calls)
            var performanceResponse = await portfolioClient.GetAsync($"api/portfolios/{id}/performance");
            if (performanceResponse.IsSuccessStatusCode)
            {
                var performanceJson = await performanceResponse.Content.ReadAsStringAsync();
                ViewBag.Performance = JsonSerializer.Deserialize<object>(performanceJson);
            }

            return View(portfolio);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading portfolio details for ID: {PortfolioId}", id);
            ViewBag.Error = "Error loading portfolio details: " + ex.Message;
            return View();
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

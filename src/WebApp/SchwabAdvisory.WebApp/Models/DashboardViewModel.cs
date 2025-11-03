using SchwabAdvisory.Shared.Infrastructure.Models;

namespace SchwabAdvisory.WebApp.Models;

public class DashboardViewModel
{
    public List<Account> Accounts { get; set; } = new();
    public List<Portfolio> Portfolios { get; set; } = new();
    public List<ResilienceEvent> ResilienceEvents { get; set; } = new();
    
    public decimal TotalAssets => Portfolios.Sum(p => p.TotalValue);
    public int TotalAccounts => Accounts.Count;
    public int TotalPortfolios => Portfolios.Count;
}

public class ResilienceEvent
{
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public TimeSpan? Duration { get; set; }
}
namespace SchwabAdvisory.Shared.Infrastructure.Models;

public class Account
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public AccountType AccountType { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime LastUpdated { get; set; }
}

public enum AccountType
{
    Individual,
    Joint,
    IRA,
    Corporate,
    Trust
}

public class Portfolio
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TotalValue { get; set; }
    public List<Holding> Holdings { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}

public class Holding
{
    public int Id { get; set; }
    public int PortfolioId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal MarketValue { get; set; }
    public HoldingType Type { get; set; }
}

public enum HoldingType
{
    Stock,
    Bond,
    MutualFund,
    ETF,
    Cash
}

public class ExperimentHistory
{
    public int Id { get; set; }
    public string ExperimentId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int RequestCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public long TotalResponseTime { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed properties
    public TimeSpan Duration => EndTime - StartTime;
    public double SuccessRate => RequestCount > 0 ? (double)SuccessCount / RequestCount * 100 : 0;
    public double AverageResponseTime => RequestCount > 0 ? (double)TotalResponseTime / RequestCount : 0;
    public double Throughput => Duration.TotalSeconds > 0 ? RequestCount / Duration.TotalSeconds : 0;
}

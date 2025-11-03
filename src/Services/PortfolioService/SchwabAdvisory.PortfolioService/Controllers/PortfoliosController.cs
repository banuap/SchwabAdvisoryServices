using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchwabAdvisory.Shared.Infrastructure.Data;
using SchwabAdvisory.Shared.Infrastructure.Models;
using SchwabAdvisory.Shared.Infrastructure.Resilience;

namespace SchwabAdvisory.PortfolioService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PortfoliosController : ControllerBase
{
    private readonly SchwabAdvisoryDbContext _context;
    private readonly ILogger<PortfoliosController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public PortfoliosController(SchwabAdvisoryDbContext context, ILogger<PortfoliosController> logger, IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Portfolio>>> GetPortfolios()
    {
        _logger.LogInformation("Retrieving all portfolios");
        
        var portfolios = await _context.Portfolios
            .Include(p => p.Holdings)
            .ToListAsync();
        
        return Ok(portfolios);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Portfolio>> GetPortfolio(int id)
    {
        _logger.LogInformation("Retrieving portfolio with ID: {PortfolioId}", id);
        
        var portfolio = await _context.Portfolios
            .Include(p => p.Holdings)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (portfolio == null)
        {
            _logger.LogWarning("Portfolio with ID {PortfolioId} not found", id);
            return NotFound();
        }

        return Ok(portfolio);
    }

    [HttpGet("by-account/{accountId}")]
    public async Task<ActionResult<IEnumerable<Portfolio>>> GetPortfoliosByAccount(int accountId)
    {
        _logger.LogInformation("Retrieving portfolios for account ID: {AccountId}", accountId);
        
        // Verify account exists by calling Account Service (demonstrating microservice communication with Polly resilience)
        var httpClient = _httpClientFactory.CreateClient("AccountService");
        try
        {
            var accountResponse = await httpClient.GetAsync($"api/accounts/{accountId}");
            if (!accountResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning("Account with ID {AccountId} not found in Account Service", accountId);
                return NotFound($"Account {accountId} not found");
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error communicating with Account Service for account {AccountId}", accountId);
            return StatusCode(503, "Account service unavailable");
        }
        
        var portfolios = await _context.Portfolios
            .Include(p => p.Holdings)
            .Where(p => p.AccountId == accountId)
            .ToListAsync();
        
        return Ok(portfolios);
    }

    [HttpPost]
    public async Task<ActionResult<Portfolio>> CreatePortfolio(Portfolio portfolio)
    {
        _logger.LogInformation("Creating new portfolio: {PortfolioName} for account {AccountId}", portfolio.Name, portfolio.AccountId);
        
        portfolio.LastUpdated = DateTime.UtcNow;
        portfolio.TotalValue = portfolio.Holdings?.Sum(h => h.MarketValue) ?? 0;
        
        _context.Portfolios.Add(portfolio);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPortfolio), new { id = portfolio.Id }, portfolio);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePortfolio(int id, Portfolio portfolio)
    {
        if (id != portfolio.Id)
        {
            return BadRequest();
        }

        _logger.LogInformation("Updating portfolio with ID: {PortfolioId}", id);
        
        portfolio.LastUpdated = DateTime.UtcNow;
        portfolio.TotalValue = portfolio.Holdings?.Sum(h => h.MarketValue) ?? 0;
        
        _context.Entry(portfolio).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!PortfolioExists(id))
            {
                return NotFound();
            }
            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePortfolio(int id)
    {
        _logger.LogInformation("Deleting portfolio with ID: {PortfolioId}", id);
        
        var portfolio = await _context.Portfolios.FindAsync(id);
        if (portfolio == null)
        {
            return NotFound();
        }

        _context.Portfolios.Remove(portfolio);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/performance")]
    public async Task<ActionResult> GetPortfolioPerformance(int id)
    {
        _logger.LogInformation("Calculating performance for portfolio ID: {PortfolioId}", id);
        
        var portfolio = await _context.Portfolios
            .Include(p => p.Holdings)
            .FirstOrDefaultAsync(p => p.Id == id);
        
        if (portfolio == null)
        {
            return NotFound();
        }

        // Simulate performance calculation
        var performance = new
        {
            PortfolioId = id,
            TotalValue = portfolio.TotalValue,
            DayChange = portfolio.TotalValue * (decimal)(Random.Shared.NextDouble() * 0.04 - 0.02), // -2% to +2%
            DayChangePercent = (Random.Shared.NextDouble() * 4 - 2), // -2% to +2%
            YearToDateReturn = (Random.Shared.NextDouble() * 20 - 5), // -5% to +15%
            LastUpdated = portfolio.LastUpdated
        };

        return Ok(performance);
    }

    private bool PortfolioExists(int id)
    {
        return _context.Portfolios.Any(e => e.Id == id);
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { Status = "Healthy", Service = "PortfolioService", Timestamp = DateTime.UtcNow });
    }
}
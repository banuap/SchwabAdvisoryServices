using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchwabAdvisory.Shared.Infrastructure.Data;
using SchwabAdvisory.Shared.Infrastructure.Models;

namespace SchwabAdvisory.AccountService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly SchwabAdvisoryDbContext _context;
    private readonly ILogger<AccountsController> _logger;

    public AccountsController(SchwabAdvisoryDbContext context, ILogger<AccountsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Account>>> GetAccounts()
    {
        _logger.LogInformation("Retrieving all accounts");
        
        // Simulate potential delay for chaos testing
        await Task.Delay(Random.Shared.Next(100, 500));
        
        var accounts = await _context.Accounts.ToListAsync();
        return Ok(accounts);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Account>> GetAccount(int id)
    {
        _logger.LogInformation("Retrieving account with ID: {AccountId}", id);
        
        // Simulate potential delay for chaos testing
        await Task.Delay(Random.Shared.Next(100, 300));
        
        var account = await _context.Accounts.FindAsync(id);
        
        if (account == null)
        {
            _logger.LogWarning("Account with ID {AccountId} not found", id);
            return NotFound();
        }

        return Ok(account);
    }

    [HttpGet("by-number/{accountNumber}")]
    public async Task<ActionResult<Account>> GetAccountByNumber(string accountNumber)
    {
        _logger.LogInformation("Retrieving account with number: {AccountNumber}", accountNumber);
        
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);
        
        if (account == null)
        {
            _logger.LogWarning("Account with number {AccountNumber} not found", accountNumber);
            return NotFound();
        }

        return Ok(account);
    }

    [HttpPost]
    public async Task<ActionResult<Account>> CreateAccount(Account account)
    {
        _logger.LogInformation("Creating new account for client: {ClientName}", account.ClientName);
        
        account.CreatedDate = DateTime.UtcNow;
        account.LastUpdated = DateTime.UtcNow;
        
        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAccount), new { id = account.Id }, account);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAccount(int id, Account account)
    {
        if (id != account.Id)
        {
            return BadRequest();
        }

        _logger.LogInformation("Updating account with ID: {AccountId}", id);
        
        account.LastUpdated = DateTime.UtcNow;
        _context.Entry(account).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!AccountExists(id))
            {
                return NotFound();
            }
            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAccount(int id)
    {
        _logger.LogInformation("Deleting account with ID: {AccountId}", id);
        
        var account = await _context.Accounts.FindAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        _context.Accounts.Remove(account);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool AccountExists(int id)
    {
        return _context.Accounts.Any(e => e.Id == id);
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { Status = "Healthy", Service = "AccountService", Timestamp = DateTime.UtcNow });
    }
}
using Microsoft.EntityFrameworkCore;
using SchwabAdvisory.Shared.Infrastructure.Data;
using SchwabAdvisory.Shared.Infrastructure.Resilience;
using SchwabAdvisory.Shared.Infrastructure.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

// Add Entity Framework with PostgreSQL
builder.Services.AddDbContext<SchwabAdvisoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add resilience services
builder.Services.AddResilienceServices(enableChaos: builder.Environment.IsDevelopment());

var app = builder.Build();

// Add request logging middleware
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("PortfolioService: Processing {Method} {Path}", context.Request.Method, context.Request.Path);
    await next();
    logger.LogInformation("PortfolioService: Completed {Method} {Path} with status {StatusCode}", 
        context.Request.Method, context.Request.Path, context.Response.StatusCode);
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created and seed portfolio data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SchwabAdvisoryDbContext>();
    context.Database.EnsureCreated();
    
    // Seed portfolio data if empty
    if (!context.Portfolios.Any())
    {
        var portfolios = new List<Portfolio>
        {
            new Portfolio
            {
                AccountId = 1,
                Name = "Growth Portfolio",
                TotalValue = 150000.00m,
                LastUpdated = DateTime.UtcNow,
                Holdings = new List<Holding>
                {
                    new Holding { Symbol = "AAPL", Name = "Apple Inc.", Quantity = 100, Price = 175.50m, MarketValue = 17550.00m, Type = HoldingType.Stock },
                    new Holding { Symbol = "MSFT", Name = "Microsoft Corporation", Quantity = 200, Price = 415.25m, MarketValue = 83050.00m, Type = HoldingType.Stock },
                    new Holding { Symbol = "SPY", Name = "SPDR S&P 500 ETF", Quantity = 100, Price = 494.00m, MarketValue = 49400.00m, Type = HoldingType.ETF }
                }
            },
            new Portfolio
            {
                AccountId = 2,
                Name = "Conservative Portfolio",
                TotalValue = 325000.00m,
                LastUpdated = DateTime.UtcNow,
                Holdings = new List<Holding>
                {
                    new Holding { Symbol = "BND", Name = "Vanguard Total Bond Market ETF", Quantity = 1000, Price = 82.50m, MarketValue = 82500.00m, Type = HoldingType.ETF },
                    new Holding { Symbol = "VTI", Name = "Vanguard Total Stock Market ETF", Quantity = 500, Price = 285.00m, MarketValue = 142500.00m, Type = HoldingType.ETF },
                    new Holding { Symbol = "CASH", Name = "Cash Position", Quantity = 100000, Price = 1.00m, MarketValue = 100000.00m, Type = HoldingType.Cash }
                }
            }
        };
        
        context.Portfolios.AddRange(portfolios);
        context.SaveChanges();
    }
}

app.Run();

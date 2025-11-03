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
    logger.LogInformation("AccountService: Processing {Method} {Path}", context.Request.Method, context.Request.Path);
    await next();
    logger.LogInformation("AccountService: Completed {Method} {Path} with status {StatusCode}", 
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

// Ensure database is created and seed account data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SchwabAdvisoryDbContext>();
    context.Database.EnsureCreated();
    
    // Seed account data if empty
    if (!context.Accounts.Any())
    {
        var accounts = new List<Account>
        {
            new Account
            {
                AccountNumber = "SCHW001001",
                ClientName = "John Smith",
                Balance = 150000.00m,
                AccountType = AccountType.Individual,
                CreatedDate = DateTime.UtcNow.AddMonths(-6),
                LastUpdated = DateTime.UtcNow
            },
            new Account
            {
                AccountNumber = "SCHW002001",
                ClientName = "Jane & Bob Johnson",
                Balance = 325000.00m,
                AccountType = AccountType.Joint,
                CreatedDate = DateTime.UtcNow.AddYears(-2),
                LastUpdated = DateTime.UtcNow
            },
            new Account
            {
                AccountNumber = "SCHW003001",
                ClientName = "Alice Wilson",
                Balance = 75000.00m,
                AccountType = AccountType.IRA,
                CreatedDate = DateTime.UtcNow.AddMonths(-3),
                LastUpdated = DateTime.UtcNow
            }
        };
        
        context.Accounts.AddRange(accounts);
        context.SaveChanges();
    }
}

app.Run();

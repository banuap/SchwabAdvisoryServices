using SchwabAdvisory.Shared.Infrastructure.Resilience;
using SchwabAdvisory.Shared.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

// Add Entity Framework with PostgreSQL for experiment history storage
builder.Services.AddDbContext<SchwabAdvisoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("SchwabAdvisory.WebApp")));

// Add resilience services with HTTP clients for microservices
builder.Services.AddResilienceServices(enableChaos: builder.Environment.IsDevelopment());

var app = builder.Build();

// Ensure database is created (including ExperimentHistory table)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SchwabAdvisoryDbContext>();
    context.Database.EnsureCreated();
    
    // Initialize the logger for ResilienceExtensions
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    SchwabAdvisory.Shared.Infrastructure.Resilience.ResilienceExtensions.SetLogger(logger);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

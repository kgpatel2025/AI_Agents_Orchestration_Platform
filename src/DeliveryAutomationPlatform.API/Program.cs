using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Net;
using DeliveryAutomationPlatform.Infrastructure.Configuration;

Console.WriteLine("Starting DeliveryAutomationPlatform with .NET 8 Kestrel fixes...");

var builder = WebApplication.CreateBuilder(args);

// .NET 8 Kestrel Configuration - Fixed for stability
builder.WebHost.ConfigureKestrel(options =>
{
    // Disable HTTP/3 for stability in .NET 8
    options.ConfigureHttpsDefaults(httpsOptions =>
    {
        httpsOptions.SslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13;
    });
    
    // Force HTTP/1.1 only to avoid HTTP/2 issues
    options.ConfigureEndpointDefaults(endpointOptions =>
    {
        endpointOptions.Protocols = HttpProtocols.Http1;
    });
    
    // Explicit IP binding for stability
    options.Listen(IPAddress.Loopback, 5000);
});

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS for frontend integration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://127.0.0.1:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add Infrastructure Services (Entity Framework, Repositories, etc.)
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable CORS for frontend integration
app.UseCors("AllowFrontend");

app.UseRouting();
app.MapControllers();

// Health check endpoint
app.MapGet("/", () => "SUCCESS: DeliveryAutomationPlatform running with .NET 8 fixes!");
app.MapGet("/health", () => new { Status = "Healthy", Timestamp = DateTime.UtcNow });

Console.WriteLine("Server configured with .NET 8 Kestrel fixes...");
Console.WriteLine("Infrastructure services restored - Entity Framework enabled");

// Initialize database with restored configuration
Console.WriteLine("Initializing database...");
try
{
    await app.Services.InitializeDatabaseAsync();
    Console.WriteLine("Database initialized successfully");
}
catch (Exception ex)
{
    Console.WriteLine($"Database initialization warning: {ex.Message}");
    // Continue startup even if database init fails for development
}

try
{
    await app.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Exception: {ex.Message}");
    throw;
}
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using DeliveryAutomationPlatform.Core.Repositories;
using DeliveryAutomationPlatform.Core.Services;
using DeliveryAutomationPlatform.Core.Services.Requirements;
using DeliveryAutomationPlatform.Core.Services.UserStories;
using DeliveryAutomationPlatform.Core.Services.Testing;
using DeliveryAutomationPlatform.Core.Services.AI;
using DeliveryAutomationPlatform.Infrastructure.Data;
using DeliveryAutomationPlatform.Infrastructure.Repositories;
using DeliveryAutomationPlatform.Infrastructure.Services;
using DeliveryAutomationPlatform.Infrastructure.Services.AI;

namespace DeliveryAutomationPlatform.Infrastructure.Configuration;

/// <summary>
/// Infrastructure layer dependency injection configuration
/// </summary>
public static class InfrastructureServiceRegistration
{
    /// <summary>
    /// Register all infrastructure services and repositories
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Database Context - Support both SQLite (development) and SQL Server (production)
        services.AddDbContext<DeliveryAutomationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            var databaseProvider = configuration.GetValue<string>("DatabaseProvider", "SQLite");
            
            if (string.IsNullOrEmpty(connectionString))
            {
                // Default to SQLite for development if no connection string is provided
                connectionString = "Data Source=DeliveryAutomationPlatform.db";
                databaseProvider = "SQLite";
            }

            switch (databaseProvider.ToUpperInvariant())
            {
                case "SQLITE":
                    options.UseSqlite(connectionString, sqliteOptions =>
                    {
                        sqliteOptions.MigrationsAssembly("DeliveryAutomationPlatform.Infrastructure");
                    });
                    break;
                
                case "SQLSERVER":
                    options.UseSqlServer(connectionString, sqlOptions =>
                    {
                        sqlOptions.MigrationsAssembly("DeliveryAutomationPlatform.Infrastructure");
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorNumbersToAdd: null);
                    });
                    break;
                
                default:
                    throw new InvalidOperationException($"Unsupported database provider: {databaseProvider}. Supported providers: SQLite, SqlServer");
            }
            
            // Claude AI recommendations to fix silent shutdown issues
            options.EnableServiceProviderCaching(false); // Disable caching to prevent conflicts
            options.EnableSensitiveDataLogging(true);    // Enable for debugging
        });

        // Repository Registration
        services.AddScoped<IRequirementRepository, RequirementRepository>();
        services.AddScoped<IRequirementAnalysisSessionRepository, RequirementAnalysisSessionRepository>();
        services.AddScoped<IRequirementAnalysisResultRepository, RequirementAnalysisResultRepository>();

        // Service Registration
        services.AddHttpClient<DeliveryAutomationPlatform.Core.Services.IAzureDevOpsService, AzureDevOpsService>();
        services.AddHttpClient<IAzureDevOpsSyncService, AzureDevOpsSyncService>();
        services.AddScoped<IDocumentProcessingService, DocumentProcessingService>();

        // Platform Services - Use file-based persistence for better reliability
        services.AddScoped<IStateManager, FileBasedStateManager>();
        services.AddScoped<IAgentRepository, FileBasedAgentRepository>();
        services.AddScoped<IAgentRegistry, AgentRegistry>();
        
        // Document Processing Services (enterprise implementations)
        services.AddScoped<IDocumentProcessor, SimpleDocumentProcessor>();
        services.AddScoped<IConfluenceService, NoOpConfluenceService>();

        // Azure Service Bus Registration (Enterprise Component)
        var serviceBusConnectionString = configuration.GetConnectionString("ServiceBus");
        if (!string.IsNullOrEmpty(serviceBusConnectionString))
        {
            services.AddSingleton<Azure.Messaging.ServiceBus.ServiceBusClient>(_ =>
                new Azure.Messaging.ServiceBus.ServiceBusClient(serviceBusConnectionString));
            services.AddScoped<IOrchestrationEngine, OrchestrationEngine>();
        }
        else
        {
            // Enterprise fallback - use local file-based orchestration for development
            // This preserves the enterprise architecture while providing better persistence than in-memory
            services.AddSingleton<Azure.Messaging.ServiceBus.ServiceBusClient>(_ =>
                throw new InvalidOperationException("Azure Service Bus connection string not configured. " +
                    "Add 'ServiceBus' connection string to appsettings.json for full enterprise functionality."));
            services.AddScoped<IOrchestrationEngine, LocalOrchestrationEngine>();
        }

        // Requirements Analyzer Services - Enhanced version with full enterprise features
        services.AddScoped<IRequirementsAnalyzer, EnhancedRequirementsAnalyzer>();
        
        // User Story Quality Gate Services - INVEST criteria and sprint readiness
        services.AddScoped<IUserStoryQualityService, UserStoryQualityService>();
        
        // Test Case Auto-Generator Services - Comprehensive test generation with Playwright support
        services.AddScoped<ITestCaseGeneratorService, TestCaseGeneratorService>();
        services.AddScoped<IPlaywrightTestGenerator, PlaywrightTestGenerator>();
        
        // Keep Simple analyzer available as fallback
        services.AddScoped<SimpleRequirementsAnalyzer>();

        // AI Integration Services - Phase 5 Enterprise AI Framework
        services.AddHttpClient<ClaudeAiProvider>();
        services.AddHttpClient<OpenAiProvider>();
        
        // Register both providers - .NET DI will automatically provide them as IEnumerable<ILlmProvider>
        services.AddScoped<ILlmProvider, ClaudeAiProvider>();
        services.AddScoped<ILlmProvider, OpenAiProvider>();
        
        services.AddScoped<IPromptManager, FileBasedPromptManager>();
        services.AddScoped<IAiWorkflowEngine, AiWorkflowEngine>();

        return services;
    }

    /// <summary>
    /// Apply database migrations and seed data
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DeliveryAutomationDbContext>();
        
        try
        {
            // Temporarily ensure database is created for testing, even with pending changes
            await context.Database.EnsureCreatedAsync();
            await SeedDataAsync(context);
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetService<Microsoft.Extensions.Logging.ILogger<DeliveryAutomationDbContext>>();
            logger?.LogError(ex, "An error occurred while migrating the database");
            throw;
        }
    }

    private static async Task SeedDataAsync(DeliveryAutomationDbContext context)
    {
        // Seed initial data if needed
        if (!await context.Requirements.AnyAsync())
        {
            // Add sample data for development/testing
            // This can be removed in production
        }
    }
}
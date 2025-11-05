using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DeliveryAutomationPlatform.Infrastructure.Data;

/// <summary>
/// Design-time factory for creating DeliveryAutomationDbContext instances for Entity Framework migrations
/// </summary>
public class DeliveryAutomationDbContextFactory : IDesignTimeDbContextFactory<DeliveryAutomationDbContext>
{
    public DeliveryAutomationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DeliveryAutomationDbContext>();
        
        // Use SQLite for development (design-time operations)
        var connectionString = "Data Source=DeliveryAutomationPlatform.db";
        
        optionsBuilder.UseSqlite(connectionString, options =>
        {
            options.MigrationsAssembly("DeliveryAutomationPlatform.Infrastructure");
        });

        return new DeliveryAutomationDbContext(optionsBuilder.Options);
    }
}
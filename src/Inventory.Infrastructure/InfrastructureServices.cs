using Inventory.Application.DatabaseHealth;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInventoryPersistence(
        this IServiceCollection services,
        Func<IServiceProvider, string?> getConnectionString)
    {
        services.AddSingleton<AuditTimestampsInterceptor>();
        services.AddDbContext<InventoryDbContext>((provider, options) =>
        {
            var connectionString = getConnectionString(provider);
            options.UseSqlServer(string.IsNullOrWhiteSpace(connectionString) ? null : connectionString)
                .AddInterceptors(provider.GetRequiredService<AuditTimestampsInterceptor>());
        });
        services.AddScoped<IDatabaseConnectivity, SqlServerConnectivity>();
        return services;
    }
}

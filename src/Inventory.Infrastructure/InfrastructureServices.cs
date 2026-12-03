using Inventory.Application.Categories;
using Inventory.Application.DatabaseHealth;
using Inventory.Application.Products.Create;
using Inventory.Application.Products.Details;
using Inventory.Application.Products.List;
using Inventory.Application.Products.Write;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Persistence.Repositories.Categories;
using Inventory.Infrastructure.Persistence.Repositories.Products;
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
        services.AddScoped<ICreateProductRepository, SqlCreateProductRepository>();
        services.AddScoped<IProductDetailsRepository, SqlProductDetailsRepository>();
        services.AddScoped<IProductListRepository, SqlProductListRepository>();
        services.AddScoped<IProductMutationRepository, SqlProductMutationRepository>();
        services.AddScoped<ICategoryRepository, SqlCategoryRepository>();
        return services;
    }
}

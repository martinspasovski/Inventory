using Inventory.Application.DatabaseHealth;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

internal sealed class SqlServerConnectivity(InventoryDbContext context) : IDatabaseConnectivity
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        return string.IsNullOrWhiteSpace(context.Database.GetConnectionString())
            ? Task.FromResult(false)
            : context.Database.CanConnectAsync(cancellationToken);
    }
}

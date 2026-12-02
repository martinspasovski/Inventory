namespace Inventory.Application.DatabaseHealth;

public sealed class GetDatabaseHealth(IDatabaseConnectivity database)
{
    public async Task<DatabaseHealthResult> HandleAsync(CancellationToken cancellationToken)
    {
        return new DatabaseHealthResult(await database.CanConnectAsync(cancellationToken));
    }
}

public sealed record DatabaseHealthResult(bool DatabaseAvailable);

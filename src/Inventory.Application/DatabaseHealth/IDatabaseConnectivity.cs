namespace Inventory.Application.DatabaseHealth;

public interface IDatabaseConnectivity
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}

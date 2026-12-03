using Inventory.Application.Products.Write;
using Inventory.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories.Products;

internal sealed class SqlProductMutationRepository(InventoryDbContext context) : IProductMutationRepository
{
    public Task<Product?> LoadForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.Products.AsSingleQuery()
            .Include(product => product.Translations)
            .Include(product => product.Categories)
            .SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<Product?> LoadForDeleteAsync(int id, CancellationToken cancellationToken) =>
        context.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<IReadOnlyList<int>> FindCategoryIdsAsync(int[] ids, CancellationToken cancellationToken) =>
        ids.Length == 0 ? [] : await context.Categories.Where(category => ids.Contains(category.Id))
            .Select(category => category.Id).ToListAsync(cancellationToken);

    public async Task<bool> TrySaveUpdateAsync(Product product, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Lock and check the product before any child writes so a stale edit cannot race a unique child key.
        var currentVersion = await context.Database.SqlQuery<byte[]>(
            $"SELECT [Version] AS [Value] FROM [Products] WITH (UPDLOCK) WHERE [Id] = {product.Id}")
            .SingleOrDefaultAsync(cancellationToken);
        if (currentVersion is null || !currentVersion.AsSpan().SequenceEqual(product.Version))
        {
            return false;
        }

        // Collection-only edits must still advance the parent's SQL Server row version.
        context.Entry(product).Property(item => item.ModifiedOn).IsModified = true;
        if (!await TrySaveAsync(cancellationToken))
        {
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public Task<bool> TryDeleteAsync(Product product, CancellationToken cancellationToken)
    {
        context.Products.Remove(product);
        return TrySaveAsync(cancellationToken);
    }

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}

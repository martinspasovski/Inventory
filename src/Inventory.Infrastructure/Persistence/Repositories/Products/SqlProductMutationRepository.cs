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

    public Task<bool> TrySaveUpdateAsync(Product product, CancellationToken cancellationToken)
    {
        // Collection-only edits must still advance the parent's SQL Server row version.
        context.Entry(product).Property(item => item.ModifiedOn).IsModified = true;
        return TrySaveAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>?> TryDeleteAsync(Product product, CancellationToken cancellationToken)
    {
        var imageKeys = await context.ProductImages.Where(image => image.ProductId == product.Id)
            .Select(image => image.StorageKey).ToListAsync(cancellationToken);
        context.Products.Remove(product);
        if (!await TrySaveAsync(cancellationToken))
        {
            return null;
        }

        return imageKeys;
    }

    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        // EF can attempt an owned insert before it gets to the product row-version check.
        catch (DbUpdateException exception) when (
            exception is DbUpdateConcurrencyException ||
            SqlUniqueViolation.Matches(exception, InventoryDbContext.ProductTranslationLanguageIndex) ||
            SqlUniqueViolation.Matches(exception, InventoryDbContext.ProductCategoryAssignmentIndex))
        {
            return false;
        }
    }
}

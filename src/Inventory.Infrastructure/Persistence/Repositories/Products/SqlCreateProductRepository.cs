using Inventory.Application.Products.Create;
using Inventory.Application.Products.Create.Models;
using Inventory.Domain.Products;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories.Products;

internal sealed class SqlCreateProductRepository(InventoryDbContext context) : ICreateProductRepository
{
    private const int DuplicateUniqueIndexKey = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<IReadOnlyList<AssignedCategory>> FindCategoriesAsync(int[] categoryIds, CancellationToken cancellationToken)
    {
        if (categoryIds.Length == 0)
        {
            return [];
        }

        return await context.Categories
            .Where(category => categoryIds.Contains(category.Id))
            .OrderBy(category => category.Id)
            .Select(category => new AssignedCategory(category.Id, category.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryAddAsync(Product product, CancellationToken cancellationToken)
    {
        context.Products.Add(product);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsDuplicateSku(exception))
        {
            return false;
        }
    }

    private static bool IsDuplicateSku(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException &&
        sqlException.Errors.Cast<SqlError>().Any(error =>
            error.Number is DuplicateUniqueIndexKey or UniqueConstraintViolation &&
            error.Message.Contains($"'{InventoryDbContext.ProductSkuIndex}'", StringComparison.Ordinal));
}

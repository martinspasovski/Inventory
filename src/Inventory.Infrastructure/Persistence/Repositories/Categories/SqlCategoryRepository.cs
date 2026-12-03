using Inventory.Application.Categories;
using Inventory.Application.Categories.Models;
using Inventory.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories.Categories;

internal sealed class SqlCategoryRepository(InventoryDbContext context) : ICategoryRepository
{
    public async Task<IReadOnlyList<CategorySummary>> ListAsync(CancellationToken cancellationToken)
    {
        return await context.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Select(category => new CategorySummary(category.Id, category.Name))
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> FindForRenameAsync(int id, CancellationToken cancellationToken)
    {
        return context.Categories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
    }

    public Task<bool> TryAddAsync(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Add(category);
        return TrySaveNameAsync(cancellationToken);
    }

    public async Task<bool> TrySaveNameAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (SqlUniqueViolation.Matches(exception, InventoryDbContext.CategoryNameIndex))
        {
            return false;
        }
    }
}

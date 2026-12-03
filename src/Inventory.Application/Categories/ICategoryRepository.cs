using Inventory.Application.Categories.Models;
using Inventory.Domain.Categories;

namespace Inventory.Application.Categories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<CategorySummary>> ListAsync(CancellationToken cancellationToken);
    Task<Category?> FindForRenameAsync(int id, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(Category category, CancellationToken cancellationToken);
    Task<bool> TrySaveNameAsync(CancellationToken cancellationToken);
}

using Inventory.Application.Categories.Models;

namespace Inventory.Application.Categories;

public sealed class ListCategories(ICategoryRepository repository)
{
    public Task<IReadOnlyList<CategorySummary>> HandleAsync(CancellationToken cancellationToken)
    {
        return repository.ListAsync(cancellationToken);
    }
}

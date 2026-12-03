using FluentValidation;
using Inventory.Application.Categories.Models;
using Inventory.Domain.Categories;

namespace Inventory.Application.Categories;

public sealed class CreateCategory(ICategoryRepository repository, IValidator<CategoryNameInput> validator)
{
    public async Task<CategorySummary> HandleAsync(CategoryNameInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var category = new Category(input.Name!);
        if (!await repository.TryAddAsync(category, cancellationToken))
        {
            throw new DuplicateCategoryNameException();
        }

        return new CategorySummary(category.Id, category.Name);
    }
}

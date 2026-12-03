using FluentValidation;
using Inventory.Application.Categories.Models;

namespace Inventory.Application.Categories;

public sealed class RenameCategory(ICategoryRepository repository, IValidator<CategoryNameInput> validator)
{
    public async Task<bool> HandleAsync(int id, CategoryNameInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var category = await repository.FindForRenameAsync(id, cancellationToken);
        if (category is null)
        {
            return false;
        }

        category.Rename(input.Name!);
        if (!await repository.TrySaveNameAsync(cancellationToken))
        {
            throw new DuplicateCategoryNameException();
        }

        return true;
    }
}

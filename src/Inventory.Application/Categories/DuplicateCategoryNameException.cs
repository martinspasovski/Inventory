using Inventory.Application.Errors;
using Inventory.Domain.Categories;

namespace Inventory.Application.Categories;

public sealed class DuplicateCategoryNameException()
    : UniqueFieldConflictException(nameof(Category.Name), "Category name already exists.", "This category name is already in use.");

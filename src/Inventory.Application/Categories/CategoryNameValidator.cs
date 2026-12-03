using FluentValidation;
using Inventory.Application.Categories.Models;
using Inventory.Domain.Categories;

namespace Inventory.Application.Categories;

public sealed class CategoryNameValidator : AbstractValidator<CategoryNameInput>
{
    public CategoryNameValidator()
    {
        RuleFor(input => input.Name == null ? null : input.Name.Trim())
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(Category.NameMaxLength)
            .OverridePropertyName(nameof(CategoryNameInput.Name).ToLowerInvariant());
    }
}

using FluentValidation;
using Inventory.Application.Products.List.Models;

namespace Inventory.Application.Products.List;

public sealed class ProductListQueryValidator : AbstractValidator<ProductListQuery>
{
    public ProductListQueryValidator()
    {
        RuleFor(query => query.Language)
            .Must(language => ProductLanguages.IsSupported(ProductLanguages.Normalize(language) ?? ProductLanguages.English))
            .WithMessage("Use en, mk, or fr.")
            .OverridePropertyName("language");
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be at least 1.")
            .OverridePropertyName("page");
        RuleFor(query => query.PageSize)
            .Must(size => size is null or (>= 1 and <= 100))
            .WithMessage("Page size must be between 1 and 100.")
            .OverridePropertyName("pageSize");
    }
}

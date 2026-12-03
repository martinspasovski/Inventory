using FluentValidation;
using Inventory.Application.Products.Update.Models;
using Inventory.Application.Products.Write;

namespace Inventory.Application.Products.Update;

public sealed class UpdateProductValidator : ProductWriteValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(command => command.CategoryIds)
            .NotNull()
            .OverridePropertyName("categoryIds");
    }
}

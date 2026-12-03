using FluentValidation;
using Inventory.Application.Products.Write;
using Inventory.Application.Products.Create.Models;

namespace Inventory.Application.Products.Create;

public sealed class CreateProductValidator : ProductWriteValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(command => command.Sku == null ? null : command.Sku.Trim())
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Matches(@"\A[A-Za-z0-9_-]{1,64}\z")
            .WithMessage("Use up to 64 letters, digits, hyphens, or underscores.")
            .OverridePropertyName("sku");
    }
}

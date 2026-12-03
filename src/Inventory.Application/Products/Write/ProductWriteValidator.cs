using FluentValidation;
using Inventory.Application.Products.Write.Models;

namespace Inventory.Application.Products.Write;

public abstract class ProductWriteValidator<TCommand> : AbstractValidator<TCommand>
    where TCommand : IProductWriteInput
{
    protected ProductWriteValidator()
    {
        RuleFor(command => command.Price)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .OverridePropertyName("price");

        RuleFor(command => command.QuantityInStock)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .GreaterThanOrEqualTo(0)
            .OverridePropertyName("quantityInStock");

        RuleFor(command => command.Translations)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(inputs => inputs!.Any(input => ProductLanguages.Normalize(input?.LanguageCode) == ProductLanguages.English))
            .WithMessage("An English translation is required.")
            .Must(inputs => inputs!.Where(input => input is not null)
                .Select(input => input!.LanguageCode?.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() == inputs!.Count(input => input is not null))
            .WithMessage("Each language can occur only once.")
            .OverridePropertyName("translations");

        RuleForEach(command => command.Translations)
            .NotNull()
            .ChildRules(translation =>
            {
                translation.RuleFor(input => input!.LanguageCode)
                    .Must(code => ProductLanguages.IsSupported(ProductLanguages.Normalize(code)))
                    .WithMessage("Use en, mk, or fr.")
                    .OverridePropertyName("languageCode");
                translation.RuleFor(input => input!.Name == null ? null : input.Name.Trim())
                    .NotEmpty()
                    .MaximumLength(200)
                    .OverridePropertyName("name");
                translation.RuleFor(input => input!.Description)
                    .MaximumLength(2000)
                    .OverridePropertyName("description");
            })
            .OverridePropertyName("translations");
    }
}

using FluentValidation;
using Inventory.Application.Products.Create.Models;

namespace Inventory.Application.Products.Create;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(command => command.Sku == null ? null : command.Sku.Trim())
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Matches(@"\A[A-Za-z0-9_-]{1,64}\z")
            .WithMessage("Use up to 64 letters, digits, hyphens, or underscores.")
            .OverridePropertyName("sku");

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
            .Must(inputs => inputs!.Any(input => LanguageIs(input, "en")))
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
                    .Must(code => code?.Trim().ToLowerInvariant() is "en" or "mk" or "fr")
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

    private static bool LanguageIs(TranslationInput? input, string language) =>
        string.Equals(input?.LanguageCode?.Trim(), language, StringComparison.OrdinalIgnoreCase);
}

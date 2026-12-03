using FluentValidation;
using FluentValidation.Results;
using Inventory.Application.Products.Details.Models;

namespace Inventory.Application.Products.Details;

public sealed class GetProductDetails(IProductDetailsRepository repository)
{
    public async Task<ResolvedProductDetails?> HandleAsync(
        int id,
        string? language,
        CancellationToken cancellationToken)
    {
        var requestedLanguage = ProductLanguages.Normalize(language) ?? ProductLanguages.English;
        if (!ProductLanguages.IsSupported(requestedLanguage))
        {
            throw new ValidationException([new ValidationFailure("language", "Use en, mk, or fr.")]);
        }

        var product = await repository.FindAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var resolvedLanguage = product.Translations.Any(translation => translation.LanguageCode == requestedLanguage)
            ? requestedLanguage
            : ProductLanguages.English;

        return new ResolvedProductDetails(product, resolvedLanguage);
    }
}

using Inventory.Domain.Products;

namespace Inventory.Application.Products.Write.Models;

public sealed record TranslationInput(string? LanguageCode, string? Name, string? Description)
{
    internal ProductTranslation ToTranslation()
    {
        return new ProductTranslation(ProductLanguages.Normalize(LanguageCode)!, Name!.Trim(), Description);
    }
}

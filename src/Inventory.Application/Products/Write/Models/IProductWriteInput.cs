namespace Inventory.Application.Products.Write.Models;

public interface IProductWriteInput
{
    decimal? Price { get; }
    int? QuantityInStock { get; }
    TranslationInput?[]? Translations { get; }
}

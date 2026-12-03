using Inventory.Api.Models.Categories;
using Inventory.Application.Categories.Models;
using Riok.Mapperly.Abstractions;

namespace Inventory.Api.Mappings;

[Mapper]
internal static partial class CategoryMapping
{
    public static partial CategoryNameInput ToInput(CategoryNameRequest request);
    public static partial CategoryResponse ToResponse(CategorySummary category);
    public static partial CategoryResponse[] ToResponse(IReadOnlyList<CategorySummary> categories);
}

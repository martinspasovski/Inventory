using FluentValidation;
using FluentValidation.Results;

namespace Inventory.Application.Products.Write;

internal static class ProductCategorySelection
{
    public static void EnsureKnown(IEnumerable<int> requestedIds, IEnumerable<int> knownIds)
    {
        var missingIds = requestedIds.Except(knownIds).ToArray();
        if (missingIds.Length > 0)
        {
            throw new ValidationException([
                new ValidationFailure("categoryIds", $"Unknown category IDs: {string.Join(", ", missingIds)}.")
            ]);
        }
    }
}

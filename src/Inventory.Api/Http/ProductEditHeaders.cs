using FluentValidation;
using FluentValidation.Results;
using Inventory.Application.Products.Write;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace Inventory.Api.Http;

internal static class ProductEditHeaders
{
    public static string Format(byte[] version) => $"\"{Convert.ToBase64String(version)}\"";

    public static ProductEditCondition ParseIfMatch(StringValues values)
    {
        if (StringValues.IsNullOrEmpty(values))
        {
            return new ProductEditCondition(null);
        }

        if (!EntityTagHeaderValue.TryParseStrictList(values.Select(value => value ?? string.Empty).ToArray(), out var tags) ||
            tags.Count == 0 || tags.Any(tag => tag.Equals(EntityTagHeaderValue.Any)))
        {
            throw new ValidationException([
                new ValidationFailure("ifMatch", "Supply a quoted product ETag in If-Match.")
            ]);
        }

        return new ProductEditCondition(tags.Where(tag => !tag.IsWeak).Select(tag => tag.Tag.Value![1..^1]).ToArray());
    }
}

namespace Inventory.Application.Products;

internal static class ProductLanguages
{
    //Default language
    public const string English = "en";
    public const string Macedonian = "mk";
    public const string French = "fr";

    private static readonly string[] SupportedLanguages = [English, Macedonian, French];

    public static string? Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return null;
        }

        return language.Trim().ToLowerInvariant();
    }

    public static bool IsSupported(string? language) => Array.IndexOf(SupportedLanguages, language) >= 0;
}

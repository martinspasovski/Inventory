namespace Inventory.Application.Products.Images;

public sealed class ProductImageOptions
{
    public const string SectionName = "ImageStorage";
    private const long BytesPerMebibyte = 1024 * 1024;
    private const long MultipartOverheadBytes = 64 * 1024;

    public string Path { get; init; } = string.Empty;
    public int MaximumImages { get; init; }
    public int MaximumFileMebibytes { get; init; }

    public long MaximumFileBytes
    {
        get { return MaximumFileMebibytes * BytesPerMebibyte; }
    }

    public long MaximumRequestBytes
    {
        get { return MaximumFileBytes + MultipartOverheadBytes; }
    }
}

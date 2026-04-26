namespace DziGen.Services.Interfaces;

/// <summary>
/// Contains DZI metadata returned after tile generation.
/// </summary>
public record DziInfo(
    int Width,
    int Height,
    int TileSize,
    string Format,
    string DziXml
);

/// <summary>
/// Tile generation abstraction using libvips.
/// </summary>
public interface ITileGenerator
{
    /// <summary>
    /// Generates DZI tiles from an input image.
    /// </summary>
    /// <param name="inputPath">Path to the source image</param>
    /// <param name="outputPath">Base path for output (DZI and tiles folder)</param>
    /// <param name="progress">Progress reporter (0-100)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>DZI metadata including dimensions and XML</returns>
    Task<DziInfo> GenerateTilesAsync(
        string inputPath,
        string outputPath,
        IProgress<int>? progress = null,
        CancellationToken ct = default);

    /// <summary>
    /// Generates a thumbnail from an input image.
    /// </summary>
    /// <param name="inputPath">Path to the source image</param>
    /// <param name="maxWidth">Maximum thumbnail width</param>
    /// <param name="maxHeight">Maximum thumbnail height</param>
    /// <returns>Thumbnail bytes as JPEG</returns>
    Task<byte[]> GenerateThumbnailAsync(
        string inputPath,
        int maxWidth = 400,
        int maxHeight = 300,
        CancellationToken ct = default);
}

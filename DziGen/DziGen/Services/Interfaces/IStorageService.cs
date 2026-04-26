namespace DziGen.Services.Interfaces;

/// <summary>
/// Storage abstraction for image files and tiles.
/// Designed to be R2-ready for future cloud storage migration.
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Saves the original uploaded image and returns a unique identifier.
    /// </summary>
    Task<string> SaveOriginalAsync(Stream stream, string fileName, CancellationToken ct);

    /// <summary>
    /// Saves the original uploaded image with a specific identifier.
    /// </summary>
    Task<string> SaveOriginalAsync(Stream stream, string fileName, string id, CancellationToken ct);

    /// <summary>
    /// Gets the file path to the original image.
    /// </summary>
    Task<string> GetOriginalPathAsync(string id, CancellationToken ct);

    /// <summary>
    /// Saves a tile at the specified zoom level and position.
    /// </summary>
    Task SaveTileAsync(string id, int zoom, int x, int y, byte[] data, CancellationToken ct);

    /// <summary>
    /// Gets the file path to a specific tile.
    /// </summary>
    Task<string> GetTilePathAsync(string id, int zoom, int x, int y, CancellationToken ct);

    /// <summary>
    /// Gets the file path to the DZI descriptor file.
    /// </summary>
    Task<string> GetDziPathAsync(string id, CancellationToken ct);

    /// <summary>
    /// Saves the DZI descriptor XML.
    /// </summary>
    Task SaveDziAsync(string id, string dziXml, CancellationToken ct);

    /// <summary>
    /// Checks if an image exists in storage.
    /// </summary>
    Task<bool> ExistsAsync(string id, CancellationToken ct);

    /// <summary>
    /// Gets the thumbnail image bytes.
    /// </summary>
    Task<byte[]?> GetThumbnailAsync(string id, CancellationToken ct);

    /// <summary>
    /// Saves the thumbnail image.
    /// </summary>
    Task SaveThumbnailAsync(string id, byte[] thumbnailData, CancellationToken ct);

    /// <summary>
    /// Gets a stream to a specific tile.
    /// </summary>
    Task<Stream?> GetTileStreamAsync(string id, int zoom, int x, int y, CancellationToken ct);

    /// <summary>
    /// Deletes an image and all its associated files.
    /// </summary>
    Task DeleteAsync(string id, CancellationToken ct);

    /// <summary>
    /// Gets the base URL for accessing storage via HTTP.
    /// </summary>
    string GetBaseUrl();
}

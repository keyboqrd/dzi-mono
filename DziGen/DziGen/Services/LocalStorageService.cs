using DziGen.Services.Interfaces;

namespace DziGen.Services;

/// <summary>
/// Local file system implementation of IStorageService.
/// Stores files in a configurable storage directory.
/// </summary>
public class LocalStorageService : IStorageService, IDisposable
{
    private readonly string _storagePath;
    private readonly string _baseUrl;
    private readonly IWebHostEnvironment _environment;
    private bool _disposed;

    public LocalStorageService(IWebHostEnvironment environment, IConfiguration config)
    {
        _environment = environment;
        _storagePath = config["Storage:LocalPath"] ?? Path.Combine(environment.ContentRootPath, "storage");
        _baseUrl = config["Storage:BaseUrl"] ?? "/storage";

        // Ensure storage directory exists
        Directory.CreateDirectory(_storagePath);
    }

    public async Task<string> SaveOriginalAsync(Stream stream, string fileName, CancellationToken ct)
        => await SaveOriginalAsync(stream, fileName, Guid.NewGuid().ToString(), ct);

    public async Task<string> SaveOriginalAsync(Stream stream, string fileName, string id, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        Directory.CreateDirectory(imageDir);

        var extension = Path.GetExtension(fileName);
        var originalPath = Path.Combine(imageDir, $"original{extension}");

        await using var fileStream = File.Create(originalPath);
        await stream.CopyToAsync(fileStream, ct);

        return id;
    }

    public async Task<string> GetOriginalPathAsync(string id, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        if (!Directory.Exists(imageDir))
            throw new FileNotFoundException($"Image directory not found for id: {id}");

        var originalFile = Directory.GetFiles(imageDir, "original.*").FirstOrDefault();
        if (originalFile == null)
            throw new FileNotFoundException($"Original file not found for id: {id}");

        return originalFile;
    }

    public async Task SaveTileAsync(string id, int zoom, int x, int y, byte[] data, CancellationToken ct)
    {
        var tileDir = GetTileDirectory(id, zoom);
        Directory.CreateDirectory(tileDir);

        var filePath = Path.Combine(tileDir, $"{x}_{y}.jpg");
        await File.WriteAllBytesAsync(filePath, data, ct);
    }

    public async Task<string> GetTilePathAsync(string id, int zoom, int x, int y, CancellationToken ct)
    {
        var tilePath = Path.Combine(GetTileDirectory(id, zoom), $"{x}_{y}.jpg");
        if (!File.Exists(tilePath))
            throw new FileNotFoundException($"Tile not found: {id}/{zoom}/{x}_{y}.jpg");

        return tilePath;
    }

    public async Task<string> GetDziPathAsync(string id, CancellationToken ct)
    {
        var dziPath = Path.Combine(GetImageDirectory(id), "dzi.dzi");
        if (!File.Exists(dziPath))
            throw new FileNotFoundException($"DZI file not found for id: {id}");

        return dziPath;
    }

    public async Task SaveDziAsync(string id, string dziXml, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        Directory.CreateDirectory(imageDir);

        var dziPath = Path.Combine(imageDir, "dzi.dzi");
        await File.WriteAllTextAsync(dziPath, dziXml, ct);
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        return Directory.Exists(imageDir);
    }

    public async Task<byte[]?> GetThumbnailAsync(string id, CancellationToken ct)
    {
        var thumbnailPath = Path.Combine(GetImageDirectory(id), "thumbnail.jpg");
        if (!File.Exists(thumbnailPath))
            return null;

        return await File.ReadAllBytesAsync(thumbnailPath, ct);
    }

    public async Task SaveThumbnailAsync(string id, byte[] thumbnailData, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        Directory.CreateDirectory(imageDir);

        var thumbnailPath = Path.Combine(imageDir, "thumbnail.jpg");
        await File.WriteAllBytesAsync(thumbnailPath, thumbnailData, ct);
    }

    public async Task<Stream?> GetTileStreamAsync(string id, int zoom, int x, int y, CancellationToken ct)
    {
        var tilePath = Path.Combine(GetTileDirectory(id, zoom), $"{x}_{y}.jpg");
        if (!File.Exists(tilePath))
            return null;

        return File.OpenRead(tilePath);
    }

    public async Task DeleteAsync(string id, CancellationToken ct)
    {
        var imageDir = GetImageDirectory(id);
        if (Directory.Exists(imageDir))
        {
            Directory.Delete(imageDir, recursive: true);
        }
    }

    public string GetBaseUrl() => _baseUrl;

    private string GetImageDirectory(string id) => Path.Combine(_storagePath, id);

    private string GetTileDirectory(string id, int zoom) =>
        Path.Combine(_storagePath, id, "dzi_files", zoom.ToString());

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}

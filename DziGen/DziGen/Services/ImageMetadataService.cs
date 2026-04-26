using DziGen.Models;
using System.Collections.Concurrent;

namespace DziGen.Services;

/// <summary>
/// Service for managing image metadata persistence.
/// Stores metadata in a JSON file for simplicity, can be migrated to a database later.
/// </summary>
public interface IImageMetadataService
{
    Task AddImageAsync(ImageInfo info, CancellationToken ct);
    Task<ImageInfo?> GetImageAsync(string id, CancellationToken ct);
    Task<IEnumerable<ImageInfo>> GetAllImagesAsync(CancellationToken ct);
    Task RemoveImageAsync(string id, CancellationToken ct);
}

public class ImageMetadataService : IImageMetadataService
{
    private readonly string _metadataPath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private ConcurrentDictionary<string, ImageInfo> _cache = new();

    public ImageMetadataService(IConfiguration config, IWebHostEnvironment environment)
    {
        var storagePath = config["Storage:LocalPath"] ?? Path.Combine(environment.ContentRootPath, "storage");
        _metadataPath = Path.Combine(storagePath, "images.json");

        // Ensure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(_metadataPath)!);

        // Load existing metadata
        LoadMetadata();
    }

    private void LoadMetadata()
    {
        if (File.Exists(_metadataPath))
        {
            try
            {
                var json = File.ReadAllText(_metadataPath);
                var images = System.Text.Json.JsonSerializer.Deserialize(json, AppJsonSerializerContext.Default.ListImageInfo)
                    ?? new List<ImageInfo>();
                _cache = new ConcurrentDictionary<string, ImageInfo>(
                    images.ToDictionary(i => i.Id, i => i));
            }
            catch (Exception)
            {
                // If metadata is corrupted, start fresh
                _cache = new ConcurrentDictionary<string, ImageInfo>();
            }
        }
    }

    private async Task SaveMetadataAsync()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(_cache.Values.ToList(), AppJsonSerializerContext.Default.ListImageInfo);
        await File.WriteAllTextAsync(_metadataPath, json);
    }

    public async Task AddImageAsync(ImageInfo info, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            _cache.AddOrUpdate(info.Id, info, (_, _) => info);
            await SaveMetadataAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<ImageInfo?> GetImageAsync(string id, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            LoadMetadata(); // Reload to ensure we have latest
            _cache.TryGetValue(id, out var info);
            return info;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IEnumerable<ImageInfo>> GetAllImagesAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            LoadMetadata(); // Reload to ensure we have latest
            return _cache.Values.OrderByDescending(i => i.UploadDate).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task RemoveImageAsync(string id, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            _cache.TryRemove(id, out _);
            await SaveMetadataAsync();
        }
        finally
        {
            _lock.Release();
        }
    }
}

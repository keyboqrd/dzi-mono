using DziGen.Models;
using System.Collections.Concurrent;

namespace DziGen.Services;

/// <summary>
/// In-memory progress tracking for tile generation jobs.
/// </summary>
public interface IProgressTracker
{
    void StartTracking(string imageId, int totalZoomLevels, int totalTiles);
    void UpdateProgress(string imageId, int progressPercent, int? currentZoomLevel = null, int tilesGenerated = 0);
    void Complete(string imageId);
    void Fail(string imageId, string errorMessage);
    TileGenerationStatus? GetStatus(string imageId);
    IEnumerable<string> GetAllImageIds();
    void Remove(string imageId);
}

public class ProgressTracker : IProgressTracker
{
    private readonly ConcurrentDictionary<string, TileGenerationStatus> _statuses = new();

    public void StartTracking(string imageId, int totalZoomLevels, int totalTiles)
    {
        var status = new TileGenerationStatus(
            ImageId: imageId,
            Status: "Processing",
            ProgressPercent: 0,
            CurrentZoomLevel: null,
            TotalZoomLevels: totalZoomLevels,
            TilesGenerated: 0,
            TotalTiles: totalTiles
        );
        _statuses.AddOrUpdate(imageId, status, (_, _) => status);
    }

    public void UpdateProgress(string imageId, int progressPercent, int? currentZoomLevel = null, int tilesGenerated = 0)
    {
        if (_statuses.TryGetValue(imageId, out var existing))
        {
            var updated = existing with
            {
                ProgressPercent = progressPercent,
                CurrentZoomLevel = currentZoomLevel,
                TilesGenerated = tilesGenerated
            };
            _statuses.AddOrUpdate(imageId, updated, (_, _) => updated);
        }
    }

    public void Complete(string imageId)
    {
        if (_statuses.TryGetValue(imageId, out var existing))
        {
            var updated = existing with
            {
                Status = "Completed",
                ProgressPercent = 100,
                TilesGenerated = existing.TotalTiles
            };
            _statuses.AddOrUpdate(imageId, updated, (_, _) => updated);
        }
    }

    public void Fail(string imageId, string errorMessage)
    {
        var status = new TileGenerationStatus(
            ImageId: imageId,
            Status: "Failed",
            ProgressPercent: 0,
            CurrentZoomLevel: null,
            TotalZoomLevels: 0,
            TilesGenerated: 0,
            TotalTiles: 0,
            ErrorMessage: errorMessage
        );
        _statuses.AddOrUpdate(imageId, status, (_, _) => status);
    }

    public TileGenerationStatus? GetStatus(string imageId)
    {
        _statuses.TryGetValue(imageId, out var status);
        return status;
    }

    public IEnumerable<string> GetAllImageIds() => _statuses.Keys;

    public void Remove(string imageId)
    {
        _statuses.TryRemove(imageId, out _);
    }
}

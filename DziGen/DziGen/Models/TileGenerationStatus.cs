namespace DziGen.Models;

/// <summary>
/// Status of tile generation for an image.
/// </summary>
public record TileGenerationStatus(
    string ImageId,
    string Status,  // "Queued", "Processing", "Completed", "Failed"
    int ProgressPercent,
    int? CurrentZoomLevel,
    int TotalZoomLevels,
    int TilesGenerated,
    int TotalTiles,
    string? ErrorMessage = null
);

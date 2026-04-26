namespace DziGen.Models;

/// <summary>
/// Image metadata for gallery listing.
/// </summary>
public record ImageInfo(
    string Id,
    string FileName,
    long FileSize,
    int Width,
    int Height,
    DateTime UploadDate,
    DateTime? GenerationCompletedDate,
    string ThumbnailUrl,
    string DziUrl
);

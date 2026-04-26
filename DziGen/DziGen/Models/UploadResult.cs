namespace DziGen.Models;

/// <summary>
/// Result returned after uploading an image.
/// </summary>
public record UploadResult(
    string Id,
    string FileName,
    long FileSize,
    string ContentType,
    DateTime UploadDate
);

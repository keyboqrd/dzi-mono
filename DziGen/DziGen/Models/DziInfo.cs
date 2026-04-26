namespace DziGen.Models;

/// <summary>
/// DZI descriptor information.
/// </summary>
public record DziInfoResponse(
    int Width,
    int Height,
    int TileSize,
    string Format,
    string Xml
);

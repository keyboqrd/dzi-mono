using DziGen.Services.Interfaces;
using NetVips;
using static NetVips.Enums;

namespace DziGen.Services;

/// <summary>
/// LibVips implementation of ITileGenerator for DZI tile generation.
/// </summary>
public class LibVipsTileGenerator : ITileGenerator
{
    private readonly ILogger<LibVipsTileGenerator> _logger;

    public LibVipsTileGenerator(ILogger<LibVipsTileGenerator> logger)
    {
        _logger = logger;
        // NetVips.Native binaries are bundled with the package
        // Initialization is automatic on first use in NetVips 3.x
    }

    public async Task<DziInfo> GenerateTilesAsync(
        string inputPath,
        string outputPath,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            _logger.LogInformation("Starting DZI tile generation for {InputPath}", inputPath);

            // Load the image
            using var image = Image.NewFromFile(inputPath, access: Access.Sequential);

            var width = image.Width;
            var height = image.Height;
            var tileSize = 1024; // Custom DZI tile size
            var format = "jpg";

            _logger.LogInformation("Image dimensions: {Width}x{Height}", width, height);

            // Calculate number of zoom levels
            var maxDimension = Math.Max(width, height);
            var zoomLevels = (int)Math.Ceiling(Math.Log2(maxDimension / (double)tileSize)) + 1;

            _logger.LogInformation("Zoom levels: {ZoomLevels}", zoomLevels);

            // Generate DZI XML
            var dziXml = GenerateDziXml(width, height, tileSize, format, zoomLevels);

            // Save DZI file
            var dziPath = Path.Combine(outputPath, "dzi.dzi");
            Directory.CreateDirectory(outputPath);
            File.WriteAllText(dziPath, dziXml);

            // Generate tiles using vips dzsave directly to final location
            // Dzsave creates <basename>_files/ folder, so we use "dzi" to get "dzi_files/"
            var tilesBasePath = Path.Combine(outputPath, "dzi");

            image.Dzsave(tilesBasePath,
                tileSize: tileSize,
                overlap: 1,
                container: ForeignDzContainer.Fs);

            // Rename .jpeg files to .jpg for consistency
            var tilesDir = Path.Combine(outputPath, "dzi_files");
            if (Directory.Exists(tilesDir))
            {
                foreach (var zoomDir in Directory.GetDirectories(tilesDir))
                {
                    foreach (var file in Directory.GetFiles(zoomDir, "*.jpeg"))
                    {
                        var newFile = Path.ChangeExtension(file, ".jpg");
                        File.Move(file, newFile, overwrite: true);
                    }
                }
            }

            // Remove the extra .dzi file created by dzsave (we generate our own)
            var extraDzi = Path.Combine(outputPath, "dzi.dzi");
            if (File.Exists(extraDzi))
            {
                File.Delete(extraDzi);
            }

            // Count actual tiles generated for accurate progress
            var tilesGenerated = 0;
            var currentZoom = 0;

            if (Directory.Exists(tilesDir))
            {
                var tileDirectories = Directory.GetDirectories(tilesDir);
                foreach (var dir in tileDirectories)
                {
                    var dirName = Path.GetFileName(dir);
                    if (int.TryParse(dirName, out var zoom))
                    {
                        currentZoom = Math.Max(currentZoom, zoom);
                        tilesGenerated += Directory.GetFiles(dir).Length;
                    }
                }
            }

            progress?.Report(100);

            _logger.LogInformation("Tile generation complete. Generated {Tiles} tiles in {ZoomLevels} zoom levels",
                tilesGenerated, zoomLevels);

            return new DziInfo(width, height, tileSize, format, dziXml);
        }, ct);
    }

    public async Task<byte[]> GenerateThumbnailAsync(
        string inputPath,
        int maxWidth = 400,
        int maxHeight = 300,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            using var image = Image.NewFromFile(inputPath, access: Access.Sequential);

            // Calculate thumbnail dimensions while preserving aspect ratio
            var scale = Math.Min(
                (double)maxWidth / image.Width,
                (double)maxHeight / image.Height
            );

            var newWidth = (int)(image.Width * scale);
            var newHeight = (int)(image.Height * scale);

            // Resize and convert to JPEG
            using var thumbnail = image.Resize(scale, kernel: Kernel.Lanczos3);
            var output = thumbnail.JpegsaveBuffer(q: 85);

            _logger.LogInformation("Generated thumbnail: {Width}x{Height}", newWidth, newHeight);

            return output;
        }, ct);
    }

    private static string GenerateDziXml(int width, int height, int tileSize, string format, int zoomLevels)
    {
        // DZI specification: https://openseadragon.github.io/docs-image-urls/
        // Default: DZI named "dzi.dzi" expects tiles in "dzi_files/" folder
        // No Filename attribute needed - uses default behavior

        var ns = "http://schemas.microsoft.com/deepzoom/2008";

        var xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <Image xmlns="{ns}"
                   Format="{format}"
                   ServerFormat="Default"
                   TileSize="{tileSize}"
                   Overlap="1">
              <Size Width="{width}" Height="{height}"/>
            </Image>
            """;

        return xml;
    }
}

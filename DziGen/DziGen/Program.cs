using System.Text.Json;
using System.Text.Json.Serialization;
using DziGen.Hubs;
using DziGen.Models;
using DziGen.Services;
using DziGen.Services.Interfaces;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateSlimBuilder(args);

// Configure JSON serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Configure form options for large file uploads
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = 5368709120; // 5 GB
});

builder.Services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.MaxRequestBodySize = int.MaxValue; // if don't set default value is: 30 MB
});

// Register services
builder.Services.AddSingleton<IStorageService, LocalStorageService>();
builder.Services.AddSingleton<ITileGenerator, LibVipsTileGenerator>();
builder.Services.AddSingleton<IProgressTracker, ProgressTracker>();
builder.Services.AddSingleton<IImageMetadataService, ImageMetadataService>();

// Add SignalR with AOT-compatible JSON
builder.Services.Configure<JsonHubProtocolOptions>(options =>
{
    options.PayloadSerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});
builder.Services.AddSignalR();

// Add CORS
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Add response compression
builder.Services.AddResponseCompression();

var app = builder.Build();

// Use response compression
app.UseResponseCompression();

// Use CORS
app.UseCors();

// Configure static files for serving tiles and originals
app.UseStaticFiles(); // Default wwwroot

// Serve tiles from storage directory
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "storage")),
    RequestPath = "/storage",
    OnPrepareResponse = ctx =>
    {
        // Cache tiles for 1 year (they're immutable)
        ctx.Context.Response.Headers.Append("Cache-Control", "public, max-age=31536000");
    }
});

// Map SignalR hub
app.MapHub<TileGenerationHub>("/hubs/progress");

// Serve DZI tiles from storage - OSD requests {dzi-url}_files/{z}/{x}_{y}.jpg
app.MapGet("/api/images/{imageId}/dzi_files/{zoom}/{fileName}", async (
    string imageId,
    int zoom,
    string fileName,
    IWebHostEnvironment env) =>
{
    var filePath = Path.Combine(env.ContentRootPath, "storage", imageId, "dzi_files", zoom.ToString(), fileName);

    if (!File.Exists(filePath))
    {
        return Results.NotFound();
    }

    return Results.File(filePath, "image/jpeg");
});

// API endpoints
var api = app.MapGroup("/api");

// POST /api/upload - Upload image
api.MapPost("/upload", async (
    HttpRequest request,
    IStorageService storage,
    ITileGenerator generator,
    IProgressTracker progressTracker,
    IImageMetadataService metadata,
    IHubContext<TileGenerationHub> hub,
    ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("Upload");
    var form = await request.ReadFormAsync();
    var file = form.Files.FirstOrDefault();

    if (file == null || file.Length == 0)
    {
        return Results.BadRequest("No file uploaded");
    }

    // Validate file extension
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".tiff", ".tif", ".bmp", ".webp" };
    if (!allowedExtensions.Contains(extension))
    {
        return Results.BadRequest($"Invalid file type. Allowed: {string.Join(", ", allowedExtensions)}");
    }

    // Save original (use client-provided imageId if present, to avoid SignalR group join race)
    var clientId = request.Query["imageId"].ToString();
    var id = string.IsNullOrWhiteSpace(clientId)
        ? await storage.SaveOriginalAsync(file.OpenReadStream(), file.FileName, CancellationToken.None)
        : await storage.SaveOriginalAsync(file.OpenReadStream(), file.FileName, clientId, CancellationToken.None);

    // Get the path to the saved original
    var originalPath = await storage.GetOriginalPathAsync(id, CancellationToken.None);

    // Create initial metadata record (without dimensions yet)
    var uploadResult = new UploadResult(
        id,
        file.FileName,
        file.Length,
        file.ContentType,
        DateTime.UtcNow
    );

    // Start tracking progress
    progressTracker.StartTracking(id, 0, 0);

    // Broadcast upload complete
    await SendProgressAsync(hub, $"image:{id}", new ProgressMessage(id, "UploadComplete", 100, null, 0, 0, 0));

    // Start tile generation in background
    _ = Task.Run(async () =>
    {
        try
        {
            logger.LogInformation("Starting tile generation for image {ImageId}", id);

            // Generate thumbnail first
            logger.LogInformation("Generating thumbnail for {ImageId}", id);
            var thumbnailData = await generator.GenerateThumbnailAsync(originalPath);
            await storage.SaveThumbnailAsync(id, thumbnailData, CancellationToken.None);

            // Broadcast that tile generation is starting
            await SendProgressAsync(hub, $"image:{id}", new ProgressMessage(id, "Processing", 0, null, 0, 0, 0));

            // Generate tiles
            logger.LogInformation("Generating tiles for {ImageId}", id);
            var progress = new Progress<int>(progress =>
            {
                progressTracker.UpdateProgress(id, progress);
            });
            var dziInfo = await generator.GenerateTilesAsync(
                originalPath,
                Path.GetDirectoryName(originalPath)!,
                progress);

            // Save DZI
            await storage.SaveDziAsync(id, dziInfo.DziXml, CancellationToken.None);

            // Mark as complete
            progressTracker.Complete(id);

            // Update metadata with dimensions
            var imageInfo = new ImageInfo(
                id,
                file.FileName,
                file.Length,
                dziInfo.Width,
                dziInfo.Height,
                uploadResult.UploadDate,
                DateTime.UtcNow,
                $"/api/images/{id}/thumbnail",
                $"/api/images/{id}/dzi"
            );
            await metadata.AddImageAsync(imageInfo, CancellationToken.None);

            // Broadcast completion
            await SendProgressAsync(hub, $"image:{id}", new ProgressMessage(id, "Completed", 100, null, 0, dziInfo.Width * dziInfo.Height, dziInfo.Width * dziInfo.Height));

            logger.LogInformation("Tile generation complete for image {ImageId}", id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tile generation failed for image {ImageId}", id);
            progressTracker.Fail(id, ex.Message);

            await SendProgressAsync(hub, $"image:{id}", new ProgressMessage(id, "Failed", 0, null, 0, 0, 0, ex.Message));
        }
    });

    return Results.Ok(uploadResult);
})
.DisableAntiforgery();

static async Task SendProgressAsync(IHubContext<TileGenerationHub> hub, string groupName, ProgressMessage message)
{
    await hub.Clients.Group(groupName).SendAsync("ReceiveProgress", message);
}

// GET /api/images - List all images
api.MapGet("/images", async (IImageMetadataService metadata) =>
{
    var images = await metadata.GetAllImagesAsync(CancellationToken.None);
    return Results.Ok(images);
});

// GET /api/images/{id} - Get single image metadata
api.MapGet("/images/{id}", async (
    string id,
    IImageMetadataService metadata,
    IStorageService storage) =>
{
    var image = await metadata.GetImageAsync(id, CancellationToken.None);
    if (image == null)
    {
        return Results.NotFound();
    }
    return Results.Ok(image);
});

// GET /api/images/{id}/status - Get generation status
api.MapGet("/images/{id}/status", async (
    string id,
    IProgressTracker progressTracker,
    IImageMetadataService metadata) =>
{
    var status = progressTracker.GetStatus(id);
    if (status == null)
    {
        // Check if image exists in metadata (completed but not tracked)
        var image = await metadata.GetImageAsync(id, CancellationToken.None);
        if (image != null)
        {
            status = new TileGenerationStatus(
                id,
                "Completed",
                100,
                null,
                0,
                0,
                0
            );
        }
        else
        {
            return Results.NotFound();
        }
    }
    return Results.Ok(status);
});

// GET /api/images/{id}/dzi - Get DZI XML
api.MapGet("/images/{id}/dzi", async (
    string id,
    IStorageService storage) =>
{
    var exists = await storage.ExistsAsync(id, CancellationToken.None);
    if (!exists)
    {
        return Results.NotFound();
    }

    try
    {
        var dziPath = await storage.GetDziPathAsync(id, CancellationToken.None);
        var dziXml = await File.ReadAllTextAsync(dziPath);
        return Results.Content(dziXml, "application/xml");
    }
    catch (FileNotFoundException)
    {
        return Results.NotFound("DZI file not found");
    }
});

// GET /api/images/{id}/tiles/{z}/{x}_{y}.jpg - Serve individual tile
api.MapGet("/images/{id}/tiles/{zoom:int}/{x:int}_{y:int}.jpg", async (
    string id,
    int zoom,
    int x,
    int y,
    IStorageService storage) =>
{
    try
    {
        var stream = await storage.GetTileStreamAsync(id, zoom, x, y, CancellationToken.None);
        if (stream == null)
        {
            return Results.NotFound();
        }
        return Results.Stream(stream, "image/jpeg");
    }
    catch (FileNotFoundException)
    {
        return Results.NotFound();
    }
});

// GET /api/images/{id}/thumbnail - Serve thumbnail
api.MapGet("/images/{id}/thumbnail", async (
    string id,
    IStorageService storage) =>
{
    var thumbnail = await storage.GetThumbnailAsync(id, CancellationToken.None);
    if (thumbnail == null)
    {
        return Results.NotFound();
    }
    return Results.File(thumbnail, "image/jpeg");
});

// DELETE /api/images/{id} - Delete image
api.MapDelete("/images/{id}", async (
    string id,
    IStorageService storage,
    IImageMetadataService metadata) =>
{
    var exists = await storage.ExistsAsync(id, CancellationToken.None);
    if (!exists)
    {
        return Results.NotFound();
    }

    await storage.DeleteAsync(id, CancellationToken.None);
    await metadata.RemoveImageAsync(id, CancellationToken.None);

    return Results.NoContent();
});

app.Run();

[JsonSerializable(typeof(UploadResult))]
[JsonSerializable(typeof(ImageInfo))]
[JsonSerializable(typeof(ImageInfo[]))]
[JsonSerializable(typeof(List<ImageInfo>))]
[JsonSerializable(typeof(IEnumerable<ImageInfo>))]
[JsonSerializable(typeof(TileGenerationStatus))]
[JsonSerializable(typeof(DziInfoResponse))]
[JsonSerializable(typeof(ProgressMessage))]
[JsonSerializable(typeof(string))]
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}


using Microsoft.AspNetCore.SignalR;

namespace DziGen.Hubs;

/// <summary>
/// SignalR hub for broadcasting tile generation progress to clients.
/// </summary>
public class TileGenerationHub : Hub
{
    private readonly ILogger<TileGenerationHub> _logger;

    public TileGenerationHub(ILogger<TileGenerationHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Called when a client connects to the hub.
    /// If the client passed ?imageId=X in the connection URL,
    /// automatically join that image's progress group.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var imageId = Context.GetHttpContext()?.Request.Query["imageId"].ToString();
        if (!string.IsNullOrEmpty(imageId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"image:{imageId}");
            _logger.LogDebug("Client {ConnectionId} auto-joined group image:{ImageId}", Context.ConnectionId, imageId);
        }

        await base.OnConnectedAsync();
    }
}

/// <summary>
/// Progress message sent to clients via SignalR.
/// </summary>
public record ProgressMessage(
    string ImageId,
    string Status,
    int ProgressPercent,
    int? CurrentZoomLevel,
    int TotalZoomLevels,
    int TilesGenerated,
    int TotalTiles,
    string? ErrorMessage = null
);

using Web.Services;

namespace Web.Endpoints;

/// <summary>
/// Minimal-API-Routen für eingehende Demo-Webhooks.
/// </summary>
internal static class WebhookEndpoints
{
    /// <summary>
    /// Registriert Webhook-Spielplatz-Endpoints, die echte Aktionen bewusst in Approvals umwandeln.
    /// </summary>
    public static void MapWebhookEndpoints(this WebApplication app)
    {
        app.MapPost("/webhooks/file-event", (FileWebhookRequest request, ApprovalStore store, IPlaygroundLogger logger) =>
        {
            logger.Information($"Webhook empfangen: {request.EventType} {request.Path}");
            var approval = store.Create(
                title: $"Webhook: {request.EventType} für {request.Path}",
                details: $"Dry-Run-Aktion: Agent dürfte Datei `{request.Path}` analysieren, wartet aber auf Freigabe.");

            return Results.Accepted($"/api/approvals/{approval.Id}", new
            {
                received = true,
                approval
            });
        });
    }
}

/// <summary>
/// Request-Body für simulierte Datei-Events.
/// </summary>
internal sealed record FileWebhookRequest(string EventType, string Path);

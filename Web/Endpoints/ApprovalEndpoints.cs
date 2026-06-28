using Web.Services;

namespace Web.Endpoints;

/// <summary>
/// Minimal-API-Routen für die explizite Human-in-the-loop-Approval-Demo.
/// </summary>
internal static class ApprovalEndpoints
{
    /// <summary>
    /// Registriert Human-in-the-loop-Endpoints zum Erstellen und Entscheiden von Approvals.
    /// </summary>
    public static void MapApprovalEndpoints(this WebApplication app)
    {
        app.MapPost("/api/approvals", (ApprovalCreateRequest request, ApprovalStore store, IPlaygroundLogger logger) =>
        {
            logger.Information($"Approval angelegt: {request.Title}");
            var approval = store.Create(request.Title, request.Details);
            return Results.Created($"/api/approvals/{approval.Id}", approval);
        });

        app.MapGet("/api/approvals", (ApprovalStore store) => Results.Ok(store.List()));

        app.MapPost("/api/approvals/{id:guid}/approve", (Guid id, ApprovalStore store, IPlaygroundLogger logger) =>
        {
            logger.Information($"Approval freigegeben: {id}");
            var approval = store.Decide(id, ApprovalStatus.Approved);
            return approval is null ? Results.NotFound() : Results.Ok(approval);
        });

        app.MapPost("/api/approvals/{id:guid}/reject", (Guid id, ApprovalStore store, IPlaygroundLogger logger) =>
        {
            logger.Information($"Approval abgelehnt: {id}");
            var approval = store.Decide(id, ApprovalStatus.Rejected);
            return approval is null ? Results.NotFound() : Results.Ok(approval);
        });
    }
}

/// <summary>
/// Request-Body zum Anlegen einer Approval-Anfrage.
/// </summary>
internal sealed record ApprovalCreateRequest(string Title, string Details);

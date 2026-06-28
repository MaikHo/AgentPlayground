using System.Text.Json;
using Web.Services;

namespace Web.Endpoints;

/// <summary>
/// Minimal-API-Routen für Agent-Loop, Workflow, Structured Output, ApprovalRequired und RAG.
/// </summary>
internal static class AgentEndpoints
{
    /// <summary>
    /// Registriert die Agent-Demo-Endpoints für JSON und SSE.
    /// </summary>
    public static void MapAgentEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTimeOffset.Now }));

        app.MapPost("/demo/loop", async (ChatRequest request, WebAgentRunner runner, IPlaygroundLogger logger) =>
        {
            try
            {
                var trace = await runner.RunLoopDemoAsync(request.Message);
                return Results.Ok(trace);
            }
            catch (Exception exception)
            {
                logger.Error("POST /demo/loop fehlgeschlagen.", exception);
                return Results.Problem("Loop-Demo fehlgeschlagen.");
            }
        });

        app.MapGet("/demo/loop/stream", async (string message, string? sessionId, WebAgentRunner runner, HttpContext context) =>
        {
            context.Response.Headers.ContentType = "text/event-stream";
            var events = runner.StreamLoopDemoAsync(message, sessionId, context.RequestAborted);

            // Minimal-API hat hier keinen eigenen SSE-Helper. Deshalb schreibt der
            // Endpoint das EventSource-Protokoll direkt in den Response-Stream.
            await foreach (var item in events.ReadAllAsync(context.RequestAborted))
            {
                await context.Response.WriteAsync($"event: {item.Type}\n", context.RequestAborted);
                await context.Response.WriteAsync($"data: {JsonSerializer.Serialize(item.Message)}\n\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            }
        });

        app.MapPost("/demo/workflow", async (WebAgentRunner runner, IPlaygroundLogger logger) =>
        {
            try
            {
                var result = await runner.RunWorkflowDemoAsync();
                return Results.Ok(new { result });
            }
            catch (Exception exception)
            {
                logger.Error("POST /demo/workflow fehlgeschlagen.", exception);
                return Results.Problem("Workflow-Demo fehlgeschlagen.");
            }
        });

        app.MapPost("/demo/filebuddy/structured", async (ChatRequest request, WebAgentRunner runner, IPlaygroundLogger logger) =>
        {
            try
            {
                return Results.Ok(await runner.RunStructuredFileBuddyAsync(request.Message));
            }
            catch (Exception exception)
            {
                logger.Error("POST /demo/filebuddy/structured fehlgeschlagen.", exception);
                return Results.Problem("Structured FileBuddy fehlgeschlagen.");
            }
        });

        app.MapPost("/demo/approval-required", async (ApprovalDemoRequest request, WebAgentRunner runner, IPlaygroundLogger logger) =>
        {
            try
            {
                return Results.Ok(await runner.RunApprovalRequiredAsync(request.Approve));
            }
            catch (Exception exception)
            {
                logger.Error("POST /demo/approval-required fehlgeschlagen.", exception);
                return Results.Problem("ApprovalRequired-Demo fehlgeschlagen.");
            }
        });

        app.MapPost("/demo/rag", async (ChatRequest request, WebAgentRunner runner, IPlaygroundLogger logger) =>
        {
            try
            {
                return Results.Ok(await runner.RunLocalRagAsync(request.Message));
            }
            catch (Exception exception)
            {
                logger.Error("POST /demo/rag fehlgeschlagen.", exception);
                return Results.Problem("Lokale RAG-Demo fehlgeschlagen.");
            }
        });
    }
}

/// <summary>
/// Einfacher Request-Body für textbasierte Agent-Demos.
/// </summary>
internal sealed record ChatRequest(string Message);

/// <summary>
/// Request-Body für die ApprovalRequired-Demo mit automatischer Entscheidung.
/// </summary>
internal sealed record ApprovalDemoRequest(bool Approve);

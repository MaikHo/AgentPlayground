using System.Threading.Channels;
using Microsoft.Agents.AI;

namespace Web.Services;

/// <summary>
/// Schlanke Fassade für Agent-Ausführungen der Minimal-API-Endpunkte und Blazor-UI.
/// </summary>
internal sealed class WebAgentRunner
{
    private readonly WebLoopRunner loopRunner;
    private readonly WebWorkflowRunner workflowRunner;
    private readonly WebAdvancedDemoRunner advancedDemoRunner;

    /// <summary>
    /// Verdrahtet die spezialisierten Web-Runner hinter einer stabilen Endpoint-API.
    /// </summary>
    public WebAgentRunner(
        WebLoopRunner loopRunner,
        WebWorkflowRunner workflowRunner,
        WebAdvancedDemoRunner advancedDemoRunner)
    {
        this.loopRunner = loopRunner;
        this.workflowRunner = workflowRunner;
        this.advancedDemoRunner = advancedDemoRunner;
    }

    /// <summary>
    /// Führt die Loop-Demo einmalig aus und liefert einen vollständigen Trace zurück.
    /// </summary>
    public Task<AgentLoopTrace> RunLoopDemoAsync(string message) =>
        loopRunner.RunLoopDemoAsync(message);

    /// <summary>
    /// Führt einen Terminal-Turn mit wiederverwendbarer Agent-Session aus.
    /// </summary>
    public Task<TerminalTurnResult> RunTerminalTurnAsync(
        string? sessionId,
        string message,
        CancellationToken cancellationToken) =>
        loopRunner.RunTerminalTurnAsync(sessionId, message, cancellationToken);

    /// <summary>
    /// Streamt den Loop-Demo-Fortschritt als Server-Sent Events.
    /// </summary>
    public ChannelReader<AgentStreamEvent> StreamLoopDemoAsync(
        string message,
        string? sessionId,
        CancellationToken cancellationToken) =>
        loopRunner.StreamLoopDemoAsync(message, sessionId, cancellationToken);

    /// <summary>
    /// Führt den Scanner/Reviewer-Webworkflow aus und gibt alle Agententexte zusammen zurück.
    /// </summary>
    public Task<string> RunWorkflowDemoAsync() =>
        workflowRunner.RunWorkflowDemoAsync();

    /// <summary>
    /// Führt den Structured-Output-Datei-Buddy für die Web-UI aus.
    /// </summary>
    public Task<FileBuddyPlan> RunStructuredFileBuddyAsync(string message) =>
        advancedDemoRunner.RunStructuredFileBuddyAsync(message);

    /// <summary>
    /// Führt den ApprovalRequired-Demo-Flow mit optionaler automatischer Entscheidung aus.
    /// </summary>
    public Task<ApprovalFlowResult> RunApprovalRequiredAsync(bool approve) =>
        advancedDemoRunner.RunApprovalRequiredAsync(approve);

    /// <summary>
    /// Führt eine lokale Repo-RAG-Frage aus und liefert Antwort plus Suchtreffer.
    /// </summary>
    public Task<object> RunLocalRagAsync(string question) =>
        advancedDemoRunner.RunLocalRagAsync(question);
}

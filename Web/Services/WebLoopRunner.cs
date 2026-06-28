using System.Threading.Channels;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Web.Services;

/// <summary>
/// Kapselt Web-Loop, SSE-Ausgabe und terminalartige Session-Memory-Turns.
/// </summary>
internal sealed class WebLoopRunner
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly TerminalSessionMemory terminalSessionMemory;
    private readonly PromptLoader promptLoader;
    private readonly AgentTracePrinter tracePrinter;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Loop-Runner mit Agent-Factory, Uhrzeit-Tool, Session-Memory und Trace-Ausgabe.
    /// </summary>
    public WebLoopRunner(
        AgentClientFactory clientFactory,
        PlaygroundTools tools,
        TerminalSessionMemory terminalSessionMemory,
        PromptLoader promptLoader,
        AgentTracePrinter tracePrinter,
        IPlaygroundLogger logger)
    {
        this.clientFactory = clientFactory;
        this.tools = tools;
        this.terminalSessionMemory = terminalSessionMemory;
        this.promptLoader = promptLoader;
        this.tracePrinter = tracePrinter;
        this.logger = logger;
    }

    /// <summary>
    /// Führt die Loop-Demo einmalig aus und liefert einen vollständigen Trace zurück.
    /// </summary>
    public async Task<AgentLoopTrace> RunLoopDemoAsync(string message)
    {
        logger.Debug("Web Loop-Demo wird ausgeführt.");
        var agent = CreateLoopInspector();
        var session = await agent.CreateSessionAsync();
        var response = await agent.RunAsync(message, session);

        return tracePrinter.CreateTrace(response);
    }

    /// <summary>
    /// Führt einen Terminal-Turn mit wiederverwendbarer Agent-Session aus.
    /// </summary>
    public async Task<TerminalTurnResult> RunTerminalTurnAsync(
        string? sessionId,
        string message,
        CancellationToken cancellationToken)
    {
        logger.Debug("Web Terminal-Turn wird mit Session-Memory ausgeführt.");
        var state = await terminalSessionMemory.GetOrCreateAsync(sessionId, CreateLoopInspector, cancellationToken);
        var response = await state.Agent.RunAsync(message, state.Session);
        var serializedSession = await terminalSessionMemory.SerializeAsync(state, cancellationToken);

        return new TerminalTurnResult(
            state.SessionId,
            tracePrinter.CreateTrace(response),
            serializedSession);
    }

    /// <summary>
    /// Streamt den Loop-Demo-Fortschritt als Server-Sent Events.
    /// </summary>
    public ChannelReader<AgentStreamEvent> StreamLoopDemoAsync(
        string message,
        string? sessionId,
        CancellationToken cancellationToken)
    {
        var channel = Channel.CreateUnbounded<AgentStreamEvent>();

        // SSE arbeitet pull-basiert über den ChannelReader. Der Hintergrundtask
        // führt den Agenten aus und schreibt Ereignisse, die der Endpoint streamt.
        _ = Task.Run(async () =>
        {
            try
            {
                await channel.Writer.WriteAsync(new AgentStreamEvent("status", "Agent wird gestartet."), cancellationToken);

                // Ohne sessionId bleibt der Stream zustandslos; mit sessionId hält
                // die Terminal-Seite bewusst den Dialogkontext über mehrere Eingaben.
                var turn = string.IsNullOrWhiteSpace(sessionId)
                    ? new TerminalTurnResult("", await RunLoopDemoAsync(message), null)
                    : await RunTerminalTurnAsync(sessionId, message, cancellationToken);

                await WriteTurnEventsAsync(channel, turn, message, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.Error("SSE Loop-Demo fehlgeschlagen.", exception);
                await channel.Writer.WriteAsync(new AgentStreamEvent("error", exception.Message), CancellationToken.None);
            }
            finally
            {
                channel.Writer.TryComplete();
            }
        }, cancellationToken);

        return channel.Reader;
    }

    /// <summary>
    /// Erstellt den LoopInspector-Agenten für Web-Loop und Terminal.
    /// </summary>
    private AIAgent CreateLoopInspector()
    {
        var chatClient = clientFactory.CreateChatClientWithTools();

        return chatClient.AsAIAgent(
            name: "WebLoopInspector",
            instructions: promptLoader.Load("WebLoopInspector.md", "Wenn der Benutzer nach Uhrzeit oder Datum fragt, musst du GetCurrentTime verwenden."),
            tools: [AIFunctionFactory.Create(tools.GetCurrentTime)]);
    }

    /// <summary>
    /// Schreibt die sichtbaren Terminal- und Tool-Events eines Agent-Turns in den SSE-Channel.
    /// </summary>
    private async Task WriteTurnEventsAsync(
        Channel<AgentStreamEvent> channel,
        TerminalTurnResult turn,
        string message,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(turn.SessionId))
        {
            await channel.Writer.WriteAsync(new AgentStreamEvent("session", turn.SessionId), cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(turn.SerializedSessionJson))
        {
            await channel.Writer.WriteAsync(new AgentStreamEvent("memory", "Session serialisiert."), cancellationToken);
        }

        await channel.Writer.WriteAsync(new AgentStreamEvent("model", tracePrinter.FormatText(turn.Trace.ModelText)), cancellationToken);
        await channel.Writer.WriteAsync(new AgentStreamEvent("tools", turn.Trace.ToolIterations.ToString()), cancellationToken);

        if (turn.Trace.ToolIterations == 0 && TimeQuestionDetector.IsTimeQuestion(message))
        {
            await channel.Writer.WriteAsync(new AgentStreamEvent("fallback", "Kein Tool-Call bei erkannter Uhrzeitfrage."), cancellationToken);
            await channel.Writer.WriteAsync(new AgentStreamEvent("answer", tools.GetCurrentTime()), cancellationToken);
        }

        await channel.Writer.WriteAsync(new AgentStreamEvent("done", "Fertig."), cancellationToken);
    }
}

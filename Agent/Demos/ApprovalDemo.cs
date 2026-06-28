using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

/// <summary>
/// Kapselt die ApprovalRequired-Demo für Console und Web.
/// </summary>
internal sealed class ApprovalDemo
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly PromptLoader promptLoader;
    private readonly AgentTracePrinter tracePrinter;

    /// <summary>
    /// Erstellt die Approval-Demo mit Agent-Client, Tool-Set, Prompts und Trace-Ausgabe.
    /// </summary>
    public ApprovalDemo(
        AgentClientFactory clientFactory,
        PlaygroundTools tools,
        PromptLoader promptLoader,
        AgentTracePrinter tracePrinter)
    {
        this.clientFactory = clientFactory;
        this.tools = tools;
        this.promptLoader = promptLoader;
        this.tracePrinter = tracePrinter;
    }

    /// <summary>
    /// Demonstriert einen ApprovalRequiredAIFunction-Ablauf mit manueller Console-Entscheidung.
    /// </summary>
    public async Task RunApprovalRequiredToolFlowAsync()
    {
        var result = await RunApprovalRequiredToolFlowAsync(approveAutomatically: null);

        Console.WriteLine();
        Console.WriteLine("Demo 6: ApprovalRequired Tool Flow.");
        foreach (var line in result.TraceLines)
        {
            Console.WriteLine(line);
        }

        if (!result.ApprovalRequested)
        {
            return;
        }

        Console.Write("Tool-Aufruf genehmigen? [j/N] ");
        var approve = string.Equals(Console.ReadLine(), "j", StringComparison.OrdinalIgnoreCase);
        var approvedResult = await RunApprovalRequiredToolFlowAsync(approve);

        foreach (var line in approvedResult.TraceLines)
        {
            Console.WriteLine(line);
        }
    }

    /// <summary>
    /// Führt den ApprovalRequired-Flow aus; optional mit sofortiger Entscheidung für Web-Demos.
    /// </summary>
    public async Task<ApprovalFlowResult> RunApprovalRequiredToolFlowAsync(bool? approveAutomatically)
    {
        var chatClient = clientFactory.CreateChatClientWithTools();
        var approvalRequiredRename = new ApprovalRequiredAIFunction(
            AIFunctionFactory.Create(tools.RenameFileWithApproval));

        var agent = chatClient.AsAIAgent(
            name: "ApprovalAgent",
            instructions: promptLoader.Load("ApprovalAgent.md", "Nutze RenameFileWithApproval für Umbenennungen."),
            tools: [approvalRequiredRename]);

        var session = await agent.CreateSessionAsync();
        var response = await agent.RunAsync(
            "Benenne ARBEITSSCHRITTE.md nach STREAM_NOTES.md um.", session);
        var trace = tracePrinter.CreateTrace(response).ConsoleLines.ToList();
        var request = response.Messages
            .SelectMany(message => message.Contents)
            .OfType<ToolApprovalRequestContent>()
            .FirstOrDefault();

        if (request is null)
        {
            trace.Add("[APPROVAL] Kein ApprovalRequestContent erkannt.");
            return new ApprovalFlowResult(false, "", response.Text, trace);
        }

        var requestedToolName = request.ToolCall is FunctionCallContent functionCall
            ? functionCall.Name
            : request.ToolCall.GetType().Name;

        trace.Add($"[APPROVAL] Tool benötigt Freigabe: {requestedToolName}");

        if (approveAutomatically is null)
        {
            return new ApprovalFlowResult(true, requestedToolName, null, trace);
        }

        var approvalMessage = new ChatMessage(
            ChatRole.User,
            [request.CreateResponse(approveAutomatically.Value, approveAutomatically.Value ? "Demo freigegeben." : "Demo abgelehnt.")]);
        var finalResponse = await agent.RunAsync(approvalMessage, session);
        trace.AddRange(tracePrinter.CreateTrace(finalResponse).ConsoleLines);

        return new ApprovalFlowResult(true, requestedToolName, finalResponse.Text, trace);
    }
}

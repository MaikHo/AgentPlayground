using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Web.Services;

/// <summary>
/// Kapselt den Scanner/Reviewer-Workflow für Web-Endpunkte und Dashboard-Aktionen.
/// </summary>
internal sealed class WebWorkflowRunner
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly PromptLoader promptLoader;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Web-Workflow-Runner mit Agent-Client, Tools, Prompt-Loader und Logger.
    /// </summary>
    public WebWorkflowRunner(
        AgentClientFactory clientFactory,
        PlaygroundTools tools,
        PromptLoader promptLoader,
        IPlaygroundLogger logger)
    {
        this.clientFactory = clientFactory;
        this.tools = tools;
        this.promptLoader = promptLoader;
        this.logger = logger;
    }

    /// <summary>
    /// Führt den Scanner/Reviewer-Webworkflow aus und gibt alle Agententexte zusammen zurück.
    /// </summary>
    public async Task<string> RunWorkflowDemoAsync()
    {
        logger.Debug("Web Workflow-Demo wird ausgeführt.");
        var chatClient = clientFactory.CreateRawChatClient();
        var scannerAgent = chatClient.AsAIAgent(
            name: "WebScannerAgent",
            instructions: promptLoader.Load("WebScannerAgent.md", "Analysiere die sichtbaren Workspace-Dateien mit ListWorkspaceFiles."),
            tools: [AIFunctionFactory.Create(tools.ListWorkspaceFiles)]);

        var reviewerAgent = chatClient.AsAIAgent(
            name: "WebReviewerAgent",
            instructions: promptLoader.Load("WebReviewerAgent.md", "Bewerte die Bestandsaufnahme und schlage sichere Web-Experimente vor."));

        var workflowAgent = AgentWorkflowBuilder
            .BuildSequential(scannerAgent, reviewerAgent)
            .AsAIAgent();

        var response = await workflowAgent.RunAsync("Analysiere den Playground aus Web-Sicht.");
        return string.Join(Environment.NewLine + Environment.NewLine, response.Messages.Select(message => message.Text));
    }
}

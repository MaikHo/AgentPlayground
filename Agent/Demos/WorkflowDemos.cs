using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

/// <summary>
/// Kapselt Multi-Agent-Workflows wie Scanner/Reviewer und Agent-as-Tool.
/// </summary>
internal sealed class WorkflowDemos
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly PromptLoader promptLoader;
    private readonly AgentTracePrinter tracePrinter;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Workflow-Demos mit Client-Factory, Tools, Prompts und Trace-Ausgabe.
    /// </summary>
    public WorkflowDemos(
        AgentClientFactory clientFactory,
        PlaygroundTools tools,
        PromptLoader promptLoader,
        AgentTracePrinter tracePrinter,
        IPlaygroundLogger logger)
    {
        this.clientFactory = clientFactory;
        this.tools = tools;
        this.promptLoader = promptLoader;
        this.tracePrinter = tracePrinter;
        this.logger = logger;
    }

    /// <summary>
    /// Führt einen sequenziellen Scanner/Reviewer-Workflow mit zwei Agenten aus.
    /// </summary>
    public async Task RunTwoAgentWorkflowAsync()
    {
        logger.Debug("Erstelle Scanner/Reviewer-Workflow.");
        var rawChatClient = clientFactory.CreateRawChatClient();
        var scannerAgent = rawChatClient.AsAIAgent(
            name: "ScannerAgent",
            instructions: promptLoader.Load("ScannerAgent.md", "Analysiere die sichtbaren Workspace-Dateien mit ListWorkspaceFiles."),
            tools: [AIFunctionFactory.Create(tools.ListWorkspaceFiles)]);

        var reviewerAgent = rawChatClient.AsAIAgent(
            name: "ReviewerAgent",
            instructions: promptLoader.Load("ReviewerAgent.md", "Bewerte die Bestandsaufnahme und schlage sichere nächste Experimente vor."));

        var workflowAgent = AgentWorkflowBuilder
            .BuildSequential(scannerAgent, reviewerAgent)
            .AsAIAgent();

        Console.WriteLine();
        Console.WriteLine("Demo 3: Zwei-Agenten-Workflow.");

        var response = await workflowAgent.RunAsync(
            "Analysiere dieses Repo als Agent-Playground und schlage nächste Experimente vor.");

        foreach (var message in response.Messages)
        {
            Console.WriteLine();
            Console.WriteLine($"[{message.Role}]");
            Console.WriteLine(string.IsNullOrWhiteSpace(message.Text) ? "<leer>" : message.Text);
        }
    }

    /// <summary>
    /// Verwendet einen Spezialagenten als Tool eines Orchestrator-Agenten.
    /// </summary>
    public async Task RunAgentAsToolWorkflowAsync()
    {
        logger.Debug("Erstelle Agent-as-Tool Workflow.");
        var chatClient = clientFactory.CreateChatClientWithTools();
        var rawChatClient = clientFactory.CreateRawChatClient();

        var repoExpert = rawChatClient.AsAIAgent(
            name: "RepoExpert",
            description: "Analysiert lokale Repo-Fragen knapp und konkret.",
            instructions: promptLoader.Load("RepoExpert.md", "Du bist RepoExpert. Antworte kurz und technisch."),
            tools: [AIFunctionFactory.Create(tools.ListWorkspaceFiles)]);

        var orchestrator = chatClient.AsAIAgent(
            name: "Orchestrator",
            instructions: promptLoader.Load("Orchestrator.md", "Du bist ein Orchestrator. Nutze RepoExpert als Tool."),
            tools: [repoExpert.AsAIFunction()]);

        Console.WriteLine();
        Console.WriteLine("Demo 5: Agent-as-Tool Workflow.");
        var response = await orchestrator.RunAsync(
            "Welche Erweiterung dieses Agent-Playgrounds sollte als nächstes priorisiert werden?");
        tracePrinter.Print(response);
    }
}

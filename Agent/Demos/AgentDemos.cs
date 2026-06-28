using Microsoft.Agents.AI;

/// <summary>
/// Schlanke Fassade für alle Console-Demos und wiederverwendbaren Web-Demo-Flows.
/// </summary>
internal sealed class AgentDemos
{
    private readonly AgentLoopDemo agentLoopDemo;
    private readonly FileBuddyDemo fileBuddyDemo;
    private readonly WorkflowDemos workflowDemos;
    private readonly ApprovalDemo approvalDemo;
    private readonly LocalRagDemo localRagDemo;

    /// <summary>
    /// Verdrahtet die einzelnen Demo-Bausteine mit den gemeinsamen Agent-Abhängigkeiten.
    /// </summary>
    public AgentDemos(
        AgentClientFactory clientFactory,
        PlaygroundTools tools,
        LocalRepoSearchService localRepoSearch,
        PromptLoader promptLoader,
        AgentTracePrinter tracePrinter,
        IPlaygroundLogger logger)
    {
        agentLoopDemo = new AgentLoopDemo(clientFactory, tools, promptLoader, tracePrinter, logger);
        fileBuddyDemo = new FileBuddyDemo(clientFactory, tools, promptLoader, tracePrinter, logger);
        workflowDemos = new WorkflowDemos(clientFactory, tools, promptLoader, tracePrinter, logger);
        approvalDemo = new ApprovalDemo(clientFactory, tools, promptLoader, tracePrinter);
        localRagDemo = new LocalRagDemo(clientFactory, localRepoSearch, promptLoader);
    }

    /// <summary>
    /// Zeigt die interne Agent-Schleife inklusive Text, Tool-Call und Tool-Resultat.
    /// </summary>
    public Task RunVisibleAgentLoopAsync() => agentLoopDemo.RunVisibleAgentLoopAsync();

    /// <summary>
    /// Startet einen sicheren Datei-Agenten, der nur Dry-Run-Vorschläge ausführen darf.
    /// </summary>
    public Task RunFileBuddyDryRunAsync() => fileBuddyDemo.RunFileBuddyDryRunAsync();

    /// <summary>
    /// Führt einen sequenziellen Scanner/Reviewer-Workflow mit zwei Agenten aus.
    /// </summary>
    public Task RunTwoAgentWorkflowAsync() => workflowDemos.RunTwoAgentWorkflowAsync();

    /// <summary>
    /// Liefert Datei-Buddy-Ergebnisse als typisiertes JSON, damit Console und UI sie verarbeiten können.
    /// </summary>
    public Task RunStructuredFileBuddyAsync() => fileBuddyDemo.RunStructuredFileBuddyAsync();

    /// <summary>
    /// Verwendet einen Spezialagenten als Tool eines Orchestrator-Agenten.
    /// </summary>
    public Task RunAgentAsToolWorkflowAsync() => workflowDemos.RunAgentAsToolWorkflowAsync();

    /// <summary>
    /// Demonstriert einen echten ApprovalRequiredAIFunction-Ablauf mit manuellem Approve/Reject.
    /// </summary>
    public Task RunApprovalRequiredToolFlowAsync() => approvalDemo.RunApprovalRequiredToolFlowAsync();

    /// <summary>
    /// Nutzt lokale Repo-Dateien als RAG-Kontext über den TextSearchProvider.
    /// </summary>
    public Task RunLocalRagAsync() => localRagDemo.RunLocalRagAsync();

    /// <summary>
    /// Erstellt den strukturierten Datei-Buddy-Plan für Console und Web.
    /// </summary>
    public Task<FileBuddyPlan> CreateStructuredFileBuddyPlanAsync(string request) =>
        fileBuddyDemo.CreateStructuredFileBuddyPlanAsync(request);

    /// <summary>
    /// Führt den ApprovalRequired-Flow aus; optional mit sofortiger Entscheidung für Web-Demos.
    /// </summary>
    public Task<ApprovalFlowResult> RunApprovalRequiredToolFlowAsync(bool? approveAutomatically) =>
        approvalDemo.RunApprovalRequiredToolFlowAsync(approveAutomatically);

    /// <summary>
    /// Erstellt einen lokalen RAG-Agenten mit TextSearchProvider.
    /// </summary>
    public AIAgent CreateLocalRagAgent() => localRagDemo.CreateLocalRagAgent();
}

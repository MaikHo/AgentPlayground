namespace Web.Services;

/// <summary>
/// Kapselt Web-Aktionen für Structured FileBuddy, ApprovalRequired und lokales Repo-RAG.
/// </summary>
internal sealed class WebAdvancedDemoRunner
{
    private readonly AgentDemos demos;
    private readonly LocalRepoSearchService localRepoSearch;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Advanced-Runner mit Demo-Fassade und lokaler Repo-Suche.
    /// </summary>
    public WebAdvancedDemoRunner(
        AgentDemos demos,
        LocalRepoSearchService localRepoSearch,
        IPlaygroundLogger logger)
    {
        this.demos = demos;
        this.localRepoSearch = localRepoSearch;
        this.logger = logger;
    }

    /// <summary>
    /// Führt den Structured-Output-Datei-Buddy für die Web-UI aus.
    /// </summary>
    public Task<FileBuddyPlan> RunStructuredFileBuddyAsync(string message)
    {
        logger.Debug("Web Structured FileBuddy wird ausgeführt.");
        return demos.CreateStructuredFileBuddyPlanAsync(message);
    }

    /// <summary>
    /// Führt den ApprovalRequired-Demo-Flow mit optionaler automatischer Entscheidung aus.
    /// </summary>
    public Task<ApprovalFlowResult> RunApprovalRequiredAsync(bool approve)
    {
        logger.Debug($"Web ApprovalRequired wird ausgeführt: approve={approve}");
        return demos.RunApprovalRequiredToolFlowAsync(approve);
    }

    /// <summary>
    /// Führt eine lokale Repo-RAG-Frage aus und liefert Antwort plus Suchtreffer.
    /// </summary>
    public async Task<object> RunLocalRagAsync(string question)
    {
        logger.Debug("Web Local-RAG wird ausgeführt.");
        var hits = localRepoSearch.Search(question);
        var agent = demos.CreateLocalRagAgent();
        var response = await agent.RunAsync(question);
        logger.Information($"Web Local-RAG abgeschlossen: Treffer={hits.Count}");

        return new
        {
            answer = response.Text,
            hits
        };
    }
}

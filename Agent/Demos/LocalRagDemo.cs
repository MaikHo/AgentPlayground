using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

/// <summary>
/// Kapselt die lokale Repo-RAG-Demo mit TextSearchProvider.
/// </summary>
internal sealed class LocalRagDemo
{
    private readonly AgentClientFactory clientFactory;
    private readonly LocalRepoSearchService localRepoSearch;
    private readonly PromptLoader promptLoader;

    /// <summary>
    /// Erstellt die lokale RAG-Demo mit Agent-Client, Suchservice und Prompt-Loader.
    /// </summary>
    public LocalRagDemo(
        AgentClientFactory clientFactory,
        LocalRepoSearchService localRepoSearch,
        PromptLoader promptLoader)
    {
        this.clientFactory = clientFactory;
        this.localRepoSearch = localRepoSearch;
        this.promptLoader = promptLoader;
    }

    /// <summary>
    /// Startet die interaktive RAG-Console-Demo und zeigt Treffer vor der Agent-Antwort.
    /// </summary>
    public async Task RunLocalRagAsync()
    {
        Console.WriteLine();
        Console.WriteLine("Demo 7: Lokales Repo-RAG. `exit` beendet die Demo.");
        Console.WriteLine("Beispiel: Wo ist der Terminal-Modus implementiert?");

        var agent = CreateLocalRagAgent();
        var session = await agent.CreateSessionAsync();

        while (true)
        {
            Console.Write("Du: ");
            var input = Console.ReadLine();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            var hits = localRepoSearch.Search(input);
            Console.WriteLine($"[RAG] Treffer: {hits.Count}");
            foreach (var hit in hits)
            {
                Console.WriteLine($"- {hit.SourceName} (Score {hit.Score})");
            }

            var response = await agent.RunAsync(input, session);
            Console.WriteLine(response.Text);
        }
    }

    /// <summary>
    /// Erstellt einen lokalen RAG-Agenten mit TextSearchProvider-Kontext aus Repo-Dateien.
    /// </summary>
    public AIAgent CreateLocalRagAgent()
    {
        var options = new TextSearchProviderOptions
        {
            SearchTime = TextSearchProviderOptions.TextSearchBehavior.BeforeAIInvoke,
            RecentMessageMemoryLimit = 3
        };

        return clientFactory.CreateRawChatClient().AsAIAgent(new ChatClientAgentOptions
        {
            Name = "LocalRepoRagAgent",
            ChatOptions = new ChatOptions
            {
                Instructions = promptLoader.Load("LocalRepoRagAgent.md", "Beantworte Fragen zum lokalen Repo anhand des Suchkontexts.")
            },
            AIContextProviders = [new TextSearchProvider(localRepoSearch.SearchForAgentAsync, options)]
        });
    }
}

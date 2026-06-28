using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

/// <summary>
/// Kapselt die Datei-Buddy-Demos für Dry-Run und strukturiertes JSON.
/// </summary>
internal sealed class FileBuddyDemo
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly PromptLoader promptLoader;
    private readonly AgentTracePrinter tracePrinter;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Datei-Buddy-Demo mit Agent-Client, Tools und Prompt-Loader.
    /// </summary>
    public FileBuddyDemo(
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
    /// Startet den interaktiven Datei-Buddy, der ausschließlich Dry-Run-Tools verwenden darf.
    /// </summary>
    public async Task RunFileBuddyDryRunAsync()
    {
        logger.Debug("Erstelle FileBuddy-Agent.");
        var chatClient = clientFactory.CreateChatClientWithTools();
        var agent = chatClient.AsAIAgent(
            name: "FileBuddy",
            instructions: promptLoader.Load("FileBuddy.md", "Du bist FileBuddy. Arbeite sicher und führe keine echten Dateiänderungen aus."),
            tools:
            [
                AIFunctionFactory.Create(tools.ListWorkspaceFiles),
                AIFunctionFactory.Create(tools.ReadSmallTextFile),
                AIFunctionFactory.Create(tools.RenameFileDryRun)
            ]);

        var session = await agent.CreateSessionAsync();

        Console.WriteLine();
        Console.WriteLine("Demo 2: Mini-Datei-Buddy als Dry-Run. `exit` beendet die Demo.");
        Console.WriteLine("Beispiel: Prüfe die Markdown-Dateien und schlage bessere Namen vor.");

        while (true)
        {
            Console.Write("Du: ");
            var input = Console.ReadLine();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            var response = await agent.RunAsync(input, session);
            tracePrinter.Print(response);
        }
    }

    /// <summary>
    /// Führt den strukturierten Datei-Buddy mit einem Standardauftrag aus und druckt das Ergebnis.
    /// </summary>
    public async Task RunStructuredFileBuddyAsync()
    {
        var plan = await CreateStructuredFileBuddyPlanAsync(
            "Prüfe die Markdown-Dateien und schlage sichere nächste Dateiaktionen vor.");

        Console.WriteLine();
        Console.WriteLine("Demo 4: Structured Output Datei-Buddy.");
        PrintFileBuddyPlan(plan);
    }

    /// <summary>
    /// Erstellt einen typisierten Datei-Buddy-Plan für Console, API und Blazor-UI.
    /// </summary>
    public async Task<FileBuddyPlan> CreateStructuredFileBuddyPlanAsync(string request)
    {
        var chatClient = clientFactory.CreateChatClientWithTools();
        var agent = chatClient.AsAIAgent(new ChatClientAgentOptions
        {
            Name = "StructuredFileBuddy",
            ChatOptions = new ChatOptions
            {
                Instructions = promptLoader.Load("StructuredFileBuddy.md", "Antworte ausschließlich als JSON passend zum Schema."),
                ResponseFormat = ChatResponseFormat.ForJsonSchema<FileBuddyPlan>(JsonSerializerOptions.Web),
                Tools =
                [
                    AIFunctionFactory.Create(tools.ListWorkspaceFiles),
                    AIFunctionFactory.Create(tools.ReadSmallTextFile),
                    AIFunctionFactory.Create(tools.RenameFileDryRun)
                ]
            }
        });

        var response = await agent.RunAsync(request);
        return ParseStructuredPlan(response.Text);
    }

    /// <summary>
    /// Wandelt die Modellantwort robust in einen Datei-Buddy-Plan um.
    /// </summary>
    private FileBuddyPlan ParseStructuredPlan(string? responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            logger.Warning("Structured FileBuddy hat eine leere Modellantwort erhalten.");
            return new FileBuddyPlan(
                "Das Modell hat keine JSON-Antwort geliefert.",
                [],
                ["LM Studio hat für diese Structured-Output-Anfrage keinen auswertbaren Text zurückgegeben."],
                false);
        }

        var json = ExtractJsonObject(responseText);
        try
        {
            return JsonSerializer.Deserialize<FileBuddyPlan>(json, JsonSerializerOptions.Web)
                ?? new FileBuddyPlan("Keine strukturierte Antwort erhalten.", [], ["JSON konnte nicht gelesen werden."], false);
        }
        catch (JsonException exception)
        {
            logger.Warning($"Structured FileBuddy JSON konnte nicht gelesen werden: {exception.Message}");
            return new FileBuddyPlan(
                "Die Modellantwort war kein gültiger Datei-Buddy-Plan.",
                [],
                [$"JSON-Parsing fehlgeschlagen: {exception.Message}", $"Antwort-Auszug: {CreatePreview(responseText)}"],
                false);
        }
    }

    /// <summary>
    /// Extrahiert ein JSON-Objekt aus optionalem Markdown- oder Erklärungstext.
    /// </summary>
    private static string ExtractJsonObject(string responseText)
    {
        var start = responseText.IndexOf('{');
        var end = responseText.LastIndexOf('}');
        return start >= 0 && end > start
            ? responseText[start..(end + 1)]
            : responseText;
    }

    /// <summary>
    /// Kürzt eine fehlerhafte Modellantwort für die UI-Ausgabe.
    /// </summary>
    private static string CreatePreview(string responseText)
    {
        const int maximumLength = 500;
        var normalized = responseText.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= maximumLength
            ? normalized
            : $"{normalized[..maximumLength]}...";
    }

    /// <summary>
    /// Druckt den strukturierten Datei-Buddy-Plan menschenlesbar in die Console.
    /// </summary>
    private static void PrintFileBuddyPlan(FileBuddyPlan plan)
    {
        Console.WriteLine($"Zusammenfassung: {plan.Summary}");
        Console.WriteLine($"Approval nötig: {plan.RequiresApproval}");

        foreach (var action in plan.Actions)
        {
            Console.WriteLine($"- {action.Action}: {action.Path} -> {action.TargetPath ?? "<kein Ziel>"}");
            Console.WriteLine($"  Grund: {action.Reason}");
        }

        foreach (var risk in plan.Risks)
        {
            Console.WriteLine($"[RISIKO] {risk}");
        }
    }
}

/// <summary>
/// Steuert den interaktiven Console-Playground und routet Menüauswahlen zu den Demos.
/// </summary>
internal sealed class PlaygroundApp
{
    private readonly PlaygroundSettings settings;
    private readonly AgentDemos demos;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Console-App mit Settings, Demo-Orchestrierung und Logger.
    /// </summary>
    public PlaygroundApp(PlaygroundSettings settings, AgentDemos demos, IPlaygroundLogger logger)
    {
        this.settings = settings;
        this.demos = demos;
        this.logger = logger;
    }

    /// <summary>
    /// Startet das interaktive Console-Menü und delegiert die gewählte Demo.
    /// </summary>
    public async Task RunAsync()
    {
        Console.WriteLine("Microsoft Agents AI Playground");
        Console.WriteLine($"Endpoint: {settings.Endpoint}");
        Console.WriteLine($"Model:    {settings.Model}");
        logger.Debug("Console-Playground gestartet.");

        while (true)
        {
            PrintMenu();
            var choice = Console.ReadLine()?.Trim().ToLowerInvariant();

            if (choice is "exit" or "q")
            {
                break;
            }

            switch (choice)
            {
                case "1":
                    await RunSelectedDemoAsync("Agent-Loop", demos.RunVisibleAgentLoopAsync);
                    break;
                case "2":
                    await RunSelectedDemoAsync("Datei-Buddy", demos.RunFileBuddyDryRunAsync);
                    break;
                case "3":
                    await RunSelectedDemoAsync("Zwei-Agenten-Workflow", demos.RunTwoAgentWorkflowAsync);
                    break;
                case "4":
                    await RunSelectedDemoAsync("Structured Output Datei-Buddy", demos.RunStructuredFileBuddyAsync);
                    break;
                case "5":
                    await RunSelectedDemoAsync("Agent-as-Tool Workflow", demos.RunAgentAsToolWorkflowAsync);
                    break;
                case "6":
                    await RunSelectedDemoAsync("ApprovalRequired Tool Flow", demos.RunApprovalRequiredToolFlowAsync);
                    break;
                case "7":
                    await RunSelectedDemoAsync("Lokales Repo-RAG", demos.RunLocalRagAsync);
                    break;
                default:
                    logger.Warning($"Unbekannte Menüauswahl: {choice}");
                    Console.WriteLine("Unbekannte Auswahl.");
                    break;
            }
        }
    }

    /// <summary>
    /// Kapselt Fehlerbehandlung pro Demo, damit das Hauptmenü weiter nutzbar bleibt.
    /// </summary>
    private async Task RunSelectedDemoAsync(string demoName, Func<Task> runDemo)
    {
        try
        {
            logger.Information($"Starte Demo: {demoName}");
            await runDemo();
        }
        catch (Exception exception)
        {
            logger.Error($"Demo fehlgeschlagen: {demoName}", exception);
            Console.WriteLine("Die Demo ist fehlgeschlagen. Details stehen im Log.");
        }
    }

    /// <summary>
    /// Gibt das aktuelle Demo-Menü auf der Console aus.
    /// </summary>
    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("Wähle eine Demo:");
        Console.WriteLine("1 - Agent-Loop sichtbar machen");
        Console.WriteLine("2 - Mini-Datei-Buddy als Dry-Run");
        Console.WriteLine("3 - Zwei-Agenten-Workflow");
        Console.WriteLine("4 - Structured Output Datei-Buddy");
        Console.WriteLine("5 - Agent-as-Tool Workflow");
        Console.WriteLine("6 - ApprovalRequired Tool Flow");
        Console.WriteLine("7 - Lokales Repo-RAG");
        Console.WriteLine("exit - Beenden");
        Console.Write("> ");
    }
}

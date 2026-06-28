using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

/// <summary>
/// Kapselt die sichtbare Agent-Loop-Demo mit Uhrzeit-Tool und Fallback-Ausgabe.
/// </summary>
internal sealed class AgentLoopDemo
{
    private readonly AgentClientFactory clientFactory;
    private readonly PlaygroundTools tools;
    private readonly PromptLoader promptLoader;
    private readonly AgentTracePrinter tracePrinter;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Loop-Demo mit Agent-Client, Tools, Prompts und Trace-Ausgabe.
    /// </summary>
    public AgentLoopDemo(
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
    /// Startet die interaktive Console-Demo und zeigt Tool-Aufrufe sichtbar an.
    /// </summary>
    public async Task RunVisibleAgentLoopAsync()
    {
        logger.Debug("Erstelle LoopInspector-Agent.");
        var agent = CreateLoopInspectorAgent();
        var session = await agent.CreateSessionAsync();

        Console.WriteLine();
        Console.WriteLine("Demo 1: Agent-Loop sichtbar machen. `exit` beendet die Demo.");

        while (true)
        {
            Console.Write("Du: ");
            var input = Console.ReadLine();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            var response = await agent.RunAsync(input, session);
            var trace = tracePrinter.Print(response);

            if (!TimeQuestionDetector.IsTimeQuestion(input))
            {
                continue;
            }

            if (trace.ToolIterations == 0)
            {
                PrintTimeToolFallback(input, trace.ModelText);
                continue;
            }

            PrintCanonicalTimeAnswer(trace.ModelText);
        }
    }

    /// <summary>
    /// Erstellt den LoopInspector-Agenten mit Zugriff auf das lokale Uhrzeit-Tool.
    /// </summary>
    private AIAgent CreateLoopInspectorAgent()
    {
        var chatClient = clientFactory.CreateChatClientWithTools();

        return chatClient.AsAIAgent(
            name: "LoopInspector",
            instructions: promptLoader.Load("LoopInspector.md", "Nutze GetCurrentTime für Uhrzeit- und Datumsfragen."),
            tools: [AIFunctionFactory.Create(tools.GetCurrentTime)]);
    }

    /// <summary>
    /// Gibt bei Uhrzeitfragen eine lokale Antwort aus, wenn das Modell kein Tool verwendet hat.
    /// </summary>
    private void PrintTimeToolFallback(string userInput, string modelText)
    {
        Console.WriteLine("[FALLBACK] Kein Tool-Call bei erkannter Uhrzeitfrage.");
        Console.WriteLine($"[USER] {userInput}");
        Console.WriteLine($"[MODEL] {tracePrinter.FormatText(modelText)}");

        var currentTime = tools.GetCurrentTime();
        Console.WriteLine($"[FALLBACK-RESULT] {currentTime}");
        Console.WriteLine($"Es ist {currentTime}.");
    }

    /// <summary>
    /// Gibt die verbindliche Tool-basierte Uhrzeitantwort nach erfolgreichem Tool-Call aus.
    /// </summary>
    private void PrintCanonicalTimeAnswer(string modelText)
    {
        Console.WriteLine($"[MODEL-FINAL] {tracePrinter.FormatText(modelText)}");
        Console.WriteLine("[CANONICAL] Verbindliche Demo-Antwort aus dem Tool-Ergebnis:");

        var currentTime = tools.GetCurrentTime();
        Console.WriteLine($"Es ist {currentTime}.");
    }
}

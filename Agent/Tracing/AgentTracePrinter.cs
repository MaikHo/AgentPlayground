using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

/// <summary>
/// Wandelt Agent-Antworten in lesbare Trace-Zeilen für Console und Web um.
/// </summary>
internal sealed class AgentTracePrinter
{
    private readonly TraceSettings settings;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Trace-Printer mit konfigurierter Preview-Länge.
    /// </summary>
    public AgentTracePrinter(PlaygroundSettings playgroundSettings, IPlaygroundLogger logger)
    {
        settings = playgroundSettings.Trace;
        this.logger = logger;
    }

    /// <summary>
    /// Schreibt Agent-Antworten als nachvollziehbare Trace-Zeilen in die Console.
    /// </summary>
    public AgentLoopTrace Print(AgentResponse agentResponse)
    {
        var trace = CreateTrace(agentResponse);

        foreach (var line in trace.ConsoleLines)
        {
            Console.WriteLine(line);
        }

        Console.WriteLine($"--- Tool-Iterationen: {trace.ToolIterations} ---");
        logger.Debug($"Agent-Trace erstellt. Tool-Iterationen: {trace.ToolIterations}");
        return trace;
    }

    /// <summary>
    /// Extrahiert Text, Tool-Calls und Tool-Ergebnisse aus der Agent-Antwort.
    /// </summary>
    public AgentLoopTrace CreateTrace(AgentResponse agentResponse)
    {
        var iterations = 0;
        var textParts = new List<string>();
        var consoleLines = new List<string>();

        // AgentResponse enthält gemischte Inhalte. Die Demo trennt bewusst Text,
        // Tool-Aufruf und Tool-Ergebnis, damit der Agent-Loop sichtbar bleibt.
        foreach (var content in agentResponse.Messages.SelectMany(message => message.Contents))
        {
            if (content is TextContent textContent)
            {
                var text = textContent.Text ?? "";
                textParts.Add(text);
                consoleLines.Add($"[TEXT]   {FormatText(text)}");
            }
            else if (content is FunctionCallContent functionCall)
            {
                iterations++;
                consoleLines.Add($"[CALL]   {functionCall.Name} {JsonSerializer.Serialize(functionCall.Arguments)}");
            }
            else if (content is FunctionResultContent functionResult)
            {
                consoleLines.Add($"[RESULT] {functionResult.CallId} {TrimPreview(functionResult.Result?.ToString())}");
            }
        }

        var modelText = string.Join(Environment.NewLine, textParts.Where(part => !string.IsNullOrWhiteSpace(part)));

        return new AgentLoopTrace(iterations, modelText, consoleLines);
    }

    /// <summary>
    /// Formatiert Modelltext für sichtbare Ausgabe und ersetzt leere Antworten durch einen Marker.
    /// </summary>
    public string FormatText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "<leer>" : TrimPreview(value);
    }

    /// <summary>
    /// Kürzt lange Texte auf die in den Settings definierte Preview-Länge.
    /// </summary>
    private string TrimPreview(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        return value.Length <= settings.MaximumPreviewCharacters
            ? value
            : $"{value[..settings.MaximumPreviewCharacters]}...";
    }
}

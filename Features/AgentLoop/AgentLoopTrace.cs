/// <summary>
/// Strukturierte Sicht auf eine Agent-Antwort inklusive Tool-Iterationen und Console-Zeilen.
/// </summary>
internal sealed record AgentLoopTrace(int ToolIterations, string ModelText, IReadOnlyList<string> ConsoleLines);

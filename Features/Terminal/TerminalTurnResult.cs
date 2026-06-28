/// <summary>
/// Ergebnis eines terminalartigen Agent-Turns mit erhaltener Session.
/// </summary>
internal sealed record TerminalTurnResult(
    string SessionId,
    AgentLoopTrace Trace,
    string? SerializedSessionJson);

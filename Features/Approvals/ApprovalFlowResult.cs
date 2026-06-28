/// <summary>
/// Ergebnis einer Demo, bei der ein Tool-Aufruf echte Freigabe benötigt.
/// </summary>
internal sealed record ApprovalFlowResult(
    bool ApprovalRequested,
    string RequestedTool,
    string? FinalAnswer,
    IReadOnlyList<string> TraceLines);

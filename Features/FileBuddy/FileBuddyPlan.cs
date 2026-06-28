/// <summary>
/// Maschinenlesbares Ergebnis des Datei-Buddys für Console und Web-UI.
/// </summary>
internal sealed record FileBuddyPlan(
    string Summary,
    IReadOnlyList<FileBuddyAction> Actions,
    IReadOnlyList<string> Risks,
    bool RequiresApproval);

/// <summary>
/// Beschreibt eine einzelne vorgeschlagene Dateiaktion ohne sie auszuführen.
/// </summary>
internal sealed record FileBuddyAction(
    string Action,
    string Path,
    string? TargetPath,
    string Reason);

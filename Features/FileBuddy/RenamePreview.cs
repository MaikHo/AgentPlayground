/// <summary>
/// Ergebnisobjekt für RenameFileDryRun; beschreibt nur die Sicherheit der geplanten Aktion.
/// </summary>
internal sealed record RenamePreview(bool Allowed, string From, string To, string Reason);

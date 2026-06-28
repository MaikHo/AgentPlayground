/// <summary>
/// Kleine Logging-Abstraktion für Console- und Web-Code ohne direkte Kopplung an Console.WriteLine.
/// </summary>
internal interface IPlaygroundLogger
{
    /// <summary>
    /// Schreibt sehr detaillierte Diagnoseinformationen.
    /// </summary>
    void Trace(string message);

    /// <summary>
    /// Schreibt Entwicklungs- und Debug-Informationen.
    /// </summary>
    void Debug(string message);

    /// <summary>
    /// Schreibt normale Laufzeitinformationen.
    /// </summary>
    void Information(string message);

    /// <summary>
    /// Schreibt Warnungen für auffällige, aber nicht fatale Zustände.
    /// </summary>
    void Warning(string message);

    /// <summary>
    /// Schreibt Fehler und optional Exception-Details.
    /// </summary>
    void Error(string message, Exception? exception = null);

    /// <summary>
    /// Liefert die aktuellen Log-Einträge für UI- oder Diagnoseansichten.
    /// </summary>
    IReadOnlyList<PlaygroundLogEntry> ListEntries();

    /// <summary>
    /// Löscht alle im Speicher gehaltenen Log-Einträge.
    /// </summary>
    void Clear();
}

/// <summary>
/// Einzelner Log-Eintrag des Playground-Loggers für Console und Blazor-UI.
/// </summary>
internal sealed record PlaygroundLogEntry(
    DateTimeOffset Timestamp,
    PlaygroundLogLevel Level,
    string Message);

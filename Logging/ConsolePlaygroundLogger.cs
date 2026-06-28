/// <summary>
/// Schreibt strukturierte Log-Zeilen mit Level, Zeitstempel und optionaler Exception in die Console.
/// </summary>
internal sealed class ConsolePlaygroundLogger : IPlaygroundLogger
{
    private const int MaximumEntries = 500;

    private readonly object syncRoot = new();
    private readonly Queue<PlaygroundLogEntry> entries = new();
    private readonly PlaygroundLogLevel minimumLevel;

    /// <summary>
    /// Erstellt einen Console-Logger, der nur Meldungen ab dem angegebenen Level schreibt.
    /// </summary>
    public ConsolePlaygroundLogger(PlaygroundLogLevel minimumLevel)
    {
        this.minimumLevel = minimumLevel;
    }

    /// <summary>
    /// Schreibt eine sehr detaillierte Diagnosemeldung.
    /// </summary>
    public void Trace(string message)
    {
        Write(PlaygroundLogLevel.Trace, message);
    }

    /// <summary>
    /// Schreibt eine Debug-Meldung für Entwicklungs- und Diagnosezwecke.
    /// </summary>
    public void Debug(string message)
    {
        Write(PlaygroundLogLevel.Debug, message);
    }

    /// <summary>
    /// Schreibt eine normale Informationsmeldung.
    /// </summary>
    public void Information(string message)
    {
        Write(PlaygroundLogLevel.Information, message);
    }

    /// <summary>
    /// Schreibt eine Warnung für erwartbare, aber auffällige Zustände.
    /// </summary>
    public void Warning(string message)
    {
        Write(PlaygroundLogLevel.Warning, message);
    }

    /// <summary>
    /// Schreibt eine Fehlermeldung und optional Exception-Details.
    /// </summary>
    public void Error(string message, Exception? exception = null)
    {
        Write(PlaygroundLogLevel.Error, exception is null ? message : $"{message} {exception.GetType().Name}: {exception.Message}");
    }

    /// <summary>
    /// Liefert eine Momentaufnahme der gespeicherten Log-Einträge.
    /// </summary>
    public IReadOnlyList<PlaygroundLogEntry> ListEntries()
    {
        lock (syncRoot)
        {
            return entries.ToArray();
        }
    }

    /// <summary>
    /// Entfernt alle gespeicherten Log-Einträge aus dem In-Memory-Journal.
    /// </summary>
    public void Clear()
    {
        lock (syncRoot)
        {
            entries.Clear();
        }
    }

    /// <summary>
    /// Schreibt eine formatierte Log-Zeile, sofern das Level nicht gefiltert wird.
    /// </summary>
    private void Write(PlaygroundLogLevel level, string message)
    {
        if (level < minimumLevel || minimumLevel == PlaygroundLogLevel.None)
        {
            return;
        }

        var timestamp = DateTimeOffset.Now;
        Store(new PlaygroundLogEntry(timestamp, level, message));

        var previousColor = Console.ForegroundColor;
        Console.ForegroundColor = GetColor(level);
        Console.WriteLine($"{timestamp:HH:mm:ss} [{level.ToString().ToUpperInvariant()}] {message}");
        Console.ForegroundColor = previousColor;
    }

    /// <summary>
    /// Speichert einen Log-Eintrag begrenzt im Speicher, damit die Web-UI ihn anzeigen kann.
    /// </summary>
    private void Store(PlaygroundLogEntry entry)
    {
        lock (syncRoot)
        {
            entries.Enqueue(entry);
            while (entries.Count > MaximumEntries)
            {
                entries.Dequeue();
            }
        }
    }

    /// <summary>
    /// Ordnet jedem Log-Level eine gut unterscheidbare Console-Farbe zu.
    /// </summary>
    private static ConsoleColor GetColor(PlaygroundLogLevel level)
    {
        return level switch
        {
            PlaygroundLogLevel.Trace => ConsoleColor.DarkGray,
            PlaygroundLogLevel.Debug => ConsoleColor.Gray,
            PlaygroundLogLevel.Information => ConsoleColor.White,
            PlaygroundLogLevel.Warning => ConsoleColor.Yellow,
            PlaygroundLogLevel.Error => ConsoleColor.Red,
            _ => ConsoleColor.White
        };
    }
}

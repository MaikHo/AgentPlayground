using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Persistiert kurze Benutzer-Memories lokal als JSON-Datei.
/// </summary>
internal sealed class MemoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ConcurrentDictionary<Guid, MemoryEntry> memories = new();
    private readonly string filePath;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Lädt vorhandene Memories aus der konfigurierten JSON-Datei.
    /// </summary>
    public MemoryStore(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        filePath = Path.GetFullPath(settings.MemoryStore.FilePath);
        this.logger = logger;
        Load();
    }

    /// <summary>
    /// Erstellt eine neue Memory, falls der Inhalt nicht leer ist.
    /// </summary>
    public MemoryEntry? Create(string content, string source)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        var entry = new MemoryEntry(Guid.NewGuid(), content.Trim(), source, DateTimeOffset.UtcNow);
        memories[entry.Id] = entry;
        logger.Information($"Memory gespeichert: {entry.Id}");
        Save();
        return entry;
    }

    /// <summary>
    /// Listet Memories absteigend nach Erstellzeit.
    /// </summary>
    public IReadOnlyList<MemoryEntry> List()
    {
        var snapshot = memories.Values.OrderByDescending(memory => memory.CreatedAt).ToArray();
        logger.Trace($"Memories gelistet: {snapshot.Length}");
        return snapshot;
    }

    /// <summary>
    /// Löscht eine Memory anhand ihrer ID.
    /// </summary>
    public bool Delete(Guid id)
    {
        var removed = memories.TryRemove(id, out _);
        if (removed)
        {
            logger.Information($"Memory gelöscht: {id}");
            Save();
        }

        return removed;
    }

    /// <summary>
    /// Extrahiert eine Memory aus typischen Formulierungen wie "merk dir ...".
    /// </summary>
    public static string? ExtractMemoryRequest(string message)
    {
        var triggers = new[]
        {
            "merk dir",
            "merke dir",
            "bitte merken",
            "das sollst du dir merken",
            "erinnere dich daran",
            "memory:"
        };

        foreach (var trigger in triggers)
        {
            var index = message.IndexOf(trigger, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                continue;
            }

            var content = message[(index + trigger.Length)..]
                .Trim(' ', ':', '-', '–', '.', ',');
            return string.IsNullOrWhiteSpace(content) ? message.Trim() : content;
        }

        return null;
    }

    /// <summary>
    /// Lädt persistierte Memories beim Start.
    /// </summary>
    private void Load()
    {
        if (!File.Exists(filePath))
        {
            logger.Debug($"Keine Memory-Datei vorhanden: {filePath}");
            return;
        }

        try
        {
            var loaded = JsonSerializer.Deserialize<MemoryEntry[]>(File.ReadAllText(filePath), JsonOptions) ?? [];
            foreach (var memory in loaded)
            {
                memories[memory.Id] = memory;
            }

            logger.Information($"Memories geladen: {loaded.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Memories konnten nicht geladen werden: {filePath}", exception);
        }
    }

    /// <summary>
    /// Speichert alle Memories atomar in die konfigurierte JSON-Datei.
    /// </summary>
    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? Directory.GetCurrentDirectory());
            var snapshot = memories.Values.OrderByDescending(memory => memory.CreatedAt).ToArray();
            var tempFilePath = $"{filePath}.tmp";
            File.WriteAllText(tempFilePath, JsonSerializer.Serialize(snapshot, JsonOptions));
            File.Move(tempFilePath, filePath, overwrite: true);
            logger.Trace($"Memories gespeichert: {snapshot.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Memories konnten nicht gespeichert werden: {filePath}", exception);
        }
    }
}

/// <summary>
/// Einzelne lokal gespeicherte Benutzer-Memory.
/// </summary>
internal sealed record MemoryEntry(
    Guid Id,
    string Content,
    string Source,
    DateTimeOffset CreatedAt);

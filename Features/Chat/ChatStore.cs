using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Persistiert Chat-Verläufe lokal als JSON-Datei.
/// </summary>
internal sealed class ChatStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ConcurrentDictionary<Guid, ChatConversation> conversations = new();
    private readonly string filePath;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Lädt vorhandene Chats aus der konfigurierten JSON-Datei.
    /// </summary>
    public ChatStore(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        filePath = Path.GetFullPath(settings.ChatStore.FilePath);
        this.logger = logger;
        Load();
    }

    /// <summary>
    /// Erstellt einen neuen Chat-Verlauf.
    /// </summary>
    public ChatConversation Create(string title, AiProvider provider)
    {
        var now = DateTimeOffset.UtcNow;
        var conversation = new ChatConversation(Guid.NewGuid(), title, provider, [], now, now);
        conversations[conversation.Id] = conversation;
        logger.Information($"Chat erstellt: {conversation.Id} {title}");
        Save();
        return conversation;
    }

    /// <summary>
    /// Listet Chat-Verläufe absteigend nach Aktualisierung.
    /// </summary>
    public IReadOnlyList<ChatConversation> List()
    {
        var snapshot = conversations.Values.OrderByDescending(chat => chat.UpdatedAt).ToArray();
        logger.Trace($"Chats gelistet: {snapshot.Length}");
        return snapshot;
    }

    /// <summary>
    /// Holt einen Chat-Verlauf anhand seiner ID.
    /// </summary>
    public ChatConversation? Get(Guid id)
    {
        return conversations.TryGetValue(id, out var conversation) ? conversation : null;
    }

    /// <summary>
    /// Fügt einem Chat eine neue Nachricht hinzu und aktualisiert den Zeitstempel.
    /// </summary>
    public ChatConversation AddMessage(Guid conversationId, ChatMessageEntry message)
    {
        if (!conversations.TryGetValue(conversationId, out var conversation))
        {
            throw new InvalidOperationException("Chat wurde nicht gefunden.");
        }

        var messages = conversation.Messages.Append(message).ToArray();
        var updated = conversation with { Messages = messages, UpdatedAt = DateTimeOffset.UtcNow };
        conversations[conversationId] = updated;
        Save();
        return updated;
    }

    /// <summary>
    /// Löscht einen Chat-Verlauf.
    /// </summary>
    public bool Delete(Guid id)
    {
        var removed = conversations.TryRemove(id, out _);
        if (removed)
        {
            logger.Information($"Chat gelöscht: {id}");
            Save();
        }

        return removed;
    }

    /// <summary>
    /// Lädt persistierte Chats beim Start.
    /// </summary>
    private void Load()
    {
        if (!File.Exists(filePath))
        {
            logger.Debug($"Keine Chat-Datei vorhanden: {filePath}");
            return;
        }

        try
        {
            var loaded = JsonSerializer.Deserialize<ChatConversation[]>(File.ReadAllText(filePath), JsonOptions) ?? [];
            foreach (var conversation in loaded)
            {
                conversations[conversation.Id] = conversation;
            }

            logger.Information($"Chats geladen: {loaded.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Chats konnten nicht geladen werden: {filePath}", exception);
        }
    }

    /// <summary>
    /// Speichert alle Chats atomar in die konfigurierte JSON-Datei.
    /// </summary>
    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? Directory.GetCurrentDirectory());
            var snapshot = conversations.Values.OrderByDescending(chat => chat.UpdatedAt).ToArray();
            var tempFilePath = $"{filePath}.tmp";
            File.WriteAllText(tempFilePath, JsonSerializer.Serialize(snapshot, JsonOptions));
            File.Move(tempFilePath, filePath, overwrite: true);
            logger.Trace($"Chats gespeichert: {snapshot.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Chats konnten nicht gespeichert werden: {filePath}", exception);
        }
    }
}

/// <summary>
/// Persistierter Chat-Verlauf.
/// </summary>
internal sealed record ChatConversation(
    Guid Id,
    string Title,
    AiProvider Provider,
    IReadOnlyList<ChatMessageEntry> Messages,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Einzelne Chat-Nachricht.
/// </summary>
internal sealed record ChatMessageEntry(
    string Role,
    string Content,
    DateTimeOffset CreatedAt);

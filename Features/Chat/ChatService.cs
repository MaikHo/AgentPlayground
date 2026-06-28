using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Führt persistente Chats gegen OpenAI-kompatible Endpunkte oder Ollama aus.
/// </summary>
internal sealed class ChatService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient httpClient;
    private readonly PlaygroundSettings settings;
    private readonly ChatStore chatStore;
    private readonly MemoryStore memoryStore;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Chat-Service mit HTTP-Client, Stores, Settings und Logger.
    /// </summary>
    public ChatService(
        HttpClient httpClient,
        PlaygroundSettings settings,
        ChatStore chatStore,
        MemoryStore memoryStore,
        IPlaygroundLogger logger)
    {
        this.httpClient = httpClient;
        this.settings = settings;
        this.chatStore = chatStore;
        this.memoryStore = memoryStore;
        this.logger = logger;
    }

    /// <summary>
    /// Erstellt einen neuen Chat mit dem gewählten Provider.
    /// </summary>
    public ChatConversation CreateConversation(AiProvider provider)
    {
        return chatStore.Create($"Chat {DateTime.Now:dd.MM. HH:mm}", provider);
    }

    /// <summary>
    /// Sendet eine Benutzernachricht, speichert sie, ruft die KI auf und speichert die Antwort.
    /// </summary>
    public async Task<ChatConversation> SendAsync(Guid conversationId, string userMessage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            throw new InvalidOperationException("Nachricht darf nicht leer sein.");
        }

        var conversation = chatStore.Get(conversationId)
            ?? throw new InvalidOperationException("Chat wurde nicht gefunden.");
        var memory = MemoryStore.ExtractMemoryRequest(userMessage);
        if (memory is not null)
        {
            memoryStore.Create(memory, $"Chat {conversation.Id}");
        }

        conversation = chatStore.AddMessage(
            conversation.Id,
            new ChatMessageEntry("user", userMessage.Trim(), DateTimeOffset.UtcNow));

        logger.Information($"Chat-Nachricht gesendet: {conversation.Id}, Provider={conversation.Provider}");
        string answer;
        try
        {
            answer = conversation.Provider == AiProvider.Ollama
                ? await SendToOllamaAsync(conversation, cancellationToken)
                : await SendToOpenAiCompatibleAsync(conversation, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.Warning($"Chat-Request Timeout: {exception.Message}");
            throw new InvalidOperationException("Die KI antwortet zu langsam. Der Request wurde nach 5 Minuten abgebrochen.");
        }

        return chatStore.AddMessage(
            conversation.Id,
            new ChatMessageEntry("assistant", answer, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Sendet den Chat an den OpenAI-kompatiblen /chat/completions-Endpunkt.
    /// </summary>
    private async Task<string> SendToOpenAiCompatibleAsync(ChatConversation conversation, CancellationToken cancellationToken)
    {
        var endpoint = settings.Endpoint.TrimEnd('/');
        var payload = new
        {
            model = settings.Model,
            messages = BuildMessages(conversation)
                .Select(message => new { role = message.Role, content = message.Content })
                .ToArray(),
            stream = false
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Content = CreateJsonContent(payload);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.Warning($"OpenAI-kompatibler Chat fehlgeschlagen: {(int)response.StatusCode}");
            throw new InvalidOperationException($"KI-Antwort fehlgeschlagen: {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        using var document = JsonDocument.Parse(body);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        logger.Debug("OpenAI-kompatible Chat-Antwort empfangen.");
        return string.IsNullOrWhiteSpace(content) ? "<leere Antwort>" : content;
    }

    /// <summary>
    /// Sendet den Chat an Ollamas /api/chat-Endpunkt.
    /// </summary>
    private async Task<string> SendToOllamaAsync(ChatConversation conversation, CancellationToken cancellationToken)
    {
        var endpoint = settings.Ollama.Endpoint.TrimEnd('/');
        var payload = new
        {
            model = settings.Ollama.Model,
            messages = BuildMessages(conversation)
                .Select(message => new { role = message.Role, content = message.Content })
                .ToArray(),
            stream = false
        };

        using var response = await httpClient.PostAsync($"{endpoint}/api/chat", CreateJsonContent(payload), cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.Warning($"Ollama-Chat fehlgeschlagen: {(int)response.StatusCode}");
            throw new InvalidOperationException($"Ollama-Antwort fehlgeschlagen: {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        using var document = JsonDocument.Parse(body);
        var content = document.RootElement
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        logger.Debug("Ollama-Chat-Antwort empfangen.");
        return string.IsNullOrWhiteSpace(content) ? "<leere Antwort>" : content;
    }

    /// <summary>
    /// Baut System-, Memory- und Chat-Nachrichten für den Provider-Request.
    /// </summary>
    private IReadOnlyList<ChatMessageEntry> BuildMessages(ChatConversation conversation)
    {
        var messages = new List<ChatMessageEntry>
        {
            new("system", "Du bist ein lokaler KI-Assistent im Agent-Playground. Antworte knapp, technisch korrekt und auf Deutsch.", DateTimeOffset.UtcNow)
        };

        var memories = memoryStore.List();
        if (memories.Count > 0)
        {
            var memoryText = string.Join(Environment.NewLine, memories.Select(memory => $"- {memory.Content}"));
            messages.Add(new ChatMessageEntry("system", $"Gespeicherte Memories über den Benutzer:{Environment.NewLine}{memoryText}", DateTimeOffset.UtcNow));
        }

        messages.AddRange(conversation.Messages);
        return messages;
    }

    /// <summary>
    /// Serialisiert ein anonymes Payload-Objekt als JSON-HTTP-Content.
    /// </summary>
    private static StringContent CreateJsonContent(object payload)
    {
        return new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");
    }
}

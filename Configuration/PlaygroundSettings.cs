using Microsoft.Extensions.Configuration;

/// <summary>
/// Enthält die zentralen Key-Value-Settings für Modell, Endpoint, Logging und technische Limits.
/// </summary>
internal sealed record PlaygroundSettings(
    string Endpoint,
    string Model,
    string ApiKey,
    PlaygroundLogLevel MinimumLogLevel,
    FunctionInvocationSettings FunctionInvocation,
    ToolLimitSettings ToolLimits,
    TraceSettings Trace,
    ApprovalStoreSettings ApprovalStore,
    OllamaSettings Ollama,
    ChatStoreSettings ChatStore,
    MemoryStoreSettings MemoryStore)
{
    /// <summary>
    /// Fallback-Konfiguration, wenn JSON-Settings oder Umgebungsvariablen fehlen.
    /// </summary>
    public static PlaygroundSettings Default { get; } = new(
        Endpoint: "http://localhost:1234/v1",
        Model: "qwen/qwen3.5-9b",
        ApiKey: "lm-studio",
        MinimumLogLevel: PlaygroundLogLevel.Information,
        FunctionInvocation: new FunctionInvocationSettings(
            MaximumIterationsPerRequest: 8,
            MaximumConsecutiveErrorsPerRequest: 2,
            TerminateOnUnknownCalls: true),
        ToolLimits: new ToolLimitSettings(
            MaximumWorkspaceFiles: 80,
            MaximumTextFileCharacters: 4000),
        Trace: new TraceSettings(
            MaximumPreviewCharacters: 500),
        ApprovalStore: new ApprovalStoreSettings(
            FilePath: "Data/approvals.json"),
        Ollama: new OllamaSettings(
            Endpoint: "http://localhost:11434",
            Model: "llama3.2"),
        ChatStore: new ChatStoreSettings(
            FilePath: "Data/chats.json",
            DefaultProvider: AiProvider.OpenAiCompatible),
        MemoryStore: new MemoryStoreSettings(
            FilePath: "Data/memories.json"));

    /// <summary>
    /// Lädt Settings aus appsettings.json, appsettings.Development.json und AGENT_PLAYGROUND__*-Umgebungsvariablen.
    /// </summary>
    public static PlaygroundSettings Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables("AGENT_PLAYGROUND__")
            .Build();

        return FromConfiguration(configuration);
    }

    /// <summary>
    /// Erzeugt typisierte Settings aus dem Microsoft-Configuration-Key-Value-System.
    /// </summary>
    public static PlaygroundSettings FromConfiguration(IConfiguration configuration)
    {
        return new PlaygroundSettings(
            Endpoint: configuration["AgentPlayground:Endpoint"] ?? Default.Endpoint,
            Model: configuration["AgentPlayground:Model"] ?? Default.Model,
            ApiKey: configuration["AgentPlayground:ApiKey"] ?? Default.ApiKey,
            MinimumLogLevel: ParseLogLevel(configuration["AgentPlayground:MinimumLogLevel"]),
            FunctionInvocation: new FunctionInvocationSettings(
                MaximumIterationsPerRequest: ReadInt(
                    configuration,
                    "AgentPlayground:FunctionInvocation:MaximumIterationsPerRequest",
                    Default.FunctionInvocation.MaximumIterationsPerRequest),
                MaximumConsecutiveErrorsPerRequest: ReadInt(
                    configuration,
                    "AgentPlayground:FunctionInvocation:MaximumConsecutiveErrorsPerRequest",
                    Default.FunctionInvocation.MaximumConsecutiveErrorsPerRequest),
                TerminateOnUnknownCalls: ReadBool(
                    configuration,
                    "AgentPlayground:FunctionInvocation:TerminateOnUnknownCalls",
                    Default.FunctionInvocation.TerminateOnUnknownCalls)),
            ToolLimits: new ToolLimitSettings(
                MaximumWorkspaceFiles: ReadInt(
                    configuration,
                    "AgentPlayground:ToolLimits:MaximumWorkspaceFiles",
                    Default.ToolLimits.MaximumWorkspaceFiles),
                MaximumTextFileCharacters: ReadInt(
                    configuration,
                    "AgentPlayground:ToolLimits:MaximumTextFileCharacters",
                    Default.ToolLimits.MaximumTextFileCharacters)),
            Trace: new TraceSettings(
                MaximumPreviewCharacters: ReadInt(
                    configuration,
                    "AgentPlayground:Trace:MaximumPreviewCharacters",
                    Default.Trace.MaximumPreviewCharacters)),
            ApprovalStore: new ApprovalStoreSettings(
                FilePath: configuration["AgentPlayground:ApprovalStore:FilePath"]
                    ?? Default.ApprovalStore.FilePath),
            Ollama: new OllamaSettings(
                Endpoint: configuration["AgentPlayground:Ollama:Endpoint"] ?? Default.Ollama.Endpoint,
                Model: configuration["AgentPlayground:Ollama:Model"] ?? Default.Ollama.Model),
            ChatStore: new ChatStoreSettings(
                FilePath: configuration["AgentPlayground:ChatStore:FilePath"] ?? Default.ChatStore.FilePath,
                DefaultProvider: ParseProvider(configuration["AgentPlayground:ChatStore:DefaultProvider"])),
            MemoryStore: new MemoryStoreSettings(
                FilePath: configuration["AgentPlayground:MemoryStore:FilePath"] ?? Default.MemoryStore.FilePath));
    }

    /// <summary>
    /// Liest einen Log-Level-String robust und fällt bei ungültigen Werten auf den Default zurück.
    /// </summary>
    private static PlaygroundLogLevel ParseLogLevel(string? value)
    {
        return Enum.TryParse<PlaygroundLogLevel>(value, ignoreCase: true, out var level)
            ? level
            : Default.MinimumLogLevel;
    }

    /// <summary>
    /// Liest den bevorzugten Chat-Provider robust und fällt bei ungültigen Werten zurück.
    /// </summary>
    private static AiProvider ParseProvider(string? value)
    {
        return Enum.TryParse<AiProvider>(value, ignoreCase: true, out var provider)
            ? provider
            : Default.ChatStore.DefaultProvider;
    }

    /// <summary>
    /// Liest eine positive Ganzzahl aus der Configuration.
    /// </summary>
    private static int ReadInt(IConfiguration configuration, string key, int fallback)
    {
        return int.TryParse(configuration[key], out var value) && value > 0
            ? value
            : fallback;
    }

    /// <summary>
    /// Liest einen Boolean-Wert aus der Configuration.
    /// </summary>
    private static bool ReadBool(IConfiguration configuration, string key, bool fallback)
    {
        return bool.TryParse(configuration[key], out var value)
            ? value
            : fallback;
    }
}

/// <summary>
/// Steuert die automatische Tool-Ausführung des Microsoft-AI-ChatClientBuilders.
/// </summary>
internal sealed record FunctionInvocationSettings(
    int MaximumIterationsPerRequest,
    int MaximumConsecutiveErrorsPerRequest,
    bool TerminateOnUnknownCalls);

/// <summary>
/// Begrenzt Tool-Ausgaben, damit lokale Modelle und Console-Ausgaben überschaubar bleiben.
/// </summary>
internal sealed record ToolLimitSettings(
    int MaximumWorkspaceFiles,
    int MaximumTextFileCharacters);

/// <summary>
/// Steuert, wie stark lange Agent-Ausgaben in Console und Web gekürzt werden.
/// </summary>
internal sealed record TraceSettings(int MaximumPreviewCharacters);

/// <summary>
/// Steuert die Persistenz der Human-in-the-loop-Approval-Anfragen.
/// </summary>
internal sealed record ApprovalStoreSettings(string FilePath);

/// <summary>
/// Beschreibt den Ollama-Endpunkt für lokale Chat- und Healthchecks.
/// </summary>
internal sealed record OllamaSettings(string Endpoint, string Model);

/// <summary>
/// Steuert die lokale Persistenz und den Standardprovider für Chats.
/// </summary>
internal sealed record ChatStoreSettings(string FilePath, AiProvider DefaultProvider);

/// <summary>
/// Steuert die lokale Persistenz von Chat-Memories.
/// </summary>
internal sealed record MemoryStoreSettings(string FilePath);

/// <summary>
/// Unterstützte lokale KI-Provider für Healthcheck und Chat.
/// </summary>
internal enum AiProvider
{
    OpenAiCompatible,
    Ollama
}

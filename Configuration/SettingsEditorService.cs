using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>
/// Liest und schreibt die editierbaren Playground-Settings in appsettings.json.
/// </summary>
internal sealed class SettingsEditorService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly IPlaygroundLogger logger;
    private readonly string filePath;

    /// <summary>
    /// Erstellt den Editor für die lokale appsettings.json.
    /// </summary>
    public SettingsEditorService(IPlaygroundLogger logger)
    {
        this.logger = logger;
        filePath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
    }

    /// <summary>
    /// Lädt die aktuell wirksamen Settings aus Configuration, inklusive Development- und Environment-Overrides.
    /// </summary>
    public SettingsEditModel Load()
    {
        var settings = PlaygroundSettings.Load();
        logger.Debug("Settings für Editor geladen.");
        return SettingsEditModel.FromSettings(settings);
    }

    /// <summary>
    /// Speichert die editierbaren Werte in appsettings.json und erhält fremde JSON-Abschnitte.
    /// </summary>
    public void Save(SettingsEditModel model)
    {
        var root = LoadRoot();
        root["AgentPlayground"] = CreateAgentPlaygroundNode(model);
        File.WriteAllText(filePath, root.ToJsonString(JsonOptions));
        logger.Information("appsettings.json wurde über die Settings-Seite aktualisiert.");
    }

    /// <summary>
    /// Lädt die JSON-Wurzel oder erzeugt eine leere Struktur.
    /// </summary>
    private JsonObject LoadRoot()
    {
        if (!File.Exists(filePath))
        {
            logger.Warning("appsettings.json fehlt; Settings-Service erzeugt eine neue Datei.");
            return new JsonObject();
        }

        var root = JsonNode.Parse(File.ReadAllText(filePath))?.AsObject();
        return root ?? new JsonObject();
    }

    /// <summary>
    /// Erzeugt den AgentPlayground-JSON-Knoten aus dem Formularmodell.
    /// </summary>
    private static JsonObject CreateAgentPlaygroundNode(SettingsEditModel model)
    {
        return new JsonObject
        {
            ["Endpoint"] = model.Endpoint,
            ["Model"] = model.Model,
            ["ApiKey"] = model.ApiKey,
            ["MinimumLogLevel"] = model.MinimumLogLevel.ToString(),
            ["FunctionInvocation"] = new JsonObject
            {
                ["MaximumIterationsPerRequest"] = model.MaximumIterationsPerRequest,
                ["MaximumConsecutiveErrorsPerRequest"] = model.MaximumConsecutiveErrorsPerRequest,
                ["TerminateOnUnknownCalls"] = model.TerminateOnUnknownCalls
            },
            ["ToolLimits"] = new JsonObject
            {
                ["MaximumWorkspaceFiles"] = model.MaximumWorkspaceFiles,
                ["MaximumTextFileCharacters"] = model.MaximumTextFileCharacters
            },
            ["Trace"] = new JsonObject
            {
                ["MaximumPreviewCharacters"] = model.MaximumPreviewCharacters
            },
            ["ApprovalStore"] = new JsonObject
            {
                ["FilePath"] = model.ApprovalStoreFilePath
            },
            ["Ollama"] = new JsonObject
            {
                ["Endpoint"] = model.OllamaEndpoint,
                ["Model"] = model.OllamaModel
            },
            ["ChatStore"] = new JsonObject
            {
                ["FilePath"] = model.ChatStoreFilePath,
                ["DefaultProvider"] = model.DefaultProvider.ToString()
            },
            ["MemoryStore"] = new JsonObject
            {
                ["FilePath"] = model.MemoryStoreFilePath
            }
        };
    }
}

/// <summary>
/// Formularmodell für die editierbaren Playground-Settings.
/// </summary>
internal sealed class SettingsEditModel
{
    public string Endpoint { get; set; } = "";

    public string Model { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public PlaygroundLogLevel MinimumLogLevel { get; set; }

    public int MaximumIterationsPerRequest { get; set; }

    public int MaximumConsecutiveErrorsPerRequest { get; set; }

    public bool TerminateOnUnknownCalls { get; set; }

    public int MaximumWorkspaceFiles { get; set; }

    public int MaximumTextFileCharacters { get; set; }

    public int MaximumPreviewCharacters { get; set; }

    public string ApprovalStoreFilePath { get; set; } = "";

    public string OllamaEndpoint { get; set; } = "";

    public string OllamaModel { get; set; } = "";

    public string ChatStoreFilePath { get; set; } = "";

    public AiProvider DefaultProvider { get; set; }

    public string MemoryStoreFilePath { get; set; } = "";

    /// <summary>
    /// Erstellt ein Formularmodell aus den typisierten Settings.
    /// </summary>
    public static SettingsEditModel FromSettings(PlaygroundSettings settings)
    {
        return new SettingsEditModel
        {
            Endpoint = settings.Endpoint,
            Model = settings.Model,
            ApiKey = settings.ApiKey,
            MinimumLogLevel = settings.MinimumLogLevel,
            MaximumIterationsPerRequest = settings.FunctionInvocation.MaximumIterationsPerRequest,
            MaximumConsecutiveErrorsPerRequest = settings.FunctionInvocation.MaximumConsecutiveErrorsPerRequest,
            TerminateOnUnknownCalls = settings.FunctionInvocation.TerminateOnUnknownCalls,
            MaximumWorkspaceFiles = settings.ToolLimits.MaximumWorkspaceFiles,
            MaximumTextFileCharacters = settings.ToolLimits.MaximumTextFileCharacters,
            MaximumPreviewCharacters = settings.Trace.MaximumPreviewCharacters,
            ApprovalStoreFilePath = settings.ApprovalStore.FilePath,
            OllamaEndpoint = settings.Ollama.Endpoint,
            OllamaModel = settings.Ollama.Model,
            ChatStoreFilePath = settings.ChatStore.FilePath,
            DefaultProvider = settings.ChatStore.DefaultProvider,
            MemoryStoreFilePath = settings.MemoryStore.FilePath
        };
    }
}

using System.Net.Http.Headers;
using System.Text.Json;

/// <summary>
/// Prüft, ob die konfigurierten lokalen KI-Provider erreichbar sind.
/// </summary>
internal sealed class AiConnectionHealthService
{
    private readonly HttpClient httpClient;
    private readonly PlaygroundSettings settings;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den Health-Service mit HTTP-Client, Settings und Logger.
    /// </summary>
    public AiConnectionHealthService(HttpClient httpClient, PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        this.httpClient = httpClient;
        this.settings = settings;
        this.logger = logger;
    }

    /// <summary>
    /// Prüft OpenAI-kompatiblen Endpoint und Ollama parallel.
    /// </summary>
    public async Task<IReadOnlyList<AiConnectionStatus>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        logger.Debug("KI-Verbindungen werden geprüft.");
        var openAi = CheckOpenAiCompatibleAsync(cancellationToken);
        var ollama = CheckOllamaAsync(cancellationToken);
        return await Task.WhenAll(openAi, ollama);
    }

    /// <summary>
    /// Prüft den OpenAI-kompatiblen Endpoint über /models.
    /// </summary>
    private async Task<AiConnectionStatus> CheckOpenAiCompatibleAsync(CancellationToken cancellationToken)
    {
        var endpoint = settings.Endpoint.TrimEnd('/');
        return await CheckAsync(
            Provider: AiProvider.OpenAiCompatible,
            Name: "OpenAI-kompatibel",
            Endpoint: endpoint,
            Model: settings.Model,
            RequestFactory: () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, $"{endpoint}/models");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
                return request;
            },
            cancellationToken);
    }

    /// <summary>
    /// Prüft Ollama über /api/tags.
    /// </summary>
    private async Task<AiConnectionStatus> CheckOllamaAsync(CancellationToken cancellationToken)
    {
        var endpoint = settings.Ollama.Endpoint.TrimEnd('/');
        return await CheckAsync(
            Provider: AiProvider.Ollama,
            Name: "Ollama",
            Endpoint: endpoint,
            Model: settings.Ollama.Model,
            RequestFactory: () => new HttpRequestMessage(HttpMethod.Get, $"{endpoint}/api/tags"),
            cancellationToken);
    }

    /// <summary>
    /// Führt einen einzelnen Healthcheck aus und kapselt Fehler in einem Statusobjekt.
    /// </summary>
    private async Task<AiConnectionStatus> CheckAsync(
        AiProvider Provider,
        string Name,
        string Endpoint,
        string Model,
        Func<HttpRequestMessage> RequestFactory,
        CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.Now;

        try
        {
            using var request = RequestFactory();
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var preview = body.Length > 160 ? body[..160] : body;
            logger.Debug($"{Name}-Healthcheck: {(int)response.StatusCode} {response.ReasonPhrase}");

            return new AiConnectionStatus(
                Provider,
                Name,
                Endpoint,
                Model,
                response.IsSuccessStatusCode,
                $"{(int)response.StatusCode} {response.ReasonPhrase}",
                preview,
                DateTimeOffset.Now - startedAt,
                DateTimeOffset.Now);
        }
        catch (Exception exception)
        {
            logger.Warning($"{Name}-Healthcheck fehlgeschlagen: {exception.Message}");
            return new AiConnectionStatus(
                Provider,
                Name,
                Endpoint,
                Model,
                false,
                exception.Message,
                "",
                DateTimeOffset.Now - startedAt,
                DateTimeOffset.Now);
        }
    }
}

/// <summary>
/// Ergebnis eines lokalen KI-Verbindungschecks.
/// </summary>
internal sealed record AiConnectionStatus(
    AiProvider Provider,
    string Name,
    string Endpoint,
    string Model,
    bool IsReachable,
    string Status,
    string Preview,
    TimeSpan Duration,
    DateTimeOffset CheckedAt);

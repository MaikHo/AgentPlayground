using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

/// <summary>
/// Erstellt OpenAI-kompatible Clients und Chat-Clients für den Playground.
/// </summary>
internal sealed class AgentClientFactory
{
    private readonly PlaygroundSettings settings;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Factory mit typisierten Settings und Logger.
    /// </summary>
    public AgentClientFactory(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        this.settings = settings;
        this.logger = logger;
    }

    /// <summary>
    /// Erstellt den OpenAI-kompatiblen Client für LM Studio oder einen anderen kompatiblen Endpoint.
    /// </summary>
    public OpenAIClient CreateOpenAiClient()
    {
        logger.Debug($"Erstelle OpenAI-kompatiblen Client für {settings.Endpoint}.");

        return new OpenAIClient(
            new ApiKeyCredential(settings.ApiKey),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(settings.Endpoint)
            });
    }

    /// <summary>
    /// Erstellt einen Chat-Client mit automatischer Tool-Ausführung und begrenzter Tool-Schleife.
    /// </summary>
    public IChatClient CreateChatClientWithTools()
    {
        logger.Trace("Erstelle Chat-Client mit automatischer Tool-Ausführung.");
        var openAiClient = CreateOpenAiClient();

        return new ChatClientBuilder(openAiClient.GetChatClient(settings.Model).AsIChatClient())
            .UseFunctionInvocation(configure: options =>
            {
                options.MaximumIterationsPerRequest = settings.FunctionInvocation.MaximumIterationsPerRequest;
                options.MaximumConsecutiveErrorsPerRequest = settings.FunctionInvocation.MaximumConsecutiveErrorsPerRequest;
                options.TerminateOnUnknownCalls = settings.FunctionInvocation.TerminateOnUnknownCalls;
            })
            .Build();
    }

    /// <summary>
    /// Erstellt einen Chat-Client ohne automatische Tool-Ausführung.
    /// </summary>
    public IChatClient CreateRawChatClient()
    {
        logger.Trace("Erstelle Raw-Chat-Client ohne automatische Tool-Ausführung.");
        return CreateOpenAiClient().GetChatClient(settings.Model).AsIChatClient();
    }
}

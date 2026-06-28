using Web.Endpoints;
using Web.Services;
using Radzen;

/// <summary>
/// Composition Root für den Minimal-API-Webplayground.
/// </summary>
internal static class WebPlaygroundHost
{
    /// <summary>
    /// Startet den Minimal-API-Webhost für UI, SSE, Approvals und Webhooks.
    /// </summary>
    public static async Task RunAsync(string[] args, PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Der Webhost nutzt bewusst denselben eigenen Logger wie die Console-Demo,
        // damit beide Oberflächen dieselbe Diagnoseausgabe liefern.
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton(logger);
        builder.Services.AddSingleton(_ => new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        });
        builder.Services.AddSingleton<SettingsEditorService>();
        builder.Services.AddSingleton<AgentClientFactory>();
        builder.Services.AddSingleton<PlaygroundTools>();
        builder.Services.AddSingleton<PromptLoader>();
        builder.Services.AddSingleton<AiConnectionHealthService>();
        builder.Services.AddSingleton<ChatStore>();
        builder.Services.AddSingleton<ChatService>();
        builder.Services.AddSingleton<MemoryStore>();
        builder.Services.AddSingleton<LocalRepoSearchService>();
        builder.Services.AddSingleton<TerminalSessionMemory>();
        builder.Services.AddSingleton<AgentTracePrinter>();
        builder.Services.AddSingleton<AgentDemos>();
        builder.Services.AddSingleton<WebLoopRunner>();
        builder.Services.AddSingleton<WebWorkflowRunner>();
        builder.Services.AddSingleton<WebAdvancedDemoRunner>();
        builder.Services.AddSingleton<WebAgentRunner>();
        builder.Services.AddSingleton<ApprovalStore>();
        builder.Services.AddScoped<DialogService>();
        builder.Services.AddScoped<NotificationService>();
        builder.Services.AddScoped<TooltipService>();
        builder.Services.AddScoped<ContextMenuService>();
        builder.Services
            .AddRazorComponents()
            .AddInteractiveServerComponents();

        var app = builder.Build();

        app.UseAntiforgery();

        app.MapAgentEndpoints();
        app.MapApprovalEndpoints();
        app.MapWebhookEndpoints();
        app.MapStaticAssets();
        app.MapRazorComponents<_agent.Components.App>()
            .AddInteractiveServerRenderMode();

        logger.Information($"Web-Playground startet mit Endpoint {settings.Endpoint} und Modell {settings.Model}.");
        await app.RunAsync();
    }
}

/// <summary>
/// Lädt Agent-Instructions aus Markdown-Dateien, damit Prompts ohne C#-Änderung angepasst werden können.
/// </summary>
internal sealed class PromptLoader
{
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt den PromptLoader mit Logger für fehlende oder nicht lesbare Prompt-Dateien.
    /// </summary>
    public PromptLoader(IPlaygroundLogger logger)
    {
        this.logger = logger;
    }

    /// <summary>
    /// Lädt einen Prompt aus dem Agent/Prompts-Verzeichnis und nutzt bei Fehlern einen Fallback.
    /// </summary>
    public string Load(string fileName, string fallback)
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "Agent", "Prompts", fileName);
        logger.Trace($"Prompt wird geladen: {fileName}");

        if (!File.Exists(path))
        {
            logger.Warning($"Prompt-Datei fehlt: {path}");
            return fallback;
        }

        try
        {
            var prompt = File.ReadAllText(path);
            logger.Debug($"Prompt geladen: {fileName}, Zeichen: {prompt.Length}");
            return prompt;
        }
        catch (Exception exception)
        {
            logger.Error($"Prompt-Datei konnte nicht gelesen werden: {path}", exception);
            return fallback;
        }
    }
}

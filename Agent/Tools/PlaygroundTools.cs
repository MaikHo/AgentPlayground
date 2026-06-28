using System.ComponentModel;

/// <summary>
/// Enthält alle Funktionen, die Agenten als Tools aufrufen dürfen.
/// </summary>
internal sealed class PlaygroundTools
{
    private readonly ToolLimitSettings limits;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die Tool-Sammlung mit Zugriff auf Limits und Logger.
    /// </summary>
    public PlaygroundTools(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        limits = settings.ToolLimits;
        this.logger = logger;
    }

    /// <summary>
    /// Liefert die aktuelle lokale Zeit für Uhrzeit-Demos.
    /// </summary>
    [Description("Gibt die aktuelle lokale Uhrzeit und das aktuelle Datum zurück.")]
    public string GetCurrentTime()
    {
        logger.Trace("Tool aufgerufen: GetCurrentTime");
        Console.WriteLine("[TOOL] GetCurrentTime");
        return DateTime.Now.ToString("f");
    }

    /// <summary>
    /// Listet relevante Workspace-Dateien ohne Build-Artefakte und Backup auf.
    /// </summary>
    [Description("Listet relevante Dateien im Workspace auf. Build-Artefakte und Backups werden ausgelassen.")]
    public string[] ListWorkspaceFiles()
    {
        logger.Trace("Tool aufgerufen: ListWorkspaceFiles");
        Console.WriteLine("[TOOL] ListWorkspaceFiles");

        var root = Directory.GetCurrentDirectory();
        var ignoredDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git",
            "bin",
            "obj",
            "Backup"
        };

        // SDK-style .NET-Projekte würden sonst auch Backup/bin/obj-Inhalte sehen.
        // Das wäre für Agent-Aufgaben Rauschen und kann zu falschen Vorschlägen führen.
        var files = Directory
            .EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => !path
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => ignoredDirectories.Contains(segment)))
            .Select(path => Path.GetRelativePath(root, path))
            .Order(StringComparer.OrdinalIgnoreCase)
            .Take(limits.MaximumWorkspaceFiles)
            .ToArray();
        logger.Debug($"Workspace-Dateien gelistet: {files.Length}");
        return files;
    }

    /// <summary>
    /// Liest eine kleine erlaubte Textdatei sicher aus dem Workspace.
    /// </summary>
    [Description("Liest eine kleine Textdatei aus dem Workspace. Die maximale Länge kommt aus den Playground-Settings.")]
    public string ReadSmallTextFile(
        [Description("Relativer Pfad im Workspace.")] string relativePath)
    {
        logger.Trace($"Tool aufgerufen: ReadSmallTextFile {relativePath}");
        Console.WriteLine($"[TOOL] ReadSmallTextFile {relativePath}");

        var root = Directory.GetCurrentDirectory();
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));

        if (!PathSafety.IsInsideDirectory(root, fullPath))
        {
            logger.Warning($"Tool-Zugriff außerhalb des Workspace verhindert: {relativePath}");
            return "Fehler: Zugriff außerhalb des Workspace ist nicht erlaubt.";
        }

        if (!File.Exists(fullPath))
        {
            logger.Warning($"Tool-Datei nicht gefunden: {relativePath}");
            return "Fehler: Datei existiert nicht.";
        }

        var extension = Path.GetExtension(fullPath);
        if (!new[] { ".md", ".cs", ".json", ".csproj", ".txt" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            logger.Warning($"Tool-Dateityp abgelehnt: {relativePath}");
            return "Fehler: Nur kleine Text-/Projektdateien dürfen gelesen werden.";
        }

        var text = File.ReadAllText(fullPath);
        logger.Debug($"Tool-Datei gelesen: {relativePath}, Zeichen: {text.Length}");

        // Begrenzung schützt die lokale Modell-Kontextlänge und hält Tool-Ergebnisse lesbar.
        if (text.Length <= limits.MaximumTextFileCharacters)
        {
            return text;
        }

        logger.Warning($"Tool-Datei gekürzt: {relativePath}, Limit: {limits.MaximumTextFileCharacters}");
        return text[..limits.MaximumTextFileCharacters];
    }

    /// <summary>
    /// Prüft eine Umbenennung sicher als Dry-Run ohne Dateisystemänderung.
    /// </summary>
    [Description("Erzeugt einen sicheren Umbenennungsvorschlag, führt aber keine echte Dateiänderung aus.")]
    public RenamePreview RenameFileDryRun(
        [Description("Aktueller relativer Dateipfad im Workspace.")] string currentRelativePath,
        [Description("Gewünschter neuer relativer Dateipfad im Workspace.")] string newRelativePath)
    {
        logger.Trace($"Tool aufgerufen: RenameFileDryRun {currentRelativePath} -> {newRelativePath}");
        Console.WriteLine($"[TOOL] RenameFileDryRun {currentRelativePath} -> {newRelativePath}");

        var root = Directory.GetCurrentDirectory();
        var currentFullPath = Path.GetFullPath(Path.Combine(root, currentRelativePath));
        var newFullPath = Path.GetFullPath(Path.Combine(root, newRelativePath));

        if (!PathSafety.IsInsideDirectory(root, currentFullPath) || !PathSafety.IsInsideDirectory(root, newFullPath))
        {
            logger.Warning("Dry-Run-Umbenennung außerhalb des Workspace verhindert.");
            return new RenamePreview(false, currentRelativePath, newRelativePath, "Pfad außerhalb des Workspace.");
        }

        if (!File.Exists(currentFullPath))
        {
            logger.Warning($"Dry-Run-Quelldatei nicht gefunden: {currentRelativePath}");
            return new RenamePreview(false, currentRelativePath, newRelativePath, "Quelldatei existiert nicht.");
        }

        if (File.Exists(newFullPath))
        {
            logger.Warning($"Dry-Run-Zieldatei existiert bereits: {newRelativePath}");
            return new RenamePreview(false, currentRelativePath, newRelativePath, "Zieldatei existiert bereits.");
        }

        logger.Information($"Dry-Run-Umbenennung erlaubt: {currentRelativePath} -> {newRelativePath}");
        return new RenamePreview(true, currentRelativePath, newRelativePath, "Dry-Run ok. Es wurde nichts geändert.");
    }

    /// <summary>
    /// Simuliert eine genehmigte Umbenennung für den ApprovalRequired-Tool-Flow.
    /// </summary>
    [Description("Simuliert eine genehmigungspflichtige Datei-Umbenennung. Die Demo führt keine echte Dateiänderung aus.")]
    public string RenameFileWithApproval(
        [Description("Aktueller relativer Dateipfad im Workspace.")] string currentRelativePath,
        [Description("Gewünschter neuer relativer Dateipfad im Workspace.")] string newRelativePath)
    {
        logger.Trace($"Tool aufgerufen: RenameFileWithApproval {currentRelativePath} -> {newRelativePath}");
        Console.WriteLine($"[TOOL] RenameFileWithApproval {currentRelativePath} -> {newRelativePath}");

        var preview = RenameFileDryRun(currentRelativePath, newRelativePath);
        logger.Information($"Approval-Umbenennung simuliert: erlaubt={preview.Allowed}, {currentRelativePath} -> {newRelativePath}");
        return preview.Allowed
            ? $"Genehmigte Demo-Aktion: {currentRelativePath} würde nach {newRelativePath} umbenannt. Es wurde weiterhin nichts geändert."
            : $"Genehmigte Demo-Aktion abgelehnt: {preview.Reason}";
    }
}

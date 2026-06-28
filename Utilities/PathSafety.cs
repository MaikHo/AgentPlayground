/// <summary>
/// Hilfsfunktionen für sichere Workspace-Pfade.
/// </summary>
internal static class PathSafety
{
    /// <summary>
    /// Prüft, ob ein Kandidatenpfad innerhalb eines erlaubten Verzeichnisses liegt.
    /// </summary>
    public static bool IsInsideDirectory(string directory, string candidatePath)
    {
        var directoryPath = Path.GetFullPath(directory);

        if (!directoryPath.EndsWith(Path.DirectorySeparatorChar))
        {
            directoryPath += Path.DirectorySeparatorChar;
        }

        var fullCandidatePath = Path.GetFullPath(candidatePath);
        return fullCandidatePath.StartsWith(directoryPath, StringComparison.OrdinalIgnoreCase);
    }
}

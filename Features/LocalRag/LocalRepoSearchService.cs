using Microsoft.Agents.AI;

/// <summary>
/// Einfache lokale RAG-Suche über Repo-Dateien ohne externe Vektordatenbank.
/// </summary>
internal sealed class LocalRepoSearchService
{
    private static readonly string[] AllowedExtensions = [".md", ".cs", ".json", ".csproj", ".txt"];

    private readonly ToolLimitSettings limits;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Erstellt die lokale Repo-Suche mit den konfigurierten Tool-Limits.
    /// </summary>
    public LocalRepoSearchService(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        limits = settings.ToolLimits;
        this.logger = logger;
    }

    /// <summary>
    /// Sucht relevante Textstellen und liefert sie im Format des Agent Framework TextSearchProvider zurück.
    /// </summary>
    public Task<IEnumerable<TextSearchProvider.TextSearchResult>> SearchForAgentAsync(
        string query,
        CancellationToken cancellationToken)
    {
        var results = Search(query)
            .Select(hit => new TextSearchProvider.TextSearchResult
            {
                SourceName = hit.SourceName,
                SourceLink = hit.SourceLink,
                Text = hit.Text,
                RawRepresentation = hit
            });

        return Task.FromResult<IEnumerable<TextSearchProvider.TextSearchResult>>(results);
    }

    /// <summary>
    /// Sucht relevante Textstellen für direkte Console- oder Web-Ausgabe.
    /// </summary>
    public IReadOnlyList<RepoSearchHit> Search(string query)
    {
        logger.Trace($"Lokale Repo-Suche: {query}");

        // Die lokale Suche ist bewusst simpel: Token zählen statt Embeddings.
        // Das hält die Demo offline-fähig und zeigt trotzdem den RAG-Fluss.
        var terms = query
            .Split([' ', '\t', '\r', '\n', '.', ',', ':', ';', '-', '_', '/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(term => term.Length > 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (terms.Length == 0)
        {
            return [];
        }

        var root = Directory.GetCurrentDirectory();
        var ignoredDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git",
            "bin",
            "obj",
            "Backup"
        };

        return Directory
            .EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => AllowedExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Where(path => !path
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => ignoredDirectories.Contains(segment)))
            .Select(path => ScoreFile(root, path, terms))
            .Where(hit => hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.SourceName, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToArray();
    }

    /// <summary>
    /// Bewertet eine Datei anhand der Anzahl gefundener Suchbegriffe.
    /// </summary>
    private RepoSearchHit ScoreFile(string root, string path, string[] terms)
    {
        var text = File.ReadAllText(path);
        var score = terms.Sum(term => CountOccurrences(text, term));
        var preview = text.Length <= limits.MaximumTextFileCharacters
            ? text
            : text[..limits.MaximumTextFileCharacters];
        var relativePath = Path.GetRelativePath(root, path);

        return new RepoSearchHit(
            SourceName: relativePath,
            SourceLink: relativePath,
            Text: preview,
            Score: score);
    }

    /// <summary>
    /// Zählt Vorkommen eines Suchbegriffs ohne Regex-Overhead.
    /// </summary>
    private static int CountOccurrences(string text, string term)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(term, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += term.Length;
        }

        return count;
    }
}

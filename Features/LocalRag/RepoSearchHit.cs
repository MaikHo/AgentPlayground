/// <summary>
/// Treffer der lokalen Repo-Suche für RAG-Kontext.
/// </summary>
internal sealed record RepoSearchHit(
    string SourceName,
    string SourceLink,
    string Text,
    int Score);

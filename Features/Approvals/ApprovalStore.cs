using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Web.Services;

/// <summary>
/// Hält Approval-Anfragen für die Human-in-the-loop-Demo im Speicher.
/// </summary>
internal sealed class ApprovalStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ConcurrentDictionary<Guid, ApprovalRequest> approvals = new();
    private readonly string filePath;
    private readonly IPlaygroundLogger logger;

    /// <summary>
    /// Lädt vorhandene Approval-Anfragen aus der konfigurierten JSON-Datei.
    /// </summary>
    public ApprovalStore(PlaygroundSettings settings, IPlaygroundLogger logger)
    {
        filePath = Path.GetFullPath(settings.ApprovalStore.FilePath);
        this.logger = logger;
        Load();
    }

    /// <summary>
    /// Erstellt eine neue Approval-Anfrage im Status Pending und persistiert sie.
    /// </summary>
    public ApprovalRequest Create(string title, string details)
    {
        var request = new ApprovalRequest(Guid.NewGuid(), title, details, ApprovalStatus.Pending, DateTimeOffset.UtcNow);
        approvals[request.Id] = request;
        logger.Information($"Approval erstellt: {request.Id} {title}");
        Save();
        return request;
    }

    /// <summary>
    /// Listet alle Approval-Anfragen absteigend nach Erstellzeit.
    /// </summary>
    public IReadOnlyCollection<ApprovalRequest> List()
    {
        var snapshot = approvals.Values.OrderByDescending(request => request.CreatedAt).ToArray();
        logger.Trace($"Approvals gelistet: {snapshot.Length}");
        return snapshot;
    }

    /// <summary>
    /// Setzt eine Approval-Entscheidung, falls die Anfrage existiert.
    /// </summary>
    public ApprovalRequest? Decide(Guid id, ApprovalStatus status)
    {
        if (!approvals.TryGetValue(id, out var request))
        {
            logger.Warning($"Approval-Entscheidung für unbekannte ID ignoriert: {id}");
            return null;
        }

        var updated = request with { Status = status };
        approvals[id] = updated;
        logger.Information($"Approval entschieden: {id} -> {status}");
        Save();
        return updated;
    }

    /// <summary>
    /// Lädt persistierte Approvals beim Start. Fehler werden geloggt und blockieren die Demo nicht.
    /// </summary>
    private void Load()
    {
        if (!File.Exists(filePath))
        {
            logger.Debug($"Keine Approval-Datei vorhanden: {filePath}");
            return;
        }

        try
        {
            var loaded = JsonSerializer.Deserialize<ApprovalRequest[]>(File.ReadAllText(filePath), JsonOptions) ?? [];

            foreach (var approval in loaded)
            {
                approvals[approval.Id] = approval;
            }

            logger.Information($"Approvals geladen: {loaded.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Approvals konnten nicht aus JSON geladen werden: {filePath}", exception);
        }
    }

    /// <summary>
    /// Speichert alle Approvals mit System.Text.Json in eine lokale JSON-Datei.
    /// </summary>
    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? Directory.GetCurrentDirectory());
            var snapshot = approvals.Values.OrderByDescending(request => request.CreatedAt).ToArray();
            var tempFilePath = $"{filePath}.tmp";

            File.WriteAllText(tempFilePath, JsonSerializer.Serialize(snapshot, JsonOptions));
            File.Move(tempFilePath, filePath, overwrite: true);
            logger.Trace($"Approvals gespeichert: {snapshot.Length}");
        }
        catch (Exception exception)
        {
            logger.Error($"Approvals konnten nicht als JSON gespeichert werden: {filePath}", exception);
        }
    }
}

/// <summary>
/// Einzelne Human-in-the-loop-Freigabeanfrage.
/// </summary>
internal sealed record ApprovalRequest(
    Guid Id,
    string Title,
    string Details,
    ApprovalStatus Status,
    DateTimeOffset CreatedAt);

/// <summary>
/// Status einer Approval-Anfrage.
/// </summary>
internal enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected
}

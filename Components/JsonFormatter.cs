using System.Text.Json;

namespace _agent.Components;

/// <summary>
/// Gemeinsamer JSON-Formatter für Dashboard-Ausgaben.
/// </summary>
internal static class JsonFormatter
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    /// <summary>
    /// Serialisiert ein Objekt lesbar für <pre>-Ausgaben.
    /// </summary>
    public static string Format(object value)
    {
        return JsonSerializer.Serialize(value, Options);
    }
}

/// <summary>
/// Erkennt einfache Uhrzeit- und Datumsfragen für die lokale Fallback-Demo.
/// </summary>
internal static class TimeQuestionDetector
{
    /// <summary>
    /// Prüft, ob eine Benutzereingabe wahrscheinlich nach Uhrzeit oder Datum fragt.
    /// </summary>
    public static bool IsTimeQuestion(string input)
    {
        var normalizedInput = input.ToLowerInvariant();

        return normalizedInput.Contains("uhrzeit")
            || normalizedInput.Contains("wie spät")
            || normalizedInput.Contains("zeit")
            || normalizedInput.Contains("datum")
            || normalizedInput.Contains("time")
            || normalizedInput.Contains("date");
    }
}

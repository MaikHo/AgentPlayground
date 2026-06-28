namespace Web.Services;

/// <summary>
/// Einzelnes Server-Sent-Event für die Web-Terminal- und Loop-Demos.
/// </summary>
internal sealed record AgentStreamEvent(string Type, string Message);

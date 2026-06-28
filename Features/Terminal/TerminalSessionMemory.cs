using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Agents.AI;

/// <summary>
/// Verwaltet Agent-Sessions für die terminalartige Web-UI und kann Sessions serialisieren.
/// </summary>
internal sealed class TerminalSessionMemory
{
    private readonly ConcurrentDictionary<string, TerminalSessionState> sessions = new();

    /// <summary>
    /// Holt eine bestehende Session oder erzeugt für die angegebene Agent-Factory eine neue.
    /// </summary>
    public async Task<TerminalSessionState> GetOrCreateAsync(
        string? sessionId,
        Func<AIAgent> agentFactory,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(sessionId) && sessions.TryGetValue(sessionId, out var existing))
        {
            return existing;
        }

        var agent = agentFactory();
        var session = await agent.CreateSessionAsync(cancellationToken);
        var state = new TerminalSessionState(
            SessionId: string.IsNullOrWhiteSpace(sessionId) ? Guid.NewGuid().ToString("N") : sessionId,
            Agent: agent,
            Session: session);

        sessions[state.SessionId] = state;
        return state;
    }

    /// <summary>
    /// Serialisiert die Session, damit sichtbar wird, dass der Dialogzustand speicherbar ist.
    /// </summary>
    public async Task<string> SerializeAsync(TerminalSessionState state, CancellationToken cancellationToken)
    {
        var json = await state.Agent.SerializeSessionAsync(state.Session, JsonSerializerOptions.Web, cancellationToken);
        return json.GetRawText();
    }
}

/// <summary>
/// Gekoppelter Agent plus Session für einen Web-Terminal-Dialog.
/// </summary>
internal sealed record TerminalSessionState(string SessionId, AIAgent Agent, AgentSession Session);

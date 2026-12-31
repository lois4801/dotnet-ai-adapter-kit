namespace DotnetAiAdapterKit.Models;

public enum EscalationPriority
{
    P1Critical = 1,
    P2High = 2,
    P3Normal = 3,
    P4Low = 4
}

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen
}

public sealed record AiRequest(
    string CorrelationId,
    string TenantId,
    string Prompt,
    string DomainContext,
    IReadOnlyDictionary<string, string>? Metadata = null)
{
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(CorrelationId))
            throw new ArgumentException("CorrelationId is required.", nameof(CorrelationId));
        if (string.IsNullOrWhiteSpace(TenantId))
            throw new ArgumentException("TenantId is required.", nameof(TenantId));
        if (string.IsNullOrWhiteSpace(Prompt))
            throw new ArgumentException("Prompt is required.", nameof(Prompt));
    }
}

public sealed record AiResponse(
    string CorrelationId,
    string ProviderId,
    string Content,
    bool UsedFallback,
    double ConfidenceScore,
    int AttemptCount,
    double LatencyMs,
    IReadOnlyList<string> GroundedCitationIds,
    DateTimeOffset GeneratedAtUtc);

public sealed record AiProviderHealth(
    string ProviderId,
    bool IsHealthy,
    CircuitState CircuitState,
    int ConsecutiveFailures,
    string Summary);

public sealed record EscalationEvent(
    string EscalationId,
    string CorrelationId,
    string TicketId,
    EscalationPriority Priority,
    string ReasonCode,
    string AssignedQueue,
    DateTimeOffset TriggeredAtUtc);

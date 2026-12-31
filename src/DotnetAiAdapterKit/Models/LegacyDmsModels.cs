namespace DotnetAiAdapterKit.Models;

/// <summary>
/// Represents a fixed-code payload emitted by a legacy Dealership Management System (DMS).
/// </summary>
public sealed record LegacyDmsTicketDto(
    string DmsRecordId,
    string DealerCode,
    string CustomerName,
    string VehicleVin,
    string LegacyUrgencyCode,
    string RawNotes,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Normalized enterprise service ticket consumed by downstream AI routers and SLA engines.
/// </summary>
public sealed record CanonicalServiceTicket(
    string TicketId,
    string TenantId,
    string CustomerDisplayName,
    string RedactedVin,
    EscalationPriority Priority,
    bool RequiresP1Escalation,
    string NormalizedSummary,
    DateTimeOffset CreatedAtUtc);

public sealed record DmsAdapterResult(
    CanonicalServiceTicket Ticket,
    EscalationEvent? P1Escalation,
    IReadOnlyList<string> NormalizationWarnings);

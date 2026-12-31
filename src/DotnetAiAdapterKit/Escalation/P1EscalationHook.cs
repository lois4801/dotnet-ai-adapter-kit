using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Escalation;

public interface IP1EscalationHook
{
    Task<EscalationEvent> TriggerAsync(CanonicalServiceTicket ticket, string correlationId, string reasonCode, CancellationToken cancellationToken = default);
}

public sealed class InMemoryP1EscalationHook : IP1EscalationHook
{
    private readonly List<EscalationEvent> _events = [];

    public IReadOnlyList<EscalationEvent> Events => _events.AsReadOnly();

    public Task<EscalationEvent> TriggerAsync(
        CanonicalServiceTicket ticket,
        string correlationId,
        string reasonCode,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var evt = new EscalationEvent(
            EscalationId: $"ESC-{ticket.TicketId}-{_events.Count + 1:D3}",
            CorrelationId: correlationId,
            TicketId: ticket.TicketId,
            Priority: EscalationPriority.P1Critical,
            ReasonCode: reasonCode,
            AssignedQueue: "service-director-p1",
            TriggeredAtUtc: DateTimeOffset.UtcNow);

        _events.Add(evt);
        return Task.FromResult(evt);
    }
}

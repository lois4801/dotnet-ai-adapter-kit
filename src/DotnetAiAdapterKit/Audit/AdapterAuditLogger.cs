using System.Text.Json;
using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Audit;

public sealed record AdapterAuditEntry(
    DateTimeOffset TimestampUtc,
    string EventType,
    string CorrelationId,
    string TenantId,
    string ProviderId,
    bool UsedFallback,
    string? EscalationId,
    double LatencyMs);

public sealed class AdapterAuditLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly List<AdapterAuditEntry> _entries = [];

    public IReadOnlyList<AdapterAuditEntry> Entries => _entries.AsReadOnly();

    public AdapterAuditEntry RecordRoutedCall(AiRequest request, AiResponse response, EscalationEvent? escalation = null)
    {
        var entry = new AdapterAuditEntry(
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: response.UsedFallback ? "ai.fallback_routed" : "ai.primary_routed",
            CorrelationId: request.CorrelationId,
            TenantId: request.TenantId,
            ProviderId: response.ProviderId,
            UsedFallback: response.UsedFallback,
            EscalationId: escalation?.EscalationId,
            LatencyMs: response.LatencyMs);

        _entries.Add(entry);
        return entry;
    }

    public string ExportNdjson()
    {
        return string.Join(Environment.NewLine, _entries.Select(e => JsonSerializer.Serialize(e, JsonOptions)));
    }
}

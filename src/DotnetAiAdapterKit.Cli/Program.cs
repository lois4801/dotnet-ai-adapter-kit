using System.Text.Json;
using DotnetAiAdapterKit.Adapters;
using DotnetAiAdapterKit.Audit;
using DotnetAiAdapterKit.Contracts;
using DotnetAiAdapterKit.Escalation;
using DotnetAiAdapterKit.Models;
using DotnetAiAdapterKit.Providers;
using DotnetAiAdapterKit.Resilience;

bool simulateOutage = args.Contains("--simulate-outage", StringComparer.OrdinalIgnoreCase);

IAiProvider primary = new DemoCloudProvider(simulateOutage);
var fallback = new GroundedLocalFallbackProvider();
var router = new ResilientAiRouter(primary, fallback, new ResilienceOptions(MaxRetries: 2, BaseDelayMs: 5, FailureThreshold: 2));
var escalationHook = new InMemoryP1EscalationHook();
var dmsAdapter = new LegacyDmsAdapter(escalationHook);
var auditLogger = new AdapterAuditLogger();

var legacyTicket = new LegacyDmsTicketDto(
    DmsRecordId: "DMS-4091",
    DealerCode: "DLR-ATLANTIC",
    CustomerName: "Morgan Patel",
    VehicleVin: "2T3P1RFV8LW091234",
    LegacyUrgencyCode: "SAFETY_RECALL",
    RawNotes: "Brake safety recall light illuminated on dashboard; customer waiting at service drive.",
    CreatedAtUtc: DateTimeOffset.UtcNow);

var adapted = await dmsAdapter.AdaptAsync(legacyTicket, "corr-cli-4091");
var aiReq = new AiRequest("corr-cli-4091", adapted.Ticket.TenantId, adapted.Ticket.NormalizedSummary, "service-bay");
var aiRes = await router.RouteAsync(aiReq);
auditLogger.RecordRoutedCall(aiReq, aiRes, adapted.P1Escalation);

var report = new
{
    mode = simulateOutage ? "outage-failover-demo" : "healthy-primary-demo",
    ticket = adapted.Ticket,
    p1Escalation = adapted.P1Escalation,
    aiResponse = aiRes,
    primaryHealth = router.GetPrimaryHealthSnapshot(),
    auditRecords = auditLogger.Entries.Count
};

Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));

internal sealed class DemoCloudProvider(bool forceFailure) : IAiProvider
{
    public string ProviderId => "enterprise-cloud-primary";
    public bool IsLocalFallback => false;

    public Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        if (forceFailure)
            throw new HttpRequestException("Simulated upstream 503 outage.");

        return Task.FromResult(new AiResponse(
            request.CorrelationId,
            ProviderId,
            "Primary cloud guidance: assign P1 bay immediately and confirm recall parts inventory.",
            UsedFallback: false,
            ConfidenceScore: 0.96,
            AttemptCount: 1,
            LatencyMs: 18.4,
            GroundedCitationIds: ["DMS-PLAYBOOK-01"],
            GeneratedAtUtc: DateTimeOffset.UtcNow));
    }

    public Task<AiProviderHealth> CheckHealthAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new AiProviderHealth(ProviderId, !forceFailure, forceFailure ? CircuitState.Open : CircuitState.Closed, forceFailure ? 2 : 0, "Demo provider"));
}

using System.Text.Json;
using DotnetAiAdapterKit.Adapters;
using DotnetAiAdapterKit.Audit;
using DotnetAiAdapterKit.Escalation;
using DotnetAiAdapterKit.Models;
using DotnetAiAdapterKit.Providers;
using DotnetAiAdapterKit.Resilience;
using Xunit;

namespace DotnetAiAdapterKit.Tests;

public sealed class AuditAndIntegrationTests
{
    [Fact]
    public async Task EndToEnd_LegacyDmsOutageFlow_TriggersFallbackP1AndValidNdjsonAudit()
    {
        var primary = new FlakyMockProvider(failuresBeforeSuccess: 99);
        var fallback = new GroundedLocalFallbackProvider();
        var router = new ResilientAiRouter(primary, fallback, new ResilienceOptions(MaxRetries: 1, BaseDelayMs: 0, FailureThreshold: 2));
        var hook = new InMemoryP1EscalationHook();
        var adapter = new LegacyDmsAdapter(hook);
        var logger = new AdapterAuditLogger();

        var dto = new LegacyDmsTicketDto("9901", "DLR-WEST", "Taylor Chen", "5YJ3E1EA7LF612345", "TOW_IN", "Vehicle stranded and towed in for brake check", DateTimeOffset.UtcNow);
        var adapted = await adapter.AdaptAsync(dto, "corr-e2e-1");
        var req = new AiRequest("corr-e2e-1", adapted.Ticket.TenantId, adapted.Ticket.NormalizedSummary, "roadside");
        var res = await router.RouteAsync(req);
        var auditEntry = logger.RecordRoutedCall(req, res, adapted.P1Escalation);

        Assert.True(res.UsedFallback);
        Assert.NotNull(adapted.P1Escalation);
        Assert.Equal("ai.fallback_routed", auditEntry.EventType);
        Assert.Equal(adapted.P1Escalation!.EscalationId, auditEntry.EscalationId);

        var ndjson = logger.ExportNdjson();
        using var doc = JsonDocument.Parse(ndjson);
        Assert.Equal("corr-e2e-1", doc.RootElement.GetProperty("correlationId").GetString());
        Assert.True(doc.RootElement.GetProperty("usedFallback").GetBoolean());
    }

    [Fact]
    public async Task FallbackProvider_HealthCheckReportsLoadedPlaybook()
    {
        var fallback = new GroundedLocalFallbackProvider();
        var health = await fallback.CheckHealthAsync();
        Assert.True(health.IsHealthy);
        Assert.Equal(CircuitState.Closed, health.CircuitState);
        Assert.Contains("3 verified entries", health.Summary);
    }
}

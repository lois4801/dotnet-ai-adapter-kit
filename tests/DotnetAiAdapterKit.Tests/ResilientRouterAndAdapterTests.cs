using DotnetAiAdapterKit.Adapters;
using DotnetAiAdapterKit.Contracts;
using DotnetAiAdapterKit.Escalation;
using DotnetAiAdapterKit.Models;
using DotnetAiAdapterKit.Providers;
using DotnetAiAdapterKit.Resilience;
using Xunit;

namespace DotnetAiAdapterKit.Tests;

internal sealed class FlakyMockProvider : IAiProvider
{
    private readonly int _failuresBeforeSuccess;
    private int _calls;

    public string ProviderId => "primary-cloud-mock";
    public bool IsLocalFallback => false;
    public int CallCount => _calls;

    public FlakyMockProvider(int failuresBeforeSuccess) => _failuresBeforeSuccess = failuresBeforeSuccess;

    public Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        _calls++;
        if (_calls <= _failuresBeforeSuccess)
            throw new TimeoutException($"Simulated primary failure #{_calls}");

        return Task.FromResult(new AiResponse(
            request.CorrelationId,
            ProviderId,
            "Primary provider response: inspection bay assigned.",
            UsedFallback: false,
            ConfidenceScore: 0.94,
            AttemptCount: _calls,
            LatencyMs: 12.5,
            GroundedCitationIds: ["CLOUD-01"],
            GeneratedAtUtc: DateTimeOffset.UtcNow));
    }

    public Task<AiProviderHealth> CheckHealthAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new AiProviderHealth(ProviderId, true, CircuitState.Closed, 0, "Mock healthy"));
}

public sealed class ResilientRouterAndAdapterTests
{
    [Fact]
    public async Task Router_RetriesTransientFailureAndSucceedsOnPrimary()
    {
        var primary = new FlakyMockProvider(failuresBeforeSuccess: 1);
        var router = new ResilientAiRouter(primary, new GroundedLocalFallbackProvider(), new ResilienceOptions(MaxRetries: 2, BaseDelayMs: 0, FailureThreshold: 3));

        var res = await router.RouteAsync(new AiRequest("c-1", "DLR-01", "Schedule oil change", "scheduling"));

        Assert.False(res.UsedFallback);
        Assert.Equal("primary-cloud-mock", res.ProviderId);
        Assert.Equal(2, res.AttemptCount);
        Assert.Equal(CircuitState.Closed, router.CurrentState);
    }

    [Fact]
    public async Task Router_OpensCircuitAndFailsOverToGroundedLocalFallback()
    {
        var primary = new FlakyMockProvider(failuresBeforeSuccess: 10);
        var now = DateTimeOffset.UtcNow;
        var router = new ResilientAiRouter(
            primary,
            new GroundedLocalFallbackProvider(),
            new ResilienceOptions(MaxRetries: 2, BaseDelayMs: 0, FailureThreshold: 2, OpenCircuitSeconds: 30),
            clock: () => now);

        var first = await router.RouteAsync(new AiRequest("c-2", "DLR-01", "Urgent brake recall warning", "service-bay"));
        Assert.True(first.UsedFallback);
        Assert.Equal("grounded-local-fallback", first.ProviderId);
        Assert.Contains("KB-SAFETY-001", first.GroundedCitationIds);
        Assert.Equal(CircuitState.Open, router.CurrentState);

        // Second call while circuit is open skips primary immediately
        int callsBefore = primary.CallCount;
        var second = await router.RouteAsync(new AiRequest("c-3", "DLR-01", "Vehicle needs tow from highway", "roadside"));
        Assert.True(second.UsedFallback);
        Assert.Equal(callsBefore, primary.CallCount);
        Assert.Contains("KB-TOW-002", second.GroundedCitationIds);

        // Advance clock past OpenCircuitSeconds -> transitions to HalfOpen
        now = now.AddSeconds(35);
        Assert.Equal(CircuitState.HalfOpen, router.CurrentState);
    }

    [Fact]
    public async Task LegacyDmsAdapter_MapsSafetyRecallToP1AndTriggersEscalationHook()
    {
        var hook = new InMemoryP1EscalationHook();
        var adapter = new LegacyDmsAdapter(hook);
        var dto = new LegacyDmsTicketDto("8842", "dlr-halifax", "Jordan Lee", "1HGCM82633A004352", "SAFETY_RECALL", "Airbag recall alert on dash", DateTimeOffset.UtcNow);

        var result = await adapter.AdaptAsync(dto, "corr-8842");

        Assert.Equal("TKT-8842", result.Ticket.TicketId);
        Assert.Equal("DLR-HALIFAX", result.Ticket.TenantId);
        Assert.Equal("***004352", result.Ticket.RedactedVin);
        Assert.Equal(EscalationPriority.P1Critical, result.Ticket.Priority);
        Assert.True(result.Ticket.RequiresP1Escalation);
        Assert.NotNull(result.P1Escalation);
        Assert.Single(hook.Events);
        Assert.Equal("service-director-p1", result.P1Escalation!.AssignedQueue);
    }

    [Fact]
    public async Task LegacyDmsAdapter_HandlesMissingFieldsWithWarningsAndNoP1Escalation()
    {
        var hook = new InMemoryP1EscalationHook();
        var adapter = new LegacyDmsAdapter(hook);
        var dto = new LegacyDmsTicketDto("1002", "", "", "123", "", "Routine tire rotation", DateTimeOffset.UtcNow);

        var result = await adapter.AdaptAsync(dto, "corr-1002");

        Assert.Equal("UNKNOWN-DEALER", result.Ticket.TenantId);
        Assert.Equal("[REDACTED-VIN]", result.Ticket.RedactedVin);
        Assert.Equal(EscalationPriority.P3Normal, result.Ticket.Priority);
        Assert.Null(result.P1Escalation);
        Assert.Equal(3, result.NormalizationWarnings.Count);
    }
}

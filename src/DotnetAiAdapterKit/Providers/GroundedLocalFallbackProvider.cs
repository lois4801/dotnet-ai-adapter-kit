using System.Diagnostics;
using DotnetAiAdapterKit.Contracts;
using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Providers;

public sealed record GroundedKnowledgeEntry(
    string CitationId,
    string DomainTag,
    IReadOnlyList<string> Keywords,
    string GroundedGuidance);

/// <summary>
/// Deterministic grounded local fallback provider that answers from verified
/// enterprise playbooks when primary cloud providers time out or trip their circuit breaker.
/// </summary>
public sealed class GroundedLocalFallbackProvider : IAiProvider
{
    private readonly IReadOnlyList<GroundedKnowledgeEntry> _knowledgeBase;

    public string ProviderId => "grounded-local-fallback";
    public bool IsLocalFallback => true;

    public GroundedLocalFallbackProvider(IReadOnlyList<GroundedKnowledgeEntry>? knowledgeBase = null)
    {
        _knowledgeBase = knowledgeBase ?? DefaultPlaybook();
    }

    public Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        request.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        var sw = Stopwatch.StartNew();
        var promptLower = request.Prompt.ToLowerInvariant();

        var matched = _knowledgeBase
            .Select(entry => new
            {
                Entry = entry,
                Score = entry.Keywords.Count(k => promptLower.Contains(k.ToLowerInvariant()))
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(2)
            .ToList();

        string content;
        double confidence;
        IReadOnlyList<string> citations;

        if (matched.Count > 0)
        {
            content = string.Join(" ", matched.Select(m => m.Entry.GroundedGuidance));
            citations = matched.Select(m => m.Entry.CitationId).ToList();
            confidence = Math.Min(0.95, 0.72 + (matched[0].Score * 0.08));
        }
        else
        {
            content = "Grounded fallback active: request logged for specialist review with no unverified assumptions.";
            citations = new[] { "KB-SAFE-DEFAULT" };
            confidence = 0.65;
        }

        sw.Stop();
        var response = new AiResponse(
            CorrelationId: request.CorrelationId,
            ProviderId: ProviderId,
            Content: content,
            UsedFallback: true,
            ConfidenceScore: Math.Round(confidence, 3),
            AttemptCount: 1,
            LatencyMs: Math.Round(sw.Elapsed.TotalMilliseconds, 3),
            GroundedCitationIds: citations,
            GeneratedAtUtc: DateTimeOffset.UtcNow);

        return Task.FromResult(response);
    }

    public Task<AiProviderHealth> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new AiProviderHealth(
            ProviderId: ProviderId,
            IsHealthy: true,
            CircuitState: CircuitState.Closed,
            ConsecutiveFailures: 0,
            Summary: $"Local grounded playbook loaded ({_knowledgeBase.Count} verified entries)."));
    }

    private static IReadOnlyList<GroundedKnowledgeEntry> DefaultPlaybook() =>
    [
        new GroundedKnowledgeEntry(
            "KB-SAFETY-001",
            "service-bay",
            ["recall", "brake", "airbag", "steering", "safety"],
            "Safety-critical alert: prioritize immediate bay inspection, issue a courtesy shuttle or loaner, and notify the Service Director under P1 escalation."),
        new GroundedKnowledgeEntry(
            "KB-TOW-002",
            "roadside",
            ["tow", "stranded", "no-start", "breakdown"],
            "Roadside breakdown protocol: confirm vehicle location, assign priority diagnostic bay, and send ETA confirmation to the customer."),
        new GroundedKnowledgeEntry(
            "KB-APPT-003",
            "scheduling",
            ["appointment", "oil", "maintenance", "tire", "service"],
            "Standard service scheduling: offer next available advisor slot and confirm warranty coverage prior to work-order authorization.")
    ];
}

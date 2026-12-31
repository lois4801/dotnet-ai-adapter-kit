using System.Diagnostics;
using DotnetAiAdapterKit.Contracts;
using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Resilience;

public sealed record ResilienceOptions(
    int MaxRetries = 2,
    int BaseDelayMs = 20,
    int FailureThreshold = 3,
    int OpenCircuitSeconds = 30);

/// <summary>
/// Wraps a primary IAiProvider with bounded exponential-backoff retries,
/// a deterministic circuit breaker, and automatic failover to a grounded local provider.
/// </summary>
public sealed class ResilientAiRouter
{
    private readonly IAiProvider _primary;
    private readonly IAiProvider _fallback;
    private readonly ResilienceOptions _options;
    private readonly Func<DateTimeOffset> _clock;
    private readonly object _gate = new();

    private CircuitState _state = CircuitState.Closed;
    private int _consecutiveFailures;
    private DateTimeOffset? _openedAtUtc;

    public ResilientAiRouter(
        IAiProvider primary,
        IAiProvider fallback,
        ResilienceOptions? options = null,
        Func<DateTimeOffset>? clock = null)
    {
        _primary = primary ?? throw new ArgumentNullException(nameof(primary));
        _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        _options = options ?? new ResilienceOptions();
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public CircuitState CurrentState
    {
        get
        {
            lock (_gate)
            {
                EvaluateHalfOpenTransition();
                return _state;
            }
        }
    }

    public async Task<AiResponse> RouteAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        request.Validate();
        var sw = Stopwatch.StartNew();

        bool allowPrimary;
        lock (_gate)
        {
            EvaluateHalfOpenTransition();
            allowPrimary = _state != CircuitState.Open;
        }

        if (!allowPrimary)
        {
            var fb = await _fallback.GenerateAsync(request, cancellationToken);
            sw.Stop();
            return fb with { UsedFallback = true, AttemptCount = 0, LatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3) };
        }

        int totalAttempts = 0;
        for (int attempt = 1; attempt <= _options.MaxRetries + 1; attempt++)
        {
            totalAttempts = attempt;
            try
            {
                var result = await _primary.GenerateAsync(request, cancellationToken);
                lock (_gate)
                {
                    _consecutiveFailures = 0;
                    _state = CircuitState.Closed;
                    _openedAtUtc = null;
                }
                sw.Stop();
                return result with
                {
                    AttemptCount = totalAttempts,
                    UsedFallback = false,
                    LatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3)
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                bool circuitJustOpened;
                lock (_gate)
                {
                    _consecutiveFailures++;
                    if (_consecutiveFailures >= _options.FailureThreshold)
                    {
                        _state = CircuitState.Open;
                        _openedAtUtc = _clock();
                        circuitJustOpened = true;
                    }
                    else
                    {
                        circuitJustOpened = false;
                    }
                }

                if (circuitJustOpened || attempt > _options.MaxRetries)
                {
                    break;
                }

                int delayMs = _options.BaseDelayMs * (1 << (attempt - 1));
                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
            }
        }

        var fallbackResponse = await _fallback.GenerateAsync(request, cancellationToken);
        sw.Stop();
        return fallbackResponse with
        {
            UsedFallback = true,
            AttemptCount = totalAttempts,
            LatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3)
        };
    }

    public AiProviderHealth GetPrimaryHealthSnapshot()
    {
        lock (_gate)
        {
            EvaluateHalfOpenTransition();
            return new AiProviderHealth(
                ProviderId: _primary.ProviderId,
                IsHealthy: _state == CircuitState.Closed,
                CircuitState: _state,
                ConsecutiveFailures: _consecutiveFailures,
                Summary: $"Circuit {_state} (consecutive failures: {_consecutiveFailures}/{_options.FailureThreshold})");
        }
    }

    private void EvaluateHalfOpenTransition()
    {
        if (_state == CircuitState.Open && _openedAtUtc.HasValue)
        {
            var elapsed = _clock() - _openedAtUtc.Value;
            if (elapsed.TotalSeconds >= _options.OpenCircuitSeconds)
            {
                _state = CircuitState.HalfOpen;
            }
        }
    }
}

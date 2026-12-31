using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Contracts;

/// <summary>
/// Multi-provider AI adapter interface decoupling enterprise .NET 8 services
/// from any single model vendor or transport implementation.
/// </summary>
public interface IAiProvider
{
    string ProviderId { get; }

    bool IsLocalFallback { get; }

    Task<AiResponse> GenerateAsync(AiRequest request, CancellationToken cancellationToken = default);

    Task<AiProviderHealth> CheckHealthAsync(CancellationToken cancellationToken = default);
}

using DotnetAiAdapterKit.Escalation;
using DotnetAiAdapterKit.Models;

namespace DotnetAiAdapterKit.Adapters;

/// <summary>
/// Translates legacy Dealership Management System (DMS) fixed-code DTOs into
/// canonical enterprise service tickets, redacts full VINs, and fires P1 escalation hooks.
/// </summary>
public sealed class LegacyDmsAdapter
{
    private static readonly HashSet<string> P1Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SAFETY_RECALL", "TOW_IN", "VIP_WAIT", "BRAKE_FAIL"
    };

    private static readonly HashSet<string> P2Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SAME_DAY", "WARRANTY_HOLD", "FLEET_URGENT"
    };

    private readonly IP1EscalationHook _escalationHook;

    public LegacyDmsAdapter(IP1EscalationHook escalationHook)
    {
        _escalationHook = escalationHook ?? throw new ArgumentNullException(nameof(escalationHook));
    }

    public async Task<DmsAdapterResult> AdaptAsync(
        LegacyDmsTicketDto dto,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var warnings = new List<string>();

        string cleanDealer = string.IsNullOrWhiteSpace(dto.DealerCode) ? "UNKNOWN-DEALER" : dto.DealerCode.Trim().ToUpperInvariant();
        if (cleanDealer == "UNKNOWN-DEALER")
            warnings.Add("Missing DealerCode; defaulted to UNKNOWN-DEALER.");

        string redactedVin = RedactVin(dto.VehicleVin, warnings);
        string urgency = (dto.LegacyUrgencyCode ?? string.Empty).Trim().ToUpperInvariant();

        EscalationPriority priority;
        if (P1Codes.Contains(urgency))
            priority = EscalationPriority.P1Critical;
        else if (P2Codes.Contains(urgency))
            priority = EscalationPriority.P2High;
        else if (string.IsNullOrWhiteSpace(urgency))
        {
            priority = EscalationPriority.P3Normal;
            warnings.Add("Blank LegacyUrgencyCode; defaulted to P3Normal.");
        }
        else
            priority = EscalationPriority.P3Normal;

        bool requiresP1 = priority == EscalationPriority.P1Critical;
        string summary = string.IsNullOrWhiteSpace(dto.RawNotes)
            ? "No legacy service notes provided."
            : dto.RawNotes.Trim();

        var ticket = new CanonicalServiceTicket(
            TicketId: $"TKT-{dto.DmsRecordId.Trim()}",
            TenantId: cleanDealer,
            CustomerDisplayName: string.IsNullOrWhiteSpace(dto.CustomerName) ? "Valued Customer" : dto.CustomerName.Trim(),
            RedactedVin: redactedVin,
            Priority: priority,
            RequiresP1Escalation: requiresP1,
            NormalizedSummary: summary,
            CreatedAtUtc: dto.CreatedAtUtc);

        EscalationEvent? escalation = null;
        if (requiresP1)
        {
            escalation = await _escalationHook.TriggerAsync(ticket, correlationId, urgency, cancellationToken);
        }

        return new DmsAdapterResult(ticket, escalation, warnings);
    }

    private static string RedactVin(string? rawVin, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(rawVin) || rawVin.Trim().Length < 6)
        {
            warnings.Add("Invalid or short VIN; masked as [REDACTED-VIN].");
            return "[REDACTED-VIN]";
        }

        var trimmed = rawVin.Trim().ToUpperInvariant();
        return $"***{trimmed[^6..]}";
    }
}

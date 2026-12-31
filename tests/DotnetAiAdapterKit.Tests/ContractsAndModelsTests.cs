using DotnetAiAdapterKit.Models;
using Xunit;

namespace DotnetAiAdapterKit.Tests;

public sealed class ContractsAndModelsTests
{
    [Fact]
    public void AiRequest_Validate_SucceedsForValidInput()
    {
        var req = new AiRequest("corr-001", "dealer-east", "Check brake recall status", "service-bay");
        var ex = Record.Exception(() => req.Validate());
        Assert.Null(ex);
    }

    [Theory]
    [InlineData("", "dealer-east", "Prompt")]
    [InlineData("corr-1", "", "Prompt")]
    [InlineData("corr-1", "dealer-east", "   ")]
    public void AiRequest_Validate_ThrowsOnMissingRequiredFields(string corr, string tenant, string prompt)
    {
        var req = new AiRequest(corr, tenant, prompt, "service-bay");
        Assert.Throws<ArgumentException>(() => req.Validate());
    }

    [Fact]
    public void EscalationPriority_OrdersP1AsHighestSeverity()
    {
        Assert.True((int)EscalationPriority.P1Critical < (int)EscalationPriority.P2High);
        Assert.True((int)EscalationPriority.P2High < (int)EscalationPriority.P3Normal);
        Assert.True((int)EscalationPriority.P3Normal < (int)EscalationPriority.P4Low);
    }

    [Fact]
    public void LegacyDmsTicketDto_PreservesImmutableFields()
    {
        var now = DateTimeOffset.UtcNow;
        var dto = new LegacyDmsTicketDto("DMS-901", "DLR-04", "Alex Rivera", "1HGCM82633A004352", "SAFETY_RECALL", "Brake warning light on", now);
        Assert.Equal("DMS-901", dto.DmsRecordId);
        Assert.Equal("SAFETY_RECALL", dto.LegacyUrgencyCode);
        Assert.Equal(now, dto.CreatedAtUtc);
    }
}

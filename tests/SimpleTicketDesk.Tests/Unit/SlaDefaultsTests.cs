using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Unit;

// Locks the documented default SLA table so seed rows and fallback targets cannot diverge unnoticed.
public sealed class SlaDefaultsTests
{
    [Theory]
    [InlineData(TicketPriority.Low, 24d, 72d)]
    [InlineData(TicketPriority.Medium, 8d, 48d)]
    [InlineData(TicketPriority.High, 4d, 24d)]
    [InlineData(TicketPriority.Urgent, 1d, 8d)]
    public void For_ReturnsDefaultTargetsPerPriority(TicketPriority priority, double firstResponseHours,
        double resolutionHours)
    {
        var result = SlaDefaults.For(priority);

        Assert.Equal(firstResponseHours, result.FirstResponseHours);
        Assert.Equal(resolutionHours, result.ResolutionHours);
    }

    [Fact]
    public void All_ContainsEveryPriorityWithResolutionAtLeastFirstResponse()
    {
        var priorities = SlaDefaults.All.Select(row => row.Priority).ToList();

        Assert.Equal(Enum.GetValues<TicketPriority>().OrderBy(value => value), priorities.OrderBy(value => value));
        Assert.All(SlaDefaults.All, row =>
        {
            Assert.True(row.FirstResponseHours > 0);
            Assert.True(row.ResolutionHours >= row.FirstResponseHours);
        });
    }

    [Fact]
    public void For_UnknownPriorityFallsBackToMediumDefaults()
    {
        var result = SlaDefaults.For((TicketPriority)999);

        Assert.Equal((8d, 48d), result);
    }
}
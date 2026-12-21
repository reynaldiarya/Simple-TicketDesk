using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Unit;

// Exhaustive transition matrix: every state pair and actor is checked so the workflow table can never silently drift.
public sealed class TicketStatusMachineTests
{
    public static IEnumerable<object[]> AllTransitions()
    {
        foreach (var from in Enum.GetValues<TicketStatus>())
        {
            foreach (var to in Enum.GetValues<TicketStatus>())
            {
                foreach (var actor in Enum.GetValues<TicketTransitionActor>())
                {
                    var allowed = (from, to, actor) switch
                    {
                        (TicketStatus.Open, TicketStatus.InProgress, TicketTransitionActor.Staff) => true,
                        (TicketStatus.InProgress, TicketStatus.WaitingForCustomer, TicketTransitionActor.Staff) => true,
                        (TicketStatus.InProgress, TicketStatus.Resolved, TicketTransitionActor.Staff) => true,
                        (TicketStatus.WaitingForCustomer, TicketStatus.InProgress, TicketTransitionActor.System) =>
                            true,
                        (TicketStatus.Resolved, TicketStatus.InProgress, TicketTransitionActor.Customer) => true,
                        (TicketStatus.Resolved, TicketStatus.Closed, TicketTransitionActor.Customer) => true,
                        (TicketStatus.Resolved, TicketStatus.Closed, TicketTransitionActor.System) => true,
                        _ => false
                    };

                    yield return new object[] { from, to, actor, allowed };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllTransitions))]
    public void CanTransition_MatchesTheWorkflowTable(
        TicketStatus from,
        TicketStatus to,
        TicketTransitionActor actor,
        bool expected)
    {
        Assert.Equal(expected, TicketStatusMachine.CanTransition(from, to, actor));
    }

    [Theory]
    [InlineData(TicketTransitionActor.Customer)]
    [InlineData(TicketTransitionActor.Staff)]
    [InlineData(TicketTransitionActor.System)]
    public void Closed_IsTerminalForEveryActor(TicketTransitionActor actor)
    {
        var nextStatuses = TicketStatusMachine.GetNextStatuses(TicketStatus.Closed, actor);

        Assert.Empty(nextStatuses);
    }

    [Theory]
    [InlineData(TicketStatus.Open, "Open")]
    [InlineData(TicketStatus.InProgress, "In Progress")]
    [InlineData(TicketStatus.WaitingForCustomer, "Waiting for Customer")]
    [InlineData(TicketStatus.Resolved, "Resolved")]
    [InlineData(TicketStatus.Closed, "Closed")]
    public void GetDisplayName_UsesReadableWorkflowLabels(TicketStatus status, string expected)
    {
        Assert.Equal(expected, TicketStatusMachine.GetDisplayName(status));
    }
}
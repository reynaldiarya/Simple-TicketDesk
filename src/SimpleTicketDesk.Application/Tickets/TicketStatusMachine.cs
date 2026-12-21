using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets;

// Who performs a status transition (customer, staff, or system).
public enum TicketTransitionActor
{
    Customer,
    Staff,
    System
}

// Single source of truth for ticket status transitions; UI and services both consult it instead of duplicating rules.
public static class TicketStatusMachine
{
    public static IReadOnlyList<TicketStatus> GetNextStatuses(TicketStatus current, TicketTransitionActor actor)
    {
        return (current, actor) switch
        {
            // Staff = Agent or Admin (permission details such as assignment are enforced by TicketService).
            (TicketStatus.Open, TicketTransitionActor.Staff) => new[] { TicketStatus.InProgress },
            (TicketStatus.InProgress, TicketTransitionActor.Staff) => new[]
                { TicketStatus.WaitingForCustomer, TicketStatus.Resolved },

            // Customers can only close or reopen their own Resolved tickets.
            (TicketStatus.Resolved, TicketTransitionActor.Customer) => new[]
                { TicketStatus.InProgress, TicketStatus.Closed },

            // System transitions: customer reply reopens Waiting for Customer; Stage 4 auto-close handles Resolved -> Closed.
            (TicketStatus.WaitingForCustomer, TicketTransitionActor.System) => new[] { TicketStatus.InProgress },
            (TicketStatus.Resolved, TicketTransitionActor.System) => new[] { TicketStatus.Closed },

            // Everything else, including any transition out of Closed, is rejected.
            _ => Array.Empty<TicketStatus>()
        };
    }

    public static bool CanTransition(TicketStatus from, TicketStatus to, TicketTransitionActor actor)
    {
        return GetNextStatuses(from, actor).Contains(to);
    }

    public static string GetDisplayName(TicketStatus status) => status switch
    {
        TicketStatus.Open => "Open",
        TicketStatus.InProgress => "In Progress",
        TicketStatus.WaitingForCustomer => "Waiting for Customer",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",
        _ => status.ToString()
    };
}
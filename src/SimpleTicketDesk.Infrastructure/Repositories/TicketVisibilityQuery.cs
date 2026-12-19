using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// Shared SQL predicates for row-level ticket visibility so every repository enforces the same scope.
internal static class TicketVisibilityQuery
{
    public static IQueryable<Ticket> ApplyVisibility(this IQueryable<Ticket> query, TicketVisibility visibility)
    {
        if (!string.IsNullOrEmpty(visibility.CreatedByUserId))
        {
            query = query.Where(ticket => ticket.CreatedByUserId == visibility.CreatedByUserId);
        }
        else if (!string.IsNullOrEmpty(visibility.AgentQueueForUserId))
        {
            // Agents see the unassigned queue plus tickets assigned to themselves.
            query = query.Where(ticket =>
                ticket.AssignedAgentId == null ||
                ticket.AssignedAgentId == visibility.AgentQueueForUserId);
        }

        return query;
    }
}

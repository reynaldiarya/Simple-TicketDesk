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
            var agentId = visibility.AgentQueueForUserId;

            if (visibility.AgentTeamId.HasValue)
            {
                var teamId = visibility.AgentTeamId.Value;

                // Team queues are separate: an agent sees their own assignments plus unassigned tickets for their team only.
                query = query.Where(ticket =>
                    ticket.AssignedAgentId == agentId ||
                    (ticket.AssignedAgentId == null && ticket.TeamId == teamId));
            }
            else
            {
                // Agents without a team work the shared general queue (tickets not routed to any team) plus their own assignments.
                query = query.Where(ticket =>
                    ticket.AssignedAgentId == agentId ||
                    (ticket.AssignedAgentId == null && ticket.TeamId == null));
            }
        }

        return query;
    }
}

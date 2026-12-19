namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Row-level visibility derived from the signed-in user's role; applied in SQL by the repository so filtered rows never leave the database.
public sealed class TicketVisibility
{
    public string? CreatedByUserId { get; init; }

    public string? AgentQueueForUserId { get; init; }

    public static TicketVisibility All { get; } = new();

    public static TicketVisibility OwnedBy(string userId) => new() { CreatedByUserId = userId };

    public static TicketVisibility ForAgent(string agentId) => new() { AgentQueueForUserId = agentId };
}

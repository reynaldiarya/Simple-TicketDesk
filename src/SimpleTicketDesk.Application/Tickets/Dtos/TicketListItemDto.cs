using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Lightweight read model for the ticket list table; selects only displayed columns so queries skip descriptions.
public sealed class TicketListItemDto
{
    public int Id { get; init; }

    public string TicketNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public string? AssignedAgentName { get; init; }

    public TicketPriority Priority { get; init; }

    public TicketStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    // Shown as a compact badge in the list so breached tickets stand out without opening each detail page.
    public bool IsSlaBreached { get; init; }
}

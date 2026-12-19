using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Core ticket entity; Identity user ids stay plain strings so Domain keeps no ASP.NET Core Identity dependency (SLA arrives in Stage 4).
public class Ticket
{
    public int Id { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    // Nullable for tickets that existed before Stage 2 added ownership; all new tickets always store the creator's user id.
    public string? CreatedByUserId { get; set; }

    // Assignment UI arrives in Stage 3; the column exists now so agent visibility policies can already filter on it.
    public string? AssignedAgentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Soft delete: data stays for history, while the global query filter hides it from lists and detail pages.
    public bool IsDeleted { get; set; }
}

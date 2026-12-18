using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Core ticket entity; creator/agent/SLA fields arrive in stages 2-4 so the model does not carry empty columns yet.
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

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Soft delete: data stays for history, while the global query filter hides it from lists and detail pages.
    public bool IsDeleted { get; set; }
}

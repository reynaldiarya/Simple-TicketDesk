using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Immutable workflow history entry (PRD section 8): which ticket changed, who acted, what changed, and when.
public class AuditLog
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket? Ticket { get; set; }

    // Null actor means an automated action by the background worker; UI and API present this as "System".
    public string? ActorUserId { get; set; }

    public AuditAction Action { get; set; }

    // Snapshot labels keep history readable even if display names change later (for example an agent's full name).
    public string OldValue { get; set; } = string.Empty;

    public string NewValue { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}

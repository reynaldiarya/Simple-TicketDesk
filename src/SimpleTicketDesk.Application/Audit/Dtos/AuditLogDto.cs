using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Audit.Dtos;

// Read model for audit history; values are human-readable snapshots so the UI and API do not re-resolve old agents/statuses.
public sealed class AuditLogDto
{
    public int Id { get; init; }

    public int TicketId { get; init; }

    public string TicketNumber { get; init; } = string.Empty;

    public string ActorName { get; init; } = string.Empty;

    public AuditAction Action { get; init; }

    public string OldValue { get; init; } = string.Empty;

    public string NewValue { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

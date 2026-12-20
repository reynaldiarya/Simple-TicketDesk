using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Read-only REST representation of a ticket detail; excludes UI-only workflow flags while keeping the same visibility/filtering as the web page.
public sealed class TicketApiDetailsDto
{
    public int Id { get; init; }

    public string TicketNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string CreatedByName { get; init; } = string.Empty;

    public TicketPriority Priority { get; init; }

    public TicketStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public DateTime? FirstResponseDueAt { get; init; }

    public DateTime? ResolutionDueAt { get; init; }

    public DateTime? FirstRespondedAt { get; init; }

    public DateTime? ResolvedAt { get; init; }

    public bool IsSlaBreached { get; init; }

    public DateTime? SlaBreachedAt { get; init; }

    public string? AssignedAgentId { get; init; }

    public string? AssignedAgentName { get; init; }

    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = Array.Empty<AttachmentDto>();

    // Internal notes are omitted by the service for customers before this DTO is built (PRD 7.2).
    public IReadOnlyList<TicketCommentDto> Comments { get; init; } = Array.Empty<TicketCommentDto>();

    // Empty for customers; staff see the workflow audit trail on the detail endpoint.
    public IReadOnlyList<AuditLogDto> AuditLogs { get; init; } = Array.Empty<AuditLogDto>();
}

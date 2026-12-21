using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Application.Users.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Read model for the ticket detail page; includes workflow options computed for the signed-in user and filtered conversation.
public sealed class TicketDetailsDto
{
    public int Id { get; init; }

    public string TicketNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string CreatedByName { get; init; } = string.Empty;

    // Owner id is used to decide whether the signed-in user may submit the post-closure satisfaction survey.
    public string? CreatedByUserId { get; init; }

    // Team snapshot that routes the ticket to a team queue; null means the shared general queue.
    public int? TeamId { get; init; }

    public string? TeamName { get; init; }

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

    // Ticket-level attachments (not tied to a comment); comment attachments live on each comment DTO.
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = Array.Empty<AttachmentDto>();

    public IReadOnlyList<TicketCommentDto> Comments { get; init; } = Array.Empty<TicketCommentDto>();

    // Workflow history is populated only for staff; customers receive an empty list because audit data is staff-facing.
    public IReadOnlyList<AuditLogDto> AuditLogs { get; init; } = Array.Empty<AuditLogDto>();

    // Status transitions allowed for the current user from the current status; empty when none apply.
    public IReadOnlyList<TicketStatus> AllowedNextStatuses { get; init; } = Array.Empty<TicketStatus>();

    public bool CanTakeTicket { get; init; }

    public bool CanAssign { get; init; }

    public bool CanComment { get; init; }

    public bool CanAddInternalNote { get; init; }

    public bool IsAssignedToCurrentUser { get; init; }

    public bool IsStaff { get; init; }

    // Populated only for admins so the assignment picker can list current Agent-role users.
    public IReadOnlyList<UserDto> AssignableAgents { get; init; } = Array.Empty<UserDto>();

    // Active canned responses offered to staff when replying to an open ticket.
    public IReadOnlyList<CannedResponseDto> CannedResponses { get; init; } = Array.Empty<CannedResponseDto>();

    // Post-closure satisfaction survey, if the customer has already submitted one.
    public SatisfactionSurveyDto? Survey { get; init; }

    public bool CanSubmitSurvey { get; init; }
}

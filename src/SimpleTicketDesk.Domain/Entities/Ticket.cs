using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Core ticket entity; Identity user ids stay plain strings so Domain keeps no ASP.NET Core Identity dependency.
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

    // Snapshot of the category's team at creation/edit time; routes the ticket to the owning team's queue.
    public int? TeamId { get; set; }

    public Team? Team { get; set; }

    // Nullable for tickets that existed before Stage 2 added ownership; all new tickets always store the creator's user id.
    public string? CreatedByUserId { get; set; }

    // At most one agent is responsible at a time; assignment rules live in TicketService (Stage 3).
    public string? AssignedAgentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // SLA stage 4: targets are snapshotted when the ticket is created so later policy edits do not rewrite old deadlines.
    public DateTime? FirstResponseDueAt { get; set; }

    public DateTime? ResolutionDueAt { get; set; }

    // Filled the first time staff replies publicly or moves the ticket out of Open, which stops the first-response clock.
    public DateTime? FirstRespondedAt { get; set; }

    // Set when the ticket enters Resolved; the auto-close worker counts its N-day grace period from this timestamp.
    public DateTime? ResolvedAt { get; set; }

    // Breach flag prevents the background scanner from raising priority more than once for the same ticket.
    public bool IsSlaBreached { get; set; }

    public DateTime? SlaBreachedAt { get; set; }

    // Soft delete: data stays for history, while the global query filter hides it from lists and detail pages.
    public bool IsDeleted { get; set; }

    // Conversation history is loaded separately from the ticket row so list queries stay light.
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();

    // Ticket-level attachments (CommentId is null) and comment attachments both point at the ticket.
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    // Stage 5 workflow history (status, assignment, priority changes) is loaded only for staff-facing views and admin reports.
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

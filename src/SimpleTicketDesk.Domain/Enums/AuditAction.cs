namespace SimpleTicketDesk.Domain.Enums;

// Audit actions required by PRD 7.7: every status, assignment, and priority change is recorded with actor and time.
public enum AuditAction
{
    StatusChanged = 1,
    AssignmentChanged = 2,
    PriorityChanged = 3
}

namespace SimpleTicketDesk.Domain.Enums;

// Audit actions covering every status, assignment, and priority change, recorded with actor and time.
public enum AuditAction
{
    StatusChanged = 1,
    AssignmentChanged = 2,
    PriorityChanged = 3
}

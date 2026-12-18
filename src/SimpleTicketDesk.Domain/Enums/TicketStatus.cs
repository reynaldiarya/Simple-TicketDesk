namespace SimpleTicketDesk.Domain.Enums;

// Ticket statuses from the PRD; transitions are validated in the service layer starting in Stage 3, not in the UI.
public enum TicketStatus
{
    Open,
    InProgress,
    WaitingForCustomer,
    Resolved,
    Closed
}

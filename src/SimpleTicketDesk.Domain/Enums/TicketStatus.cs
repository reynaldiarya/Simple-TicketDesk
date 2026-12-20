namespace SimpleTicketDesk.Domain.Enums;

// Ticket statuses in workflow order; transitions are validated in the service layer, not in the UI.
public enum TicketStatus
{
    Open,
    InProgress,
    WaitingForCustomer,
    Resolved,
    Closed
}

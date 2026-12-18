namespace SimpleTicketDesk.Domain.Enums;

// Status tiket sesuai PRD; transisi divalidasi service layer mulai Tahap 3, bukan di UI.
public enum TicketStatus
{
    Open,
    InProgress,
    WaitingForCustomer,
    Resolved,
    Closed
}

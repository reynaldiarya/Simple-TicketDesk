using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Automation;

// Domain-facing contract for one background automation pass; Infrastructure hosts the scheduling loop and calls this.
public interface ITicketAutomationService
{
    Task<TicketAutomationRunResult> RunOnceAsync(CancellationToken cancellationToken = default);
}

public sealed record TicketAutomationRunResult(int EscalatedCount, int AutoClosedCount);

namespace SimpleTicketDesk.Application.Automation;

// Background automation cadence and auto-close grace period from the "Automation" configuration section.
public sealed class TicketAutomationOptions
{
    public const string SectionName = "Automation";

    public int ScanIntervalSeconds { get; set; } = 60;

    public double ResolvedAutoCloseAfterDays { get; set; } = 3;
}

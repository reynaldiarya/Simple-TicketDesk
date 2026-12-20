namespace SimpleTicketDesk.Application.Notifications;

// SMTP settings from the "Email" configuration section; Enabled=false lets local development skip external mail servers.
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; } = true;

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 1025;

    public bool UseStartTls { get; set; }

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string FromEmail { get; set; } = "no-reply@simpleticketdesk.local";

    public string FromName { get; set; } = "Simple Ticket Desk";

    public int MaxAttempts { get; set; } = 3;

    public int RetryDelaySeconds { get; set; } = 2;
}

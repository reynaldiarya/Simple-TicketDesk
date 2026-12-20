namespace SimpleTicketDesk.Application.Notifications;

// Plain-text email payload passed from business services to the background dispatcher; no SMTP details leak into Application logic.
public sealed record EmailMessage(string ToEmail, string ToName, string Subject, string Body);

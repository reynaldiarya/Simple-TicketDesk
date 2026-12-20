namespace SimpleTicketDesk.Application.Notifications;

// Transport contract implemented by the SMTP sender; the background dispatcher owns retry behavior.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

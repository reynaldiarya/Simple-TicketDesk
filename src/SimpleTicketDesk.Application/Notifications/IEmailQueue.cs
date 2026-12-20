namespace SimpleTicketDesk.Application.Notifications;

// Producer side of the email queue; requests only enqueue and never wait for SMTP.
public interface IEmailQueue
{
    ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

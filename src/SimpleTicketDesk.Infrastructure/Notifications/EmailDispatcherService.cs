using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Notifications;

namespace SimpleTicketDesk.Infrastructure.Notifications;

// BackgroundService consumer (Laravel queue:work equivalent): drains the Channel, retries failed sends, and logs outcomes.
public sealed class EmailDispatcherService : BackgroundService
{
    private readonly ChannelEmailQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailDispatcherService> _logger;

    public EmailDispatcherService(
        ChannelEmailQueue queue,
        IServiceScopeFactory scopeFactory,
        IOptions<EmailOptions> options,
        ILogger<EmailDispatcherService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in _queue.ReadAllAsync(stoppingToken))
            {
                await DeliverWithRetryAsync(message, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown; this in-memory queue does not persist messages across restarts.
        }
    }

    private async Task DeliverWithRetryAsync(EmailMessage message, CancellationToken stoppingToken)
    {
        var maxAttempts = Math.Max(1, _options.MaxAttempts);
        var retryDelaySeconds = Math.Max(0, _options.RetryDelaySeconds);

        using var scope = _scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await sender.SendAsync(message, stoppingToken);

                // Log only attempt metadata: recipients, subjects, and bodies may contain private ticket data.
                _logger.LogInformation("Notification email delivered. Attempt={Attempt}", attempt);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Log the failure class only: SMTP responses and stack traces may contain recipient addresses or message data.
                _logger.LogWarning(
                    "Notification email delivery attempt {Attempt}/{MaxAttempts} failed with {ErrorType}.",
                    attempt,
                    maxAttempts,
                    ex.GetType().Name);

                if (attempt < maxAttempts && retryDelaySeconds > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds), stoppingToken);
                }
            }
        }

        _logger.LogError("Notification email was dropped after {MaxAttempts} attempts.", maxAttempts);
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Automation;

namespace SimpleTicketDesk.Infrastructure.Automation;

// BackgroundService scheduler: creates a DI scope per scan and delegates SLA/auto-close rules to Application.
public sealed class TicketAutomationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TicketAutomationOptions _options;
    private readonly ILogger<TicketAutomationWorker> _logger;

    public TicketAutomationWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<TicketAutomationOptions> options,
        ILogger<TicketAutomationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.ScanIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var automation = scope.ServiceProvider.GetRequiredService<ITicketAutomationService>();
                var result = await automation.RunOnceAsync(stoppingToken);

                if (result.EscalatedCount > 0 || result.AutoClosedCount > 0)
                {
                    _logger.LogInformation(
                        "Ticket automation scan completed. Escalated={EscalatedCount} AutoClosed={AutoClosedCount}",
                        result.EscalatedCount,
                        result.AutoClosedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // A failed scan must not terminate the host; the next interval retries against fresh data.
                _logger.LogError(ex, "Ticket automation scan failed; retrying on the next interval.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}

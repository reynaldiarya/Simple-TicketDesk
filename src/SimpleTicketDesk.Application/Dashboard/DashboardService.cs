using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Dashboard.Dtos;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Application.Dashboard;

// Loads dashboard statistics only for admins; role check lives here so a controller mistake cannot expose admin reports.
public sealed class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;
    private readonly ICurrentUser _currentUser;

    public DashboardService(IDashboardRepository dashboardRepository, ICurrentUser currentUser)
    {
        _dashboardRepository = dashboardRepository;
        _currentUser = currentUser;
    }

    public Task<DashboardStatisticsDto?> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.IsInRole(AppRoles.Admin))
        {
            return Task.FromResult<DashboardStatisticsDto?>(null);
        }

        return GetForAdminAsync(cancellationToken);
    }

    private async Task<DashboardStatisticsDto?> GetForAdminAsync(CancellationToken cancellationToken)
    {
        return await _dashboardRepository.GetStatisticsAsync(cancellationToken);
    }
}

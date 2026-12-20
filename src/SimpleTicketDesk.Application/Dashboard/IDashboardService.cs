using SimpleTicketDesk.Application.Dashboard.Dtos;

namespace SimpleTicketDesk.Application.Dashboard;

// Admin dashboard statistics contract; returning null for non-admins keeps authorization enforced beyond the controller policy.
public interface IDashboardService
{
    Task<DashboardStatisticsDto?> GetStatisticsAsync(CancellationToken cancellationToken = default);
}

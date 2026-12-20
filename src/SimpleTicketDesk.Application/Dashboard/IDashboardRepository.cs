using SimpleTicketDesk.Application.Dashboard.Dtos;

namespace SimpleTicketDesk.Application.Dashboard;

// Aggregate query contract; the Infrastructure implementation groups in PostgreSQL instead of materializing rows.
public interface IDashboardRepository
{
    Task<DashboardStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken);
}

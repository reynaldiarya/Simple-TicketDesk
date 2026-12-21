using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Dashboard;
using SimpleTicketDesk.Application.Dashboard.Dtos;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// SQL-side aggregates for the admin dashboard; counts are grouped in PostgreSQL so 10,000 tickets never load into memory.
public sealed class DashboardRepository : IDashboardRepository
{
    private readonly AppDbContext _dbContext;

    public DashboardRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken)
    {
        // Soft-deleted tickets are excluded automatically by the Ticket global query filter.
        var statusCounts = await _dbContext.Tickets
            .AsNoTracking()
            .GroupBy(ticket => ticket.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var priorityCounts = await _dbContext.Tickets
            .AsNoTracking()
            .GroupBy(ticket => ticket.Priority)
            .Select(group => new { Priority = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var unassignedTickets = await _dbContext.Tickets
            .AsNoTracking()
            .CountAsync(ticket => ticket.AssignedAgentId == null, cancellationToken);

        var slaBreachedTickets = await _dbContext.Tickets
            .AsNoTracking()
            .CountAsync(ticket => ticket.IsSlaBreached, cancellationToken);

        var auditLogCount = await _dbContext.AuditLogs
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var totalUsers = await _dbContext.Users
            .AsNoTracking()
            .CountAsync(cancellationToken);

        // Average first-response time is aggregated in PostgreSQL; raw SQL bypasses the global query filter, so soft-deleted rows are excluded explicitly.
        var averageFirstResponseHours = await _dbContext.Database
            .SqlQueryRaw<double?>(
                """
                SELECT AVG(EXTRACT(EPOCH FROM ("FirstRespondedAt" - "CreatedAt"))) / 3600.0 AS "Value"
                FROM "Tickets"
                WHERE "IsDeleted" = FALSE AND "FirstRespondedAt" IS NOT NULL
                """)
            .SingleAsync(cancellationToken);

        // Identity stores role membership in join tables; aggregate through the join instead of loading every user.
        var roleCounts = await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking() on userRole.RoleId equals role.Id
                group userRole by role.Name
                into roleGroup
                select new { RoleName = roleGroup.Key, Count = roleGroup.Count() })
            .ToListAsync(cancellationToken);

        var categoryCounts = await _dbContext.Categories
            .AsNoTracking()
            .GroupBy(category => category.IsActive)
            .Select(group => new { IsActive = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        // One aggregate row: survey count plus average rating across tickets that are not soft-deleted.
        var surveyStats = await _dbContext.SatisfactionSurveys
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                AverageRating = group.Average(survey => (double)survey.Rating)
            })
            .FirstOrDefaultAsync(cancellationToken);

        int CountStatus(TicketStatus status) =>
            statusCounts.FirstOrDefault(row => row.Status == status)?.Count ?? 0;

        int CountPriority(TicketPriority priority) =>
            priorityCounts.FirstOrDefault(row => row.Priority == priority)?.Count ?? 0;

        int CountRole(string role) =>
            roleCounts.FirstOrDefault(row => string.Equals(row.RoleName, role, StringComparison.OrdinalIgnoreCase))
                ?.Count ?? 0;

        return new DashboardStatisticsDto
        {
            TotalTickets = statusCounts.Sum(row => row.Count),
            AverageFirstResponseHours = averageFirstResponseHours,
            OpenTickets = CountStatus(TicketStatus.Open),
            InProgressTickets = CountStatus(TicketStatus.InProgress),
            WaitingForCustomerTickets = CountStatus(TicketStatus.WaitingForCustomer),
            ResolvedTickets = CountStatus(TicketStatus.Resolved),
            ClosedTickets = CountStatus(TicketStatus.Closed),
            UnassignedTickets = unassignedTickets,
            SlaBreachedTickets = slaBreachedTickets,
            LowPriorityTickets = CountPriority(TicketPriority.Low),
            MediumPriorityTickets = CountPriority(TicketPriority.Medium),
            HighPriorityTickets = CountPriority(TicketPriority.High),
            UrgentPriorityTickets = CountPriority(TicketPriority.Urgent),
            TotalUsers = totalUsers,
            CustomerUsers = CountRole(AppRoles.Customer),
            AgentUsers = CountRole(AppRoles.Agent),
            AdminUsers = CountRole(AppRoles.Admin),
            TotalCategories = categoryCounts.Sum(row => row.Count),
            ActiveCategories = categoryCounts.Where(row => row.IsActive).Sum(row => row.Count),
            AuditLogCount = auditLogCount,
            AverageSatisfactionRating = surveyStats?.AverageRating,
            SurveyCount = surveyStats?.Count ?? 0,
            GeneratedAtUtc = DateTime.UtcNow
        };
    }
}
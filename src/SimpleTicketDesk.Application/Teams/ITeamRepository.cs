using SimpleTicketDesk.Application.Teams.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Teams;

// Team data-access contract; usage checks cover categories, tickets (including soft-deleted), and Identity users.
public interface ITeamRepository
{
    Task<IReadOnlyList<TeamDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken);

    Task<Team?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken);

    Task<bool> IsInUseAsync(int teamId, CancellationToken cancellationToken);

    Task AddAsync(Team team, CancellationToken cancellationToken);

    void Remove(Team team);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

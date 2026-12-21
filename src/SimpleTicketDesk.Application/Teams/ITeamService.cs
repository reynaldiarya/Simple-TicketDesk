using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Teams.Dtos;

namespace SimpleTicketDesk.Application.Teams;

// Team management contract: unique names, validated descriptions, and delete protection while referenced.
public interface ITeamService
{
    Task<IReadOnlyList<TeamDto>> GetAllAsync(bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<TeamDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(
        int id,
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
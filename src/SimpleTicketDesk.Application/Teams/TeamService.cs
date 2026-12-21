using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Teams.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Teams;

// Team business rules: case-insensitive unique names, bounded description, and safe deletion.
public sealed class TeamService : ITeamService
{
    private const int MaxNameLength = 100;
    private const int MaxDescriptionLength = 500;

    private readonly ITeamRepository _teamRepository;

    public TeamService(ITeamRepository teamRepository)
    {
        _teamRepository = teamRepository;
    }

    public Task<IReadOnlyList<TeamDto>> GetAllAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        return _teamRepository.GetAllAsync(includeInactive, cancellationToken);
    }

    public async Task<TeamDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var team = await _teamRepository.GetByIdAsync(id, cancellationToken);
        if (team is null)
        {
            return null;
        }

        return new TeamDto
        {
            Id = team.Id,
            Name = team.Name,
            Description = team.Description,
            IsActive = team.IsActive
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(name, description);
        var validationError = Validate(normalized.Name, normalized.Description);
        if (validationError is not null)
        {
            return ServiceResult<int>.Failure(validationError);
        }

        if (await _teamRepository.NameExistsAsync(normalized.Name, excludeId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure("Team name is already in use.");
        }

        var team = new Team
        {
            Name = normalized.Name,
            Description = normalized.Description,
            IsActive = isActive
        };

        await _teamRepository.AddAsync(team, cancellationToken);
        await _teamRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(team.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(name, description);
        var validationError = Validate(normalized.Name, normalized.Description);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        var team = await _teamRepository.GetByIdAsync(id, cancellationToken);
        if (team is null)
        {
            return ServiceResult.Failure("Team not found.");
        }

        if (await _teamRepository.NameExistsAsync(normalized.Name, excludeId: id, cancellationToken))
        {
            return ServiceResult.Failure("Team name is already in use.");
        }

        team.Name = normalized.Name;
        team.Description = normalized.Description;
        team.IsActive = isActive;

        await _teamRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var team = await _teamRepository.GetByIdAsync(id, cancellationToken);
        if (team is null)
        {
            return ServiceResult.Failure("Team not found.");
        }

        if (await _teamRepository.IsInUseAsync(id, cancellationToken))
        {
            return ServiceResult.Failure(
                "Team cannot be deleted because it is still used by categories, tickets, or users.");
        }

        _teamRepository.Remove(team);
        await _teamRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static (string Name, string? Description) Normalize(string? name, string? description)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        var trimmedDescription = description?.Trim();
        return (trimmedName, string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription);
    }

    private static string? Validate(string name, string? description)
    {
        if (name.Length == 0)
        {
            return "Team name is required.";
        }

        if (name.Length > MaxNameLength)
        {
            return $"Team name must not exceed {MaxNameLength} characters.";
        }

        if (description is not null && description.Length > MaxDescriptionLength)
        {
            return $"Team description must not exceed {MaxDescriptionLength} characters.";
        }

        return null;
    }
}
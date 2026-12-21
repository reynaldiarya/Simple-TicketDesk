using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Application.Teams.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Tests.Unit;

// Team rules: normalized names, description bounds, duplicate protection, and delete protection while referenced.
public sealed class TeamServiceTests
{
    [Fact]
    public async Task CreateAsync_NormalizesDescriptionAndPersistsTeam()
    {
        var repository = new TeamRepositoryStub();
        var service = new TeamService(repository);

        var result = await service.CreateAsync("  Network Operations  ", "   ", isActive: true);

        Assert.True(result.Succeeded, result.Error);
        var stored = Assert.Single(repository.Teams);
        Assert.Equal("Network Operations", stored.Name);
        Assert.Null(stored.Description);
        Assert.True(stored.IsActive);
        Assert.Equal(1, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsBlankNameAndOversizedFields()
    {
        var repository = new TeamRepositoryStub();
        var service = new TeamService(repository);

        var blank = await service.CreateAsync("   ", null, isActive: true);
        var longName = await service.CreateAsync(new string('n', 101), null, isActive: true);
        var longDescription = await service.CreateAsync("Network", new string('d', 501), isActive: true);

        Assert.False(blank.Succeeded);
        Assert.False(longName.Succeeded);
        Assert.False(longDescription.Succeeded);
        Assert.Empty(repository.Teams);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateNameCaseInsensitively()
    {
        var repository = new TeamRepositoryStub();
        repository.Teams.Add(new Team { Id = 1, Name = "Network Operations" });
        var service = new TeamService(repository);

        var result = await service.CreateAsync("network operations", null, isActive: true);

        Assert.False(result.Succeeded);
        Assert.Contains("already in use", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_RejectsDuplicateNameAndMissingTeam()
    {
        var repository = new TeamRepositoryStub();
        repository.Teams.Add(new Team { Id = 1, Name = "Network Operations" });
        repository.Teams.Add(new Team { Id = 2, Name = "Billing" });
        var service = new TeamService(repository);

        var duplicate = await service.UpdateAsync(2, "network operations", null, isActive: true);
        var missing = await service.UpdateAsync(99, "Support", null, isActive: true);

        Assert.False(duplicate.Succeeded);
        Assert.False(missing.Succeeded);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task DeleteAsync_BlockedWhileTeamIsInUse()
    {
        var repository = new TeamRepositoryStub { InUseTeamId = 1 };
        repository.Teams.Add(new Team { Id = 1, Name = "Network Operations" });
        var service = new TeamService(repository);

        var result = await service.DeleteAsync(1);

        Assert.False(result.Succeeded);
        Assert.Contains("cannot be deleted", result.Error);
        Assert.Single(repository.Teams);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task DeleteAsync_RemovesUnusedTeam()
    {
        var repository = new TeamRepositoryStub();
        repository.Teams.Add(new Team { Id = 1, Name = "Network Operations" });
        var service = new TeamService(repository);

        var result = await service.DeleteAsync(1);

        Assert.True(result.Succeeded, result.Error);
        Assert.Empty(repository.Teams);
        Assert.Equal(1, repository.SaveChangesCalls);
    }

    private sealed class TeamRepositoryStub : ITeamRepository
    {
        public List<Team> Teams { get; } = new();

        public int? InUseTeamId { get; init; }

        public int SaveChangesCalls { get; private set; }

        public Task<IReadOnlyList<TeamDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken)
        {
            IReadOnlyList<TeamDto> result = Teams
                .Where(team => includeInactive || team.IsActive)
                .Select(team => new TeamDto
                {
                    Id = team.Id,
                    Name = team.Name,
                    Description = team.Description,
                    IsActive = team.IsActive
                })
                .ToList();
            return Task.FromResult(result);
        }

        public Task<Team?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return Task.FromResult(Teams.FirstOrDefault(team => team.Id == id));
        }

        public Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
        {
            var exists = Teams.Any(team =>
                (excludeId is null || team.Id != excludeId.Value)
                && string.Equals(team.Name, name, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(exists);
        }

        public Task<bool> IsInUseAsync(int teamId, CancellationToken cancellationToken)
        {
            return Task.FromResult(InUseTeamId == teamId);
        }

        public Task AddAsync(Team team, CancellationToken cancellationToken)
        {
            team.Id = Teams.Count == 0 ? 1 : Teams.Max(item => item.Id) + 1;
            Teams.Add(team);
            return Task.CompletedTask;
        }

        public void Remove(Team team)
        {
            Teams.Remove(team);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls++;
            return Task.CompletedTask;
        }
    }
}

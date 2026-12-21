using SimpleTicketDesk.Application.CannedResponses;
using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Tests.Unit;

// Canned response rules: trimming, bounds, case-insensitive duplicate titles, and CRUD persistence calls.
public sealed class CannedResponseServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsFields_PersistsActiveResponse()
    {
        var repository = new CannedResponseRepositoryStub();
        var service = new CannedResponseService(repository);

        var result = await service.CreateAsync("  Password reset  ", "  Click forgot password.  ", isActive: true);

        Assert.True(result.Succeeded, result.Error);
        var stored = Assert.Single(repository.Responses);
        Assert.Equal("Password reset", stored.Title);
        Assert.Equal("Click forgot password.", stored.Body);
        Assert.True(stored.IsActive);
        Assert.Equal(1, repository.SaveChangesCalls);
        Assert.Equal(stored.Id, result.Value);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateTitleCaseInsensitively()
    {
        var repository = new CannedResponseRepositoryStub();
        repository.Responses.Add(new CannedResponse { Id = 1, Title = "Password reset", Body = "Existing" });
        var service = new CannedResponseService(repository);

        var result = await service.CreateAsync("password RESET", "Another body", isActive: true);

        Assert.False(result.Succeeded);
        Assert.Contains("already exists", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Theory]
    [InlineData("", "body")]
    [InlineData("   ", "body")]
    [InlineData("title", "")]
    [InlineData("title", "   ")]
    public async Task CreateAsync_RejectsMissingTitleOrBody(string title, string body)
    {
        var repository = new CannedResponseRepositoryStub();
        var service = new CannedResponseService(repository);

        var result = await service.CreateAsync(title, body, isActive: true);

        Assert.False(result.Succeeded);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsFieldsBeyondLimits()
    {
        var repository = new CannedResponseRepositoryStub();
        var service = new CannedResponseService(repository);

        var longTitle = await service.CreateAsync(new string('a', 101), "body", isActive: true);
        var longBody = await service.CreateAsync("title", new string('b', 4001), isActive: true);

        Assert.False(longTitle.Succeeded);
        Assert.False(longBody.Succeeded);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFieldsAndAllowsKeepingOwnTitle()
    {
        var repository = new CannedResponseRepositoryStub();
        repository.Responses.Add(new CannedResponse
        {
            Id = 5,
            Title = "Password reset",
            Body = "Old body",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        });
        var service = new CannedResponseService(repository);

        var result = await service.UpdateAsync(5, "  Password reset  ", "  New body  ", isActive: false);

        Assert.True(result.Succeeded, result.Error);
        var stored = Assert.Single(repository.Responses);
        Assert.Equal("Password reset", stored.Title);
        Assert.Equal("New body", stored.Body);
        Assert.False(stored.IsActive);
        Assert.Equal(1, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_RejectsDuplicateTitleAndMissingResponse()
    {
        var repository = new CannedResponseRepositoryStub();
        repository.Responses.Add(new CannedResponse { Id = 1, Title = "Password reset", Body = "A" });
        repository.Responses.Add(new CannedResponse { Id = 2, Title = "Billing question", Body = "B" });
        var service = new CannedResponseService(repository);

        var duplicate = await service.UpdateAsync(2, "password reset", "Body", isActive: true);
        var missing = await service.UpdateAsync(99, "New title", "Body", isActive: true);

        Assert.False(duplicate.Succeeded);
        Assert.Contains("already exists", duplicate.Error);
        Assert.False(missing.Succeeded);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task DeleteAsync_RemovesExistingResponse()
    {
        var repository = new CannedResponseRepositoryStub();
        repository.Responses.Add(new CannedResponse { Id = 3, Title = "Password reset", Body = "Body" });
        var service = new CannedResponseService(repository);

        var result = await service.DeleteAsync(3);

        Assert.True(result.Succeeded, result.Error);
        Assert.Empty(repository.Responses);
        Assert.Equal(1, repository.SaveChangesCalls);
    }

    private sealed class CannedResponseRepositoryStub : ICannedResponseRepository
    {
        public List<CannedResponse> Responses { get; } = new();

        public int SaveChangesCalls { get; private set; }

        public Task<IReadOnlyList<CannedResponseDto>> GetAllAsync(bool includeInactive,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<CannedResponseDto> result = Responses
                .Where(response => includeInactive || response.IsActive)
                .Select(response => new CannedResponseDto
                {
                    Id = response.Id,
                    Title = response.Title,
                    Body = response.Body,
                    IsActive = response.IsActive,
                    CreatedAt = response.CreatedAt,
                    UpdatedAt = response.UpdatedAt
                })
                .ToList();
            return Task.FromResult(result);
        }

        public Task<CannedResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return Task.FromResult(Responses.FirstOrDefault(response => response.Id == id));
        }

        public Task<bool> TitleExistsAsync(string title, int? excludeId, CancellationToken cancellationToken)
        {
            var exists = Responses.Any(response =>
                (excludeId is null || response.Id != excludeId.Value)
                && string.Equals(response.Title, title, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(exists);
        }

        public Task AddAsync(CannedResponse response, CancellationToken cancellationToken)
        {
            response.Id = Responses.Count == 0 ? 1 : Responses.Max(item => item.Id) + 1;
            Responses.Add(response);
            return Task.CompletedTask;
        }

        public void Remove(CannedResponse response)
        {
            Responses.Remove(response);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls++;
            return Task.CompletedTask;
        }
    }
}
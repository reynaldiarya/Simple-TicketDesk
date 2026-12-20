using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Sla.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Unit;

// SLA edit validation is pure service logic, so these tests run without PostgreSQL or HTTP.
public sealed class SlaPolicyServiceTests
{
    [Fact]
    public async Task UpdateAsync_PersistsValidTargets()
    {
        var repository = new SlaPolicyRepositoryStub();
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = TicketPriority.Low,
            FirstResponseHours = 12.5,
            ResolutionHours = 36.5
        });

        Assert.True(result.Succeeded);
        Assert.Equal(1, repository.SaveChangesCalls);
        var policy = Assert.Single(repository.Policies, item => item.Priority == TicketPriority.Low);
        Assert.Equal(12.5, policy.FirstResponseHours);
        Assert.Equal(36.5, policy.ResolutionHours);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(720.0001d)]
    public async Task UpdateAsync_RejectsInvalidFirstResponseTarget(double firstResponseHours)
    {
        var repository = new SlaPolicyRepositoryStub();
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = TicketPriority.Medium,
            FirstResponseHours = firstResponseHours,
            ResolutionHours = 100
        });

        Assert.False(result.Succeeded);
        Assert.Contains("First response target", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0d)]
    [InlineData(-0.5d)]
    [InlineData(720.1d)]
    public async Task UpdateAsync_RejectsInvalidResolutionTarget(double resolutionHours)
    {
        var repository = new SlaPolicyRepositoryStub();
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = TicketPriority.Medium,
            FirstResponseHours = 4,
            ResolutionHours = resolutionHours
        });

        Assert.False(result.Succeeded);
        Assert.Contains("Resolution target", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_RejectsResolutionShorterThanFirstResponse()
    {
        var repository = new SlaPolicyRepositoryStub();
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = TicketPriority.High,
            FirstResponseHours = 8,
            ResolutionHours = 7.5
        });

        Assert.False(result.Succeeded);
        Assert.Contains("cannot be shorter", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_RejectsUndefinedPriority()
    {
        var repository = new SlaPolicyRepositoryStub();
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = (TicketPriority)999,
            FirstResponseHours = 1,
            ResolutionHours = 2
        });

        Assert.False(result.Succeeded);
        Assert.Contains("priority is invalid", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UpdateAsync_RejectsMissingPolicy()
    {
        var repository = new SlaPolicyRepositoryStub { ReturnMissingPolicy = true };
        var service = new SlaPolicyService(repository);

        var result = await service.UpdateAsync(new UpdateSlaPolicyRequest
        {
            Priority = TicketPriority.Urgent,
            FirstResponseHours = 1,
            ResolutionHours = 2
        });

        Assert.False(result.Succeeded);
        Assert.Equal("SLA policy not found.", result.Error);
        Assert.Equal(0, repository.SaveChangesCalls);
    }

    private sealed class SlaPolicyRepositoryStub : ISlaPolicyRepository
    {
        public List<SlaPolicy> Policies { get; } =
        [
            new SlaPolicy { Id = 1, Priority = TicketPriority.Low, FirstResponseHours = 24, ResolutionHours = 72 },
            new SlaPolicy { Id = 2, Priority = TicketPriority.Medium, FirstResponseHours = 8, ResolutionHours = 48 },
            new SlaPolicy { Id = 3, Priority = TicketPriority.High, FirstResponseHours = 4, ResolutionHours = 24 },
            new SlaPolicy { Id = 4, Priority = TicketPriority.Urgent, FirstResponseHours = 1, ResolutionHours = 8 }
        ];

        public bool ReturnMissingPolicy { get; init; }

        public int SaveChangesCalls { get; private set; }

        public Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<SlaPolicyDto> result = Policies
                .Select(policy => new SlaPolicyDto
                {
                    Priority = policy.Priority,
                    FirstResponseHours = policy.FirstResponseHours,
                    ResolutionHours = policy.ResolutionHours
                })
                .ToList();
            return Task.FromResult(result);
        }

        public Task<SlaPolicy?> GetByPriorityAsync(TicketPriority priority, CancellationToken cancellationToken)
        {
            return Task.FromResult(ReturnMissingPolicy
                ? null
                : Policies.FirstOrDefault(policy => policy.Priority == priority));
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls++;
            return Task.CompletedTask;
        }
    }
}

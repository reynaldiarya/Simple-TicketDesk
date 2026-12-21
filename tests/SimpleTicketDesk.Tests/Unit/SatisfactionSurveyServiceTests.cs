using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Unit;

// Satisfaction survey rules: one rating per ticket, only by the ticket owner, only after closure, rating 1-5.
public sealed class SatisfactionSurveyServiceTests
{
    private const string OwnerId = "customer-owner";
    private const string OtherCustomerId = "customer-other";

    [Fact]
    public async Task SubmitAsync_PersistsTrimmedSurveyForClosedOwnedTicket()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket
            {
                Id = 7,
                Title = "Laptop issue",
                CreatedByUserId = OwnerId,
                Status = TicketStatus.Closed
            }
        };
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, 5, "  Great support!  ");

        Assert.True(result.Succeeded, result.Error);
        var stored = Assert.Single(surveys.Surveys);
        Assert.Equal(7, stored.TicketId);
        Assert.Equal(OwnerId, stored.CustomerUserId);
        Assert.Equal(5, stored.Rating);
        Assert.Equal("Great support!", stored.Comment);
        Assert.Equal(1, surveys.SaveChangesCalls);
    }

    [Fact]
    public async Task SubmitAsync_StoresBlankCommentAsNull()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 8, CreatedByUserId = OwnerId, Status = TicketStatus.Closed }
        };
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(8, 4, "   ");

        Assert.True(result.Succeeded, result.Error);
        Assert.Null(Assert.Single(surveys.Surveys).Comment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public async Task SubmitAsync_RejectsRatingOutsideOneToFive(int rating)
    {
        var tickets = new TicketRepositoryStub();
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, rating, null);

        Assert.False(result.Succeeded);
        Assert.Contains("between 1 and 5", result.Error);
        Assert.Empty(surveys.Surveys);
    }

    [Fact]
    public async Task SubmitAsync_RejectsStaffAccount()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 7, CreatedByUserId = OwnerId, Status = TicketStatus.Closed }
        };
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Agent));

        var result = await service.SubmitAsync(7, 5, null);

        Assert.False(result.Succeeded);
        Assert.Contains("Only customers", result.Error);
        Assert.Empty(surveys.Surveys);
    }

    [Fact]
    public async Task SubmitAsync_RejectsUnclosedTicket()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 7, CreatedByUserId = OwnerId, Status = TicketStatus.Resolved }
        };
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, 5, null);

        Assert.False(result.Succeeded);
        Assert.Contains("after the ticket is closed", result.Error);
        Assert.Empty(surveys.Surveys);
    }

    [Fact]
    public async Task SubmitAsync_HidesAnotherCustomersTicketAsNotFound()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 7, CreatedByUserId = OwnerId, Status = TicketStatus.Closed }
        };
        var surveys = new SurveyRepositoryStub();
        var service =
            new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OtherCustomerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, 5, null);

        Assert.False(result.Succeeded);
        Assert.Equal("Ticket not found.", result.Error);
        Assert.Empty(surveys.Surveys);
    }

    [Fact]
    public async Task SubmitAsync_RejectsSecondSurveyForSameTicket()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 7, CreatedByUserId = OwnerId, Status = TicketStatus.Closed }
        };
        var surveys = new SurveyRepositoryStub();
        surveys.Surveys.Add(new SatisfactionSurvey { Id = 1, TicketId = 7, CustomerUserId = OwnerId, Rating = 4 });
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, 5, null);

        Assert.False(result.Succeeded);
        Assert.Contains("already been submitted", result.Error);
        Assert.Single(surveys.Surveys);
        Assert.Equal(0, surveys.SaveChangesCalls);
    }

    [Fact]
    public async Task SubmitAsync_RejectsOverlongComment()
    {
        var tickets = new TicketRepositoryStub
        {
            Ticket = new Ticket { Id = 7, CreatedByUserId = OwnerId, Status = TicketStatus.Closed }
        };
        var surveys = new SurveyRepositoryStub();
        var service = new SatisfactionSurveyService(surveys, tickets, new CurrentUserStub(OwnerId, AppRoles.Customer));

        var result = await service.SubmitAsync(7, 5, new string('c', 1001));

        Assert.False(result.Succeeded);
        Assert.Contains("1000 characters", result.Error);
        Assert.Empty(surveys.Surveys);
    }

    private sealed class CurrentUserStub : ICurrentUser
    {
        public CurrentUserStub(string? userId, string? role)
        {
            UserId = userId;
            Role = role;
        }

        public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);

        public string? UserId { get; }

        public string? FullName => "Test User";

        public string? Email => "test@simpleticketdesk.test";

        public int? TeamId => null;

        private string? Role { get; }

        public bool IsInRole(string role) => string.Equals(Role, role, StringComparison.Ordinal);
    }

    private sealed class TicketRepositoryStub : ITicketRepository
    {
        public Ticket? Ticket { get; init; }

        public Task<PagedResult<TicketListItemDto>> GetPagedAsync(
            TicketFilter filter,
            TicketVisibility visibility,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new PagedResult<TicketListItemDto>());
        }

        public Task<TicketDetailsDto?> GetDetailsAsync(int id, TicketVisibility visibility,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TicketDetailsDto?>(null);
        }

        public Task<Ticket?> GetByIdAsync(int id, TicketVisibility visibility, CancellationToken cancellationToken)
        {
            // Mirrors the SQL visibility filter: customers only see tickets they created.
            if (Ticket is null || Ticket.Id != id)
            {
                return Task.FromResult<Ticket?>(null);
            }

            if (!string.IsNullOrEmpty(visibility.CreatedByUserId)
                && !string.Equals(visibility.CreatedByUserId, Ticket.CreatedByUserId, StringComparison.Ordinal))
            {
                return Task.FromResult<Ticket?>(null);
            }

            return Task.FromResult<Ticket?>(Ticket);
        }

        public Task AddAsync(Ticket ticket, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class SurveyRepositoryStub : ISatisfactionSurveyRepository
    {
        public List<SatisfactionSurvey> Surveys { get; } = new();

        public int SaveChangesCalls { get; private set; }

        public Task<SatisfactionSurveyDto?> GetByTicketAsync(int ticketId, CancellationToken cancellationToken)
        {
            var survey = Surveys.FirstOrDefault(item => item.TicketId == ticketId);
            if (survey is null)
            {
                return Task.FromResult<SatisfactionSurveyDto?>(null);
            }

            return Task.FromResult<SatisfactionSurveyDto?>(new SatisfactionSurveyDto
            {
                Id = survey.Id,
                TicketId = survey.TicketId,
                Rating = survey.Rating,
                Comment = survey.Comment,
                CustomerName = "Customer",
                SubmittedAt = survey.SubmittedAt
            });
        }

        public Task<bool> ExistsForTicketAsync(int ticketId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Surveys.Any(item => item.TicketId == ticketId));
        }

        public Task AddAsync(SatisfactionSurvey survey, CancellationToken cancellationToken)
        {
            survey.Id = Surveys.Count == 0 ? 1 : Surveys.Max(item => item.Id) + 1;
            Surveys.Add(survey);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls++;
            return Task.CompletedTask;
        }
    }
}
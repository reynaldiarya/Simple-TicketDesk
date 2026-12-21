using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Web.Controllers;
using SimpleTicketDesk.Web.Hubs;
using SimpleTicketDesk.Web.Services;
using SimpleTicketDesk.Web.ViewModels.Tickets;

namespace SimpleTicketDesk.Tests.Unit;

// Verifies live-chat SignalR room authorization, staff-only internal note routing, and AJAX comment responses.
public sealed class TicketLiveChatTests
{
    [Theory]
    [InlineData(false, "ticket:42:public")]
    [InlineData(true, "ticket:42:staff")]
    public async Task NotifyTicketUpdatedAsync_TargetsExpectedTicketRoom(bool staffOnly, string expectedGroup)
    {
        var clients = new RecordingHubClients();
        var notifier = new SignalRTicketRealtimeNotifier(new StubHubContext(clients));

        await notifier.NotifyTicketUpdatedAsync(42, staffOnly);

        Assert.Equal([expectedGroup], clients.LastGroupNames);
        Assert.Equal("TicketUpdated", clients.LastMethod);
        Assert.NotNull(clients.LastArgs);
        var payload = Assert.Single(clients.LastArgs);
        var ticketIdProperty = payload?.GetType().GetProperty("ticketId");
        Assert.NotNull(ticketIdProperty);
        Assert.Equal(42, ticketIdProperty!.GetValue(payload));
    }

    [Fact]
    public async Task JoinTicket_AddsAuthorizedCustomerOnlyToPublicGroup()
    {
        var repository = new StubTicketRepository
            { TicketToReturn = new Ticket { Id = 7, CreatedByUserId = "cust-1" } };
        var groups = new RecordingGroupManager();
        var hub = CreateHub(
            repository,
            groups,
            CreatePrincipal("cust-1", AppRoles.Customer));

        await hub.JoinTicket(7);

        Assert.Equal(["ticket:7:public"], groups.AddedGroups);
        Assert.NotNull(repository.CapturedVisibility);
        Assert.Equal("cust-1", repository.CapturedVisibility!.CreatedByUserId);
    }

    [Fact]
    public async Task JoinTicket_AddsAuthorizedStaffToBothPublicAndStaffGroups()
    {
        var repository = new StubTicketRepository { TicketToReturn = new Ticket { Id = 12 } };
        var groups = new RecordingGroupManager();
        var hub = CreateHub(
            repository,
            groups,
            CreatePrincipal("agent-1", AppRoles.Agent, teamId: 3));

        await hub.JoinTicket(12);

        Assert.Equal(["ticket:12:public", "ticket:12:staff"], groups.AddedGroups);
        Assert.NotNull(repository.CapturedVisibility);
        Assert.Equal("agent-1", repository.CapturedVisibility!.AgentQueueForUserId);
        Assert.Equal(3, repository.CapturedVisibility.AgentTeamId);
    }

    [Fact]
    public async Task JoinTicket_DoesNotAddGroupsWhenTicketIsNotVisible()
    {
        var repository = new StubTicketRepository { TicketToReturn = null };
        var groups = new RecordingGroupManager();
        var hub = CreateHub(
            repository,
            groups,
            CreatePrincipal("cust-2", AppRoles.Customer));

        await hub.JoinTicket(99);

        Assert.Empty(groups.AddedGroups);
    }

    [Fact]
    public async Task LeaveTicket_RemovesConnectionFromPublicAndStaffGroups()
    {
        var repository = new StubTicketRepository();
        var groups = new RecordingGroupManager();
        var hub = CreateHub(
            repository,
            groups,
            CreatePrincipal("agent-1", AppRoles.Agent));

        await hub.LeaveTicket(15);

        Assert.Equal(["ticket:15:public", "ticket:15:staff"], groups.RemovedGroups);
    }

    [Fact]
    public async Task AddComment_AjaxRequest_ReturnsOkWithUpdatedTicketDetails()
    {
        var controller = CreateController(
            new StubTicketService
            {
                AddCommentResult = ServiceResult.Success(),
                DetailsToReturn = new TicketDetailsDto
                {
                    Id = 5,
                    TicketNumber = "TD-0005",
                    Title = "Printer issue",
                    Status = TicketStatus.InProgress,
                    Comments =
                    [
                        new TicketCommentDto
                        {
                            Id = 10,
                            AuthorName = "Alice",
                            Body = "Hello live chat",
                            IsInternal = false,
                            CreatedAt = new DateTime(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc)
                        }
                    ]
                }
            },
            isAjax: true);

        var result = await controller.AddComment(5, new CommentFormViewModel { Body = "Hello live chat" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(ok.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("succeeded").GetBoolean());
        Assert.Equal("Comment added successfully.", doc.RootElement.GetProperty("message").GetString());
        Assert.Equal(10, doc.RootElement.GetProperty("ticket").GetProperty("Comments")[0].GetProperty("Id").GetInt32());
    }

    [Fact]
    public async Task AddComment_AjaxRequest_ReturnsBadRequestOnServiceFailure()
    {
        var controller = CreateController(
            new StubTicketService
            {
                AddCommentResult =
                    ServiceResult.Failure("Closed tickets cannot be replied to. Create a new ticket instead.")
            },
            isAjax: true);

        var result = await controller.AddComment(5, new CommentFormViewModel { Body = "Hello" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(badRequest.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.False(doc.RootElement.GetProperty("succeeded").GetBoolean());
        Assert.Equal(
            "Closed tickets cannot be replied to. Create a new ticket instead.",
            doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task AddComment_StandardFormPost_RedirectsToDetails()
    {
        var controller = CreateController(
            new StubTicketService { AddCommentResult = ServiceResult.Success() },
            isAjax: false);

        var result = await controller.AddComment(5, new CommentFormViewModel { Body = "Standard reply" });

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(TicketsController.Details), redirect.ActionName);
        Assert.Equal(5, redirect.RouteValues!["id"]);
        Assert.Equal("Comment added successfully.", controller.TempData["SuccessMessage"]);
    }

    private static TicketHub CreateHub(
        ITicketRepository repository,
        IGroupManager groups,
        ClaimsPrincipal user)
    {
        var services = new ServiceCollection();
        services.AddSingleton(repository);
        var provider = services.BuildServiceProvider();

        return new TicketHub(
            new StubCurrentUser(),
            provider.GetRequiredService<IServiceScopeFactory>())
        {
            Context = new StubHubCallerContext("conn-1", user),
            Groups = groups
        };
    }

    private static TicketsController CreateController(ITicketService ticketService, bool isAjax)
    {
        var httpContext = new DefaultHttpContext();
        if (isAjax)
        {
            httpContext.Request.Headers.XRequestedWith = "XMLHttpRequest";
        }

        return new TicketsController(
            ticketService,
            new StubCategoryService(),
            new StubSatisfactionSurveyService(),
            Options.Create(new AttachmentOptions()))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new StubTempDataProvider())
        };
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, string role, int? teamId = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Role, role)
        };
        if (teamId.HasValue)
        {
            claims.Add(new(AppClaimTypes.TeamId, teamId.Value.ToString()));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private sealed class StubHubContext(IHubClients clients) : IHubContext<TicketHub>
    {
        public IHubClients Clients => clients;
        public IGroupManager Groups => throw new NotSupportedException();
    }

    private sealed class RecordingHubClients : IHubClients, IClientProxy
    {
        public IReadOnlyList<string> LastGroupNames { get; private set; } = [];
        public string? LastMethod { get; private set; }
        public object?[]? LastArgs { get; private set; }

        public IClientProxy All => this;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => this;
        public IClientProxy Client(string connectionId) => this;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => this;

        public IClientProxy Group(string groupName)
        {
            LastGroupNames = [groupName];
            return this;
        }

        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => this;

        public IClientProxy Groups(IReadOnlyList<string> groupNames)
        {
            LastGroupNames = groupNames;
            return this;
        }

        public IClientProxy User(string userId) => this;
        public IClientProxy Users(IReadOnlyList<string> userIds) => this;

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            LastMethod = method;
            LastArgs = args;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingGroupManager : IGroupManager
    {
        public List<string> AddedGroups { get; } = [];
        public List<string> RemovedGroups { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName,
            CancellationToken cancellationToken = default)
        {
            AddedGroups.Add(groupName);
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName,
            CancellationToken cancellationToken = default)
        {
            RemovedGroups.Add(groupName);
            return Task.CompletedTask;
        }
    }

    private sealed class StubHubCallerContext(string connectionId, ClaimsPrincipal user) : HubCallerContext
    {
        public override string ConnectionId => connectionId;
        public override string? UserIdentifier => user.FindFirstValue(ClaimTypes.NameIdentifier);
        public override ClaimsPrincipal? User => user;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

        public override Microsoft.AspNetCore.Http.Features.IFeatureCollection Features { get; } =
            new Microsoft.AspNetCore.Http.Features.FeatureCollection();

        public override CancellationToken ConnectionAborted => CancellationToken.None;

        public override void Abort()
        {
        }
    }

    private sealed class StubCurrentUser : ICurrentUser
    {
        public bool IsAuthenticated => false;
        public string? UserId => null;
        public string? FullName => null;
        public string? Email => null;
        public int? TeamId => null;
        public bool IsInRole(string role) => false;
    }

    private sealed class StubTicketRepository : ITicketRepository
    {
        public Ticket? TicketToReturn { get; init; }
        public TicketVisibility? CapturedVisibility { get; private set; }

        public Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter, TicketVisibility visibility,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TicketDetailsDto?> GetDetailsAsync(int id, TicketVisibility visibility,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Ticket?> GetByIdAsync(int id, TicketVisibility visibility, CancellationToken cancellationToken)
        {
            CapturedVisibility = visibility;
            return Task.FromResult(TicketToReturn);
        }

        public Task AddAsync(Ticket ticket, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class StubTicketService : ITicketService
    {
        public ServiceResult AddCommentResult { get; init; } = ServiceResult.Success();
        public TicketDetailsDto? DetailsToReturn { get; init; }

        public Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(DetailsToReturn);

        public Task<ServiceResult<int>> CreateAsync(CreateTicketRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> UpdateAsync(UpdateTicketRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> ChangeStatusAsync(ChangeTicketStatusRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> TakeAsync(int ticketId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> AssignAgentAsync(int ticketId, string agentUserId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> AddCommentAsync(AddCommentRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(AddCommentResult);

        public Task<AttachmentDownloadDto?> GetAttachmentAsync(int attachmentId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubCategoryService : ICategoryService
    {
        public Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult<int>> CreateAsync(string name, bool isActive,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult<int>> CreateAsync(string name, bool isActive, int? teamId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> UpdateAsync(int id, string name, bool isActive,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> UpdateAsync(int id, string name, bool isActive, int? teamId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubSatisfactionSurveyService : ISatisfactionSurveyService
    {
        public Task<SatisfactionSurveyDto?> GetForTicketAsync(int ticketId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ServiceResult> SubmitAsync(int ticketId, int rating, string? comment,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
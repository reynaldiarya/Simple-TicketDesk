using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Web.Hubs;

// SignalR hub for live helpdesk notifications and per-ticket live chat rooms; all connections require sign-in.
[Authorize]
public sealed class TicketHub : Hub
{
    // Admins receive every staff alert; an agent joins either their team's queue group or the general queue group.
    public const string AdminsGroup = "admins";

    public const string GeneralStaffGroup = "staff-general";

    private readonly ICurrentUser _currentUser;
    private readonly IServiceScopeFactory _scopeFactory;

    public TicketHub(ICurrentUser currentUser, IServiceScopeFactory scopeFactory)
    {
        _currentUser = currentUser;
        _scopeFactory = scopeFactory;
    }

    public static string UserGroup(string userId) => $"user:{userId}";

    public static string TeamGroup(int teamId) => $"team:{teamId}";

    public static string TicketPublicGroup(int ticketId) => $"ticket:{ticketId}:public";

    public static string TicketStaffGroup(int ticketId) => $"ticket:{ticketId}:staff";

    public override async Task OnConnectedAsync()
    {
        var userId = _currentUser.UserId;
        if (!string.IsNullOrEmpty(userId))
        {
            // Every connection joins its own user group so direct notifications only reach that account.
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));

            if (_currentUser.IsInRole(AppRoles.Admin))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup);
            }
            else if (_currentUser.IsInRole(AppRoles.Agent))
            {
                // Separate queues: team agents watch only their team group; teamless agents watch the general queue group.
                if (_currentUser.TeamId.HasValue)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroup(_currentUser.TeamId.Value));
                }
                else
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, GeneralStaffGroup);
                }
            }
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinTicket(int ticketId)
    {
        if (ticketId <= 0 || Context.User?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var userId = Context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        var isAdmin = Context.User.IsInRole(AppRoles.Admin);
        var isAgent = Context.User.IsInRole(AppRoles.Agent);
        var visibility = BuildVisibility(Context.User, userId, isAdmin, isAgent);

        // Enforce the exact same row-level ticket visibility before subscribing the connection to a ticket room.
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITicketRepository>();
        var ticket = await repository.GetByIdAsync(ticketId, visibility, Context.ConnectionAborted);
        if (ticket is null)
        {
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, TicketPublicGroup(ticketId));

        if (isAdmin || isAgent)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, TicketStaffGroup(ticketId));
        }
    }

    public async Task LeaveTicket(int ticketId)
    {
        if (ticketId <= 0)
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TicketPublicGroup(ticketId));
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TicketStaffGroup(ticketId));
    }

    private static TicketVisibility BuildVisibility(
        ClaimsPrincipal user,
        string userId,
        bool isAdmin,
        bool isAgent)
    {
        if (isAdmin)
        {
            return TicketVisibility.All;
        }

        if (isAgent)
        {
            var rawTeamId = user.FindFirstValue(AppClaimTypes.TeamId);
            int? teamId = int.TryParse(rawTeamId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
            return TicketVisibility.ForAgent(userId, teamId);
        }

        return TicketVisibility.OwnedBy(userId);
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Web.Hubs;

// SignalR hub for live helpdesk notifications (Laravel broadcasting channel equivalent); all connections require sign-in.
[Authorize]
public sealed class TicketHub : Hub
{
    // Admins receive every staff alert; an agent joins either their team's queue group or the general queue group.
    public const string AdminsGroup = "admins";

    public const string GeneralStaffGroup = "staff-general";

    private readonly ICurrentUser _currentUser;

    public TicketHub(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    public static string UserGroup(string userId) => $"user:{userId}";

    public static string TeamGroup(int teamId) => $"team:{teamId}";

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
}

namespace SimpleTicketDesk.Application.Common;

// Request-scoped view of the signed-in user; keeps Application services independent of HttpContext (Laravel's Auth facade equivalent).
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    string? UserId { get; }

    string? FullName { get; }

    string? Email { get; }

    // Team stored in the auth cookie; null means the user has no team (agents then see the general unassigned queue).
    int? TeamId { get; }

    bool IsInRole(string role);
}

namespace SimpleTicketDesk.Application.Common;

// Request-scoped view of the signed-in user; keeps Application services independent of HttpContext (Laravel's Auth facade equivalent).
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    string? UserId { get; }

    string? FullName { get; }

    string? Email { get; }

    bool IsInRole(string role);
}

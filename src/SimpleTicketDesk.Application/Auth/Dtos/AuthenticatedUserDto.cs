namespace SimpleTicketDesk.Application.Auth.Dtos;

// Minimal signed-in identity returned by the auth service so the Web layer can greet the user or log activity.
public sealed class AuthenticatedUserDto
{
    public string UserId { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;
}

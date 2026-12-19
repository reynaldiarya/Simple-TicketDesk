namespace SimpleTicketDesk.Application.Auth.Dtos;

// Input contract for signing in through ASP.NET Core Identity.
public sealed class LoginRequest
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public bool RememberMe { get; init; }
}

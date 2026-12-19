namespace SimpleTicketDesk.Application.Auth.Dtos;

// Input contract for public customer registration; role is never accepted from user input.
public sealed class RegisterRequest
{
    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}

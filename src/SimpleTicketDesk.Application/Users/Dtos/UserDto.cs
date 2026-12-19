namespace SimpleTicketDesk.Application.Users.Dtos;

// Safe user projection for the admin user-role screen; Identity password/stamp fields are never exposed.
public sealed class UserDto
{
    public string Id { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;
}

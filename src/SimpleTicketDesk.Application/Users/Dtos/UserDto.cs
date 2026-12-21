namespace SimpleTicketDesk.Application.Users.Dtos;

// Safe user projection for the admin user-role screen; Identity password/stamp fields are never exposed.
public sealed class UserDto
{
    public string Id { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    // Optional team membership; drives the agent's scoped ticket queue after the next sign-in.
    public int? TeamId { get; init; }

    public string? TeamName { get; init; }
}

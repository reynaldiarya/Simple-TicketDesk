namespace SimpleTicketDesk.Application.Teams.Dtos;

// Safe team projection used by admin CRUD, category forms, and user team assignment.
public sealed class TeamDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsActive { get; init; }
}

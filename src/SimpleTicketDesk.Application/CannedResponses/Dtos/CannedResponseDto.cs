namespace SimpleTicketDesk.Application.CannedResponses.Dtos;

// Safe projection of a canned response for both the admin CRUD screen and the agent reply picker.
public sealed class CannedResponseDto
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

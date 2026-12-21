namespace SimpleTicketDesk.Domain.Entities;

// Reusable reply template managed by admins and inserted by agents when replying to tickets (canned responses).
public class CannedResponse
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

namespace SimpleTicketDesk.Domain.Entities;

// Public reply or staff-only internal note on a ticket; AuthorUserId is a plain string to keep Domain Identity-free.
public class TicketComment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket? Ticket { get; set; }

    public string AuthorUserId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    // Internal notes are filtered out before reaching customers in the repository/service layer.
    public bool IsInternal { get; set; }

    public DateTime CreatedAt { get; set; }

    // A comment can carry its own attachments; downloads are authorized through the parent ticket.
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}

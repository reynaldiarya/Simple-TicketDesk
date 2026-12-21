namespace SimpleTicketDesk.Domain.Entities;

// Ticket category; IsActive allows deactivating a category without removing existing tickets that use it.
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // Optional owning team; tickets created under a category snapshot this team so queues stay separate.
    public int? TeamId { get; set; }

    public Team? Team { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

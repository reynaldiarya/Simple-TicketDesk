namespace SimpleTicketDesk.Domain.Entities;

// Ticket category; IsActive allows deactivating a category without removing existing tickets that use it.
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

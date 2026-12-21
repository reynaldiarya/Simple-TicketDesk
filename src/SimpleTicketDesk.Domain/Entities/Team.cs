namespace SimpleTicketDesk.Domain.Entities;

// Team or department that owns categories and works a separate ticket queue; agents are assigned to at most one team.
public class Team
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Category> Categories { get; set; } = new List<Category>();

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

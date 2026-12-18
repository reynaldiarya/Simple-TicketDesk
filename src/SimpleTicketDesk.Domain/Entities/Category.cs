namespace SimpleTicketDesk.Domain.Entities;

// Kategori tiket; IsActive memungkinkan kategori dinonaktifkan tanpa menghapus tiket lama yang memakainya.
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

namespace SimpleTicketDesk.Application.Categories.Dtos;

// Data kategori yang aman dikirim ke view; entity Category dengan koleksi Tickets tidak ikut keluar dari repository.
public sealed class CategoryDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}

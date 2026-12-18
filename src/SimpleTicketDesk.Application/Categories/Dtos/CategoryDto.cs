namespace SimpleTicketDesk.Application.Categories.Dtos;

// Category data safe to send to views; the Category entity with its Tickets collection never leaves the repository.
public sealed class CategoryDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}

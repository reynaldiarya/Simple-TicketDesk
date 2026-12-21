namespace SimpleTicketDesk.Application.Categories.Dtos;

// Category data safe to send to views; the Category entity with its Tickets collection never leaves the repository.
public sealed class CategoryDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    // Optional owning team; tickets created under this category are routed to the team's queue.
    public int? TeamId { get; init; }

    public string? TeamName { get; init; }

    public bool IsActive { get; init; }
}

using SimpleTicketDesk.Application.Categories.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Categories;

// Categories table ViewModel; separated from DTOs so the view owns its own presentation model.
public sealed class CategoryListViewModel
{
    public IReadOnlyList<CategoryDto> Categories { get; init; } = Array.Empty<CategoryDto>();
}

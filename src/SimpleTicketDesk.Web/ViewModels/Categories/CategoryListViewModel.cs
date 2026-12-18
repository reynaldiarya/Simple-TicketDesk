using SimpleTicketDesk.Application.Categories.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Categories;

// ViewModel tabel kategori; dipisahkan dari DTO agar view punya model presentasi sendiri.
public sealed class CategoryListViewModel
{
    public IReadOnlyList<CategoryDto> Categories { get; init; } = Array.Empty<CategoryDto>();
}

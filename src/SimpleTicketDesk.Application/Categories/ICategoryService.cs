using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.Categories;

// Kontrak aturan bisnis kategori yang dipanggil controller.
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(string name, bool isActive, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, string name, bool isActive, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

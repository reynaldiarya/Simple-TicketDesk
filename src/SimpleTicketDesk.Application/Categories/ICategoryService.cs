using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.Categories;

// Category business-rule contract called by controllers.
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(string name, bool isActive, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(string name, bool isActive, int? teamId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, string name, bool isActive, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, string name, bool isActive, int? teamId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
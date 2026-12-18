using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Categories;

// Kontrak data access kategori; method khusus dipakai untuk menjaga aturan unik nama dan larangan hapus.
public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken);

    Task<bool> IsUsedByAnyTicketAsync(int categoryId, CancellationToken cancellationToken);

    Task AddAsync(Category category, CancellationToken cancellationToken);

    void Remove(Category category);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

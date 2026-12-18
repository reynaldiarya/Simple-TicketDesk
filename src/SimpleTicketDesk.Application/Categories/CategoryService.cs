using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Categories;

// Pusat aturan bisnis kategori: nama unik dan tidak boleh menghapus kategori yang masih dipakai tiket.
public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _categoryRepository.GetAllAsync(cancellationToken);
    }

    public async Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            IsActive = category.IsActive
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string name,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        var validationError = ValidateName(trimmedName);
        if (validationError is not null)
        {
            return ServiceResult<int>.Failure(validationError);
        }

        if (await _categoryRepository.NameExistsAsync(trimmedName, excludeId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure("Nama kategori sudah dipakai.");
        }

        var category = new Category
        {
            Name = trimmedName,
            IsActive = isActive
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(category.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        string name,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        var validationError = ValidateName(trimmedName);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure("Kategori tidak ditemukan.");
        }

        if (await _categoryRepository.NameExistsAsync(trimmedName, excludeId: id, cancellationToken))
        {
            return ServiceResult.Failure("Nama kategori sudah dipakai.");
        }

        category.Name = trimmedName;
        category.IsActive = isActive;

        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure("Kategori tidak ditemukan.");
        }

        if (await _categoryRepository.IsUsedByAnyTicketAsync(id, cancellationToken))
        {
            return ServiceResult.Failure("Kategori tidak dapat dihapus karena masih dipakai oleh tiket.");
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static string? ValidateName(string name)
    {
        if (name.Length == 0)
        {
            return "Nama kategori wajib diisi.";
        }

        if (name.Length > 100)
        {
            return "Nama kategori maksimal 100 karakter.";
        }

        return null;
    }
}

using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Categories;

// Category business rules: unique names and blocking deletion while any ticket still references the category.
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
            return ServiceResult<int>.Failure("Category name is already in use.");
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
            return ServiceResult.Failure("Category not found.");
        }

        if (await _categoryRepository.NameExistsAsync(trimmedName, excludeId: id, cancellationToken))
        {
            return ServiceResult.Failure("Category name is already in use.");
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
            return ServiceResult.Failure("Category not found.");
        }

        if (await _categoryRepository.IsUsedByAnyTicketAsync(id, cancellationToken))
        {
            return ServiceResult.Failure("Category cannot be deleted because it is still used by tickets.");
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static string? ValidateName(string name)
    {
        if (name.Length == 0)
        {
            return "Category name is required.";
        }

        if (name.Length > 100)
        {
            return "Category name must not exceed 100 characters.";
        }

        return null;
    }
}

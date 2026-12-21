using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.CannedResponses;

// Canned response business rules shared by admin CRUD and the agent picker on the ticket page.
public sealed class CannedResponseService : ICannedResponseService
{
    private const int MaxTitleLength = 100;
    private const int MaxBodyLength = 4000;

    private readonly ICannedResponseRepository _repository;

    public CannedResponseService(ICannedResponseRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<CannedResponseDto>> GetAllAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetAllAsync(includeInactive, cancellationToken);
    }

    public async Task<CannedResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var response = await _repository.GetByIdAsync(id, cancellationToken);
        if (response is null)
        {
            return null;
        }

        return new CannedResponseDto
        {
            Id = response.Id,
            Title = response.Title,
            Body = response.Body,
            IsActive = response.IsActive,
            CreatedAt = response.CreatedAt,
            UpdatedAt = response.UpdatedAt
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string title,
        string body,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        var trimmedBody = body?.Trim() ?? string.Empty;
        var validationError = Validate(trimmedTitle, trimmedBody);
        if (validationError is not null)
        {
            return ServiceResult<int>.Failure(validationError);
        }

        if (await _repository.TitleExistsAsync(trimmedTitle, excludeId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure("A canned response with this title already exists.");
        }

        var now = DateTime.UtcNow;
        var response = new CannedResponse
        {
            Title = trimmedTitle,
            Body = trimmedBody,
            IsActive = isActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddAsync(response, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(response.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        string title,
        string body,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        var trimmedBody = body?.Trim() ?? string.Empty;
        var validationError = Validate(trimmedTitle, trimmedBody);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        var response = await _repository.GetByIdAsync(id, cancellationToken);
        if (response is null)
        {
            return ServiceResult.Failure("Canned response not found.");
        }

        if (await _repository.TitleExistsAsync(trimmedTitle, excludeId: id, cancellationToken))
        {
            return ServiceResult.Failure("A canned response with this title already exists.");
        }

        response.Title = trimmedTitle;
        response.Body = trimmedBody;
        response.IsActive = isActive;
        response.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var response = await _repository.GetByIdAsync(id, cancellationToken);
        if (response is null)
        {
            return ServiceResult.Failure("Canned response not found.");
        }

        _repository.Remove(response);
        await _repository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static string? Validate(string title, string body)
    {
        if (title.Length == 0)
        {
            return "Canned response title is required.";
        }

        if (title.Length > MaxTitleLength)
        {
            return $"Canned response title must not exceed {MaxTitleLength} characters.";
        }

        if (body.Length == 0)
        {
            return "Canned response body is required.";
        }

        if (body.Length > MaxBodyLength)
        {
            return $"Canned response body must not exceed {MaxBodyLength} characters.";
        }

        return null;
    }
}

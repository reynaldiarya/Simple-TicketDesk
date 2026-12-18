using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets;

// Stage 1 ticket business rules: input validation, ticket numbers, soft delete, and category guards.
public sealed class TicketService : ITicketService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private readonly ITicketRepository _ticketRepository;
    private readonly ICategoryRepository _categoryRepository;

    public TicketService(ITicketRepository ticketRepository, ICategoryRepository categoryRepository)
    {
        _ticketRepository = ticketRepository;
        _categoryRepository = categoryRepository;
    }

    public Task<PagedResult<TicketListItemDto>> GetPagedAsync(
        TicketFilter filter,
        CancellationToken cancellationToken = default)
    {
        // Normalize in the service so the repository receives safe paging bounds regardless of the caller.
        var normalized = new TicketFilter
        {
            Search = filter.Search?.Trim(),
            Page = filter.Page < 1 ? 1 : filter.Page,
            PageSize = filter.PageSize is < 1 or > MaxPageSize
                ? DefaultPageSize
                : filter.PageSize
        };

        return _ticketRepository.GetPagedAsync(normalized, cancellationToken);
    }

    public Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return _ticketRepository.GetDetailsAsync(id, cancellationToken);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult<int>.Failure(validationError);
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult<int>.Failure("The selected category was not found.");
        }

        if (!category.IsActive)
        {
            return ServiceResult<int>.Failure("An inactive category cannot be used for a new ticket.");
        }

        var now = DateTime.UtcNow;
        var ticket = new Ticket
        {
            // Unique temporary placeholder: TicketNumber is required and unique, so an empty string cannot be inserted first.
            TicketNumber = $"TMP-{Guid.NewGuid():N}"[..20],
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = category.Id,
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _ticketRepository.AddAsync(ticket, cancellationToken);
        await _ticketRepository.SaveChangesAsync(cancellationToken);

        // The ticket number uses the database id for uniqueness; a second save is needed after the provider generates the id.
        ticket.TicketNumber = $"TKT-{ticket.Id:D6}";
        await _ticketRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(ticket.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        UpdateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        var ticket = await _ticketRepository.GetByIdAsync(request.Id, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure("The selected category was not found.");
        }

        // An inactive category may be kept during edit, but it cannot be chosen as a new category.
        if (!category.IsActive && ticket.CategoryId != category.Id)
        {
            return ServiceResult.Failure("An inactive category cannot be selected for a ticket.");
        }

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.CategoryId = category.Id;
        ticket.Priority = request.Priority;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(id, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        // PRD section 7.8: deleting a ticket is a soft delete, not a physical DELETE.
        ticket.IsDeleted = true;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    // Domain validation still runs in the service so rules do not depend solely on MVC ModelState.
    private static string? ValidateFields(string? title, string? description, TicketPriority priority)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
        {
            return "Ticket title is required.";
        }

        if (trimmedTitle.Length > 200)
        {
            return "Ticket title must not exceed 200 characters.";
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            return "Ticket description is required.";
        }

        if (trimmedDescription.Length > 4000)
        {
            return "Ticket description must not exceed 4000 characters.";
        }

        if (!Enum.IsDefined(priority))
        {
            return "Ticket priority is invalid.";
        }

        return null;
    }
}

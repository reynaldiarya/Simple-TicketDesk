using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets;

// Ticket business rules: validation, ownership visibility, soft delete, and category guards.
public sealed class TicketService : ITicketService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private readonly ITicketRepository _ticketRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICurrentUser _currentUser;

    public TicketService(
        ITicketRepository ticketRepository,
        ICategoryRepository categoryRepository,
        ICurrentUser currentUser)
    {
        _ticketRepository = ticketRepository;
        _categoryRepository = categoryRepository;
        _currentUser = currentUser;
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

        var visibility = GetVisibility();
        if (visibility is null)
        {
            // Controllers require authentication, but the service still fails closed if called without an identity.
            return Task.FromResult(new PagedResult<TicketListItemDto>
            {
                Page = 1,
                PageSize = normalized.PageSize,
                TotalCount = 0
            });
        }

        return _ticketRepository.GetPagedAsync(normalized, visibility, cancellationToken);
    }

    public Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var visibility = GetVisibility();
        return visibility is null
            ? Task.FromResult<TicketDetailsDto?>(null)
            : _ticketRepository.GetDetailsAsync(id, visibility, cancellationToken);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var visibility = GetVisibility();
        if (visibility is null || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return ServiceResult<int>.Failure("You must be signed in to create a ticket.");
        }

        // Defense in depth: the controller also uses the CustomerOnly policy, but the business rule stays in the service.
        if (!_currentUser.IsInRole(AppRoles.Customer))
        {
            return ServiceResult<int>.Failure("Only customers can create tickets.");
        }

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
            CreatedByUserId = _currentUser.UserId,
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

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to update a ticket.");
        }

        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        // Visibility filtering also enforces ownership: customers cannot update tickets hidden from them.
        var ticket = await _ticketRepository.GetByIdAsync(request.Id, visibility, cancellationToken);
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

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to delete a ticket.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(id, visibility, cancellationToken);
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

    // Maps the signed-in user to a row-level visibility scope: Admin sees all, Agent sees unassigned queue plus own assignments, Customer sees own tickets only.
    private TicketVisibility? GetVisibility()
    {
        if (!_currentUser.IsAuthenticated || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return null;
        }

        if (_currentUser.IsInRole(AppRoles.Admin))
        {
            return TicketVisibility.All;
        }

        if (_currentUser.IsInRole(AppRoles.Agent))
        {
            return TicketVisibility.ForAgent(_currentUser.UserId);
        }

        return TicketVisibility.OwnedBy(_currentUser.UserId);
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

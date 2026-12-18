using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets;

// Pusat aturan bisnis tiket Tahap 1: validasi input, nomor tiket, soft delete, dan penjagaan kategori.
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
        // Normalisasi di service agar repository menerima batas halaman yang aman berapa pun pemanggilnya.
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
            return ServiceResult<int>.Failure("Kategori yang dipilih tidak ditemukan.");
        }

        if (!category.IsActive)
        {
            return ServiceResult<int>.Failure("Kategori nonaktif tidak dapat dipakai untuk tiket baru.");
        }

        var now = DateTime.UtcNow;
        var ticket = new Ticket
        {
            // Placeholder unik sementara: kolom TicketNumber wajib + unique, jadi tidak boleh string kosong saat insert pertama.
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

        // Nomor tiket memakai id database agar unik; perlu save kedua setelah id dihasilkan provider.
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
            return ServiceResult.Failure("Tiket tidak ditemukan.");
        }

        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        var ticket = await _ticketRepository.GetByIdAsync(request.Id, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Tiket tidak ditemukan.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure("Kategori yang dipilih tidak ditemukan.");
        }

        // Kategori nonaktif tetap boleh dipertahankan saat edit, tetapi tidak boleh dipilih sebagai kategori baru.
        if (!category.IsActive && ticket.CategoryId != category.Id)
        {
            return ServiceResult.Failure("Kategori nonaktif tidak dapat dipilih untuk tiket.");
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
            return ServiceResult.Failure("Tiket tidak ditemukan.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(id, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Tiket tidak ditemukan.");
        }

        // PRD bagian 7.8: penghapusan tiket bersifat soft delete, bukan DELETE fisik.
        ticket.IsDeleted = true;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    // Validasi domain tetap dijalankan di service agar aturan tidak bergantung hanya pada ModelState MVC.
    private static string? ValidateFields(string? title, string? description, TicketPriority priority)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
        {
            return "Judul tiket wajib diisi.";
        }

        if (trimmedTitle.Length > 200)
        {
            return "Judul tiket maksimal 200 karakter.";
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            return "Deskripsi tiket wajib diisi.";
        }

        if (trimmedDescription.Length > 4000)
        {
            return "Deskripsi tiket maksimal 4000 karakter.";
        }

        if (!Enum.IsDefined(priority))
        {
            return "Prioritas tiket tidak valid.";
        }

        return null;
    }
}

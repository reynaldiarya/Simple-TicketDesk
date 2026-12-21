using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.CannedResponses;

// Canned response data-access contract; admin screens load inactive rows while the agent picker only loads active ones.
public interface ICannedResponseRepository
{
    Task<IReadOnlyList<CannedResponseDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken);

    Task<CannedResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<bool> TitleExistsAsync(string title, int? excludeId, CancellationToken cancellationToken);

    Task AddAsync(CannedResponse response, CancellationToken cancellationToken);

    void Remove(CannedResponse response);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

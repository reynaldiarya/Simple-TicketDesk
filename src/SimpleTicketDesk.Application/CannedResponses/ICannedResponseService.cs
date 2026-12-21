using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.CannedResponses;

// Canned response business-rule contract: unique titles, validated lengths, and active/inactive filtering.
public interface ICannedResponseService
{
    Task<IReadOnlyList<CannedResponseDto>> GetAllAsync(bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<CannedResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(string title, string body, bool isActive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, string title, string body, bool isActive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
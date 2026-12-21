using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Sla.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Sla;

// Validates SLA edits in the service layer so rules do not depend on MVC attributes alone.
public sealed class SlaPolicyService : ISlaPolicyService
{
    private const double MaxHours = 720; // 30 days keeps absurd inputs out while allowing generous plans.

    private readonly ISlaPolicyRepository _slaPolicyRepository;

    public SlaPolicyService(ISlaPolicyRepository slaPolicyRepository)
    {
        _slaPolicyRepository = slaPolicyRepository;
    }

    public Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _slaPolicyRepository.GetAllAsync(cancellationToken);
    }

    public async Task<ServiceResult> UpdateAsync(
        UpdateSlaPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Priority))
        {
            return ServiceResult.Failure("The selected priority is invalid.");
        }

        var validationError = ValidateHours("First response target", request.FirstResponseHours)
                              ?? ValidateHours("Resolution target", request.ResolutionHours);

        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        if (request.ResolutionHours < request.FirstResponseHours)
        {
            return ServiceResult.Failure("Resolution target cannot be shorter than the first response target.");
        }

        var policy = await _slaPolicyRepository.GetByPriorityAsync(request.Priority, cancellationToken);
        if (policy is null)
        {
            return ServiceResult.Failure("SLA policy not found.");
        }

        policy.FirstResponseHours = request.FirstResponseHours;
        policy.ResolutionHours = request.ResolutionHours;
        await _slaPolicyRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private static string? ValidateHours(string label, double hours)
    {
        if (double.IsNaN(hours) || double.IsInfinity(hours) || hours <= 0)
        {
            return $"{label} must be greater than 0 hours.";
        }

        if (hours > MaxHours)
        {
            return $"{label} must not exceed {MaxHours:0} hours.";
        }

        return null;
    }
}
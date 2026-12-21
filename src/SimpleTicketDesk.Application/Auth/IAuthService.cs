using SimpleTicketDesk.Application.Auth.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.Auth;

// Auth business-rule contract: registration, credential sign-in, and sign-out are invoked by the thin AccountController.
public interface IAuthService
{
    Task<ServiceResult<string>> RegisterCustomerAsync(RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthenticatedUserDto>> SignInAsync(LoginRequest request,
        CancellationToken cancellationToken = default);

    Task SignOutAsync();
}
using Microsoft.AspNetCore.Identity;
using SimpleTicketDesk.Application.Auth;
using SimpleTicketDesk.Application.Auth.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Infrastructure.Identity;

// ASP.NET Core Identity implementation of auth use cases; controllers stay thin and never touch password hashes directly.
public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AuthService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<ServiceResult<string>> RegisterCustomerAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0)
        {
            return ServiceResult<string>.Failure("Full name is required.");
        }

        if (fullName.Length > 150)
        {
            return ServiceResult<string>.Failure("Full name must not exceed 150 characters.");
        }

        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length == 0)
        {
            return ServiceResult<string>.Failure("Email is required.");
        }

        var user = new ApplicationUser
        {
            FullName = fullName,
            UserName = email,
            Email = email,
            // No email-confirmation flow exists yet, so new registrations are marked confirmed to allow sign-in.
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return ServiceResult<string>.Failure(DescribeErrors(createResult));
        }

        // Public registration always creates a Customer; elevated roles are assigned only by an admin.
        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Customer);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<string>.Failure(DescribeErrors(roleResult));
        }

        return ServiceResult<string>.Success(user.Id);
    }

    public async Task<ServiceResult<AuthenticatedUserDto>> SignInAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length == 0 || string.IsNullOrEmpty(request.Password))
        {
            return ServiceResult<AuthenticatedUserDto>.Failure("Invalid email or password.");
        }

        // SignInManager issues the auth cookie and applies lockout after repeated failures.
        var result = await _signInManager.PasswordSignInAsync(
            email,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
            {
                return ServiceResult<AuthenticatedUserDto>.Failure(
                    "Account is temporarily locked due to repeated failed sign-in attempts. Try again later.");
            }

            if (result.IsNotAllowed)
            {
                return ServiceResult<AuthenticatedUserDto>.Failure("This account is not allowed to sign in.");
            }

            // Same message for wrong email and wrong password to avoid revealing which accounts exist.
            return ServiceResult<AuthenticatedUserDto>.Failure("Invalid email or password.");
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            await _signInManager.SignOutAsync();
            return ServiceResult<AuthenticatedUserDto>.Failure("Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        return ServiceResult<AuthenticatedUserDto>.Success(new AuthenticatedUserDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? email,
            Role = roles.FirstOrDefault() ?? AppRoles.Customer
        });
    }

    public Task SignOutAsync()
    {
        return _signInManager.SignOutAsync();
    }

    private static string DescribeErrors(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateUserName" or "DuplicateEmail"))
        {
            return "An account with this email already exists.";
        }

        return result.Errors.FirstOrDefault()?.Description ?? "The account could not be created.";
    }
}

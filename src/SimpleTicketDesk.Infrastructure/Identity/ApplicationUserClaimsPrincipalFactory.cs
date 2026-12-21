using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Infrastructure.Identity;

// Adds FullName to the auth cookie so layout/sidebar can greet the user without a database lookup on every request.
public sealed class ApplicationUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaimTypes.FullName, user.FullName ?? string.Empty));

        if (user.TeamId.HasValue)
        {
            identity.AddClaim(new Claim(AppClaimTypes.TeamId,
                user.TeamId.Value.ToString(CultureInfo.InvariantCulture)));
        }

        return identity;
    }
}
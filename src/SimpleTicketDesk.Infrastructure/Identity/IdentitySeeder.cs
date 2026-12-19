using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Infrastructure.Identity;

// Startup seeding: roles must exist before registration, and the initial admin account is created only when none exists with that email.
public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        string adminEmail,
        string adminPassword,
        string adminFullName)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var createRoleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!createRoleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not seed role '{role}': {string.Join("; ", createRoleResult.Errors.Select(error => error.Description))}");
                }
            }
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            // Roles are still seeded; admin creation is skipped until SeedAdmin credentials are configured.
            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var email = adminEmail.Trim();
        var fullName = string.IsNullOrWhiteSpace(adminFullName) ? "Administrator" : adminFullName.Trim();

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                FullName = fullName,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                LockoutEnabled = true
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not seed admin account: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            if (!addRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign Admin role to seeded account: {string.Join("; ", addRoleResult.Errors.Select(error => error.Description))}");
            }
        }
    }
}

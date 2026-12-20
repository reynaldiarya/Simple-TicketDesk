using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Auth;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Infrastructure.Automation;
using SimpleTicketDesk.Infrastructure.Identity;
using SimpleTicketDesk.Infrastructure.Notifications;
using SimpleTicketDesk.Infrastructure.Persistence;
using SimpleTicketDesk.Infrastructure.Repositories;
using SimpleTicketDesk.Infrastructure.Storage;

namespace SimpleTicketDesk.Infrastructure;

// DI registration entry point for Infrastructure: PostgreSQL DbContext, ASP.NET Core Identity, repositories, storage, and Identity-backed services.
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        // SignInManager reads the current request through IHttpContextAccessor when issuing/clearing the auth cookie.
        services.AddHttpContextAccessor();

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Password and lockout settings mirror the registration guidance shown on the Stisla auth pages.
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                options.User.RequireUniqueEmail = true;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "SimpleTicketDesk.Auth";
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.SlidingExpiration = true;
        });

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketCommentRepository, TicketCommentRepository>();
        services.AddScoped<ITicketAttachmentRepository, AttachmentRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<ITicketAutomationRepository, TicketAutomationRepository>();

        // Local disk storage for attachments outside wwwroot; read/write goes through IFileStorage.
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        // Stage 4 background infrastructure: in-process email queue, MailKit sender, and scheduled automation worker.
        services.AddSingleton<ChannelEmailQueue>();
        services.AddSingleton<IEmailQueue>(serviceProvider => serviceProvider.GetRequiredService<ChannelEmailQueue>());
        services.AddTransient<IEmailSender, SmtpEmailSender>();
        services.AddHostedService<EmailDispatcherService>();
        services.AddHostedService<TicketAutomationWorker>();

        return services;
    }
}

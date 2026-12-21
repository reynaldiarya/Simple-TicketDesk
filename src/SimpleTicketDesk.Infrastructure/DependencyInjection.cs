using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Auth;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.CannedResponses;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Dashboard;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Teams;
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
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Resolve the connection string when DbContext is built so test hosts can override configuration before the first query.
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
            }

            options.UseNpgsql(connectionString);
        });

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

            // Browser pages still redirect to the login page; REST API calls receive JSON 401/403 instead of an HTML redirect.
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return context.Response.WriteAsJsonAsync(new { error = "Authentication required." });
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return context.Response.WriteAsJsonAsync(new
                        { error = "You do not have permission to access this resource." });
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
        });

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ITicketCommentRepository, TicketCommentRepository>();
        services.AddScoped<ITicketAttachmentRepository, AttachmentRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ISlaPolicyRepository, SlaPolicyRepository>();
        services.AddScoped<ITicketAutomationRepository, TicketAutomationRepository>();

        // Stage 5 audit history and admin dashboard aggregates reuse the scoped EF Core DbContext/unit of work.
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<ICannedResponseRepository, CannedResponseRepository>();
        services.AddScoped<ISatisfactionSurveyRepository, SatisfactionSurveyRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();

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
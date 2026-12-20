using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Dashboard;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Tickets;

namespace SimpleTicketDesk.Application;

// DI registration entry point for Application services; the Laravel equivalent is binding services in a service provider.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AttachmentPolicy>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ISlaPolicyService, SlaPolicyService>();
        services.AddScoped<ITicketNotificationService, TicketNotificationService>();
        services.AddScoped<ITicketAutomationService, TicketAutomationService>();

        // Stage 5: admin audit history paging and dashboard aggregate service.
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}

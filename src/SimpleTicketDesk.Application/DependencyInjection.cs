using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Categories;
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

        return services;
    }
}

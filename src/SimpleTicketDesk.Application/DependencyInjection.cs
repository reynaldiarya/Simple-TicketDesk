using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Tickets;

namespace SimpleTicketDesk.Application;

// Titik registrasi DI untuk service Application; padanan bind() service provider di Laravel.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }
}

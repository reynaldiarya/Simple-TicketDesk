using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Infrastructure.Persistence;
using SimpleTicketDesk.Infrastructure.Repositories;

namespace SimpleTicketDesk.Infrastructure;

// DI registration entry point for Infrastructure: PostgreSQL DbContext and repository implementations.
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        return services;
    }
}

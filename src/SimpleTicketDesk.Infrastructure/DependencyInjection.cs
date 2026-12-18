using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Infrastructure.Persistence;
using SimpleTicketDesk.Infrastructure.Repositories;

namespace SimpleTicketDesk.Infrastructure;

// Titik registrasi DI untuk Infrastructure: DbContext PostgreSQL dan implementasi repository.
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

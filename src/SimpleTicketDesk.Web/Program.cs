using SimpleTicketDesk.Application;
using SimpleTicketDesk.Infrastructure;

// Composition root: DI container, middleware pipeline, and routing are wired here (the Laravel bootstrap/app.php equivalent).
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddControllersWithViews();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ASP.NET Core middleware pipeline is equivalent to the Laravel HTTP kernel/middleware; order matters.
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

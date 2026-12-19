using SimpleTicketDesk.Application;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Infrastructure;
using SimpleTicketDesk.Infrastructure.Identity;
using SimpleTicketDesk.Infrastructure.Storage;
using SimpleTicketDesk.Web.Services;

// Composition root: DI container, middleware pipeline, and routing are wired here (the Laravel bootstrap/app.php equivalent).
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddControllersWithViews();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// Stage 3 configuration sections: attachment validation limits and out-of-wwwroot file storage path.
builder.Services.Configure<AttachmentOptions>(builder.Configuration.GetSection(AttachmentOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

// Policy-based authorization: controllers reference names from AppPolicies instead of duplicating role strings.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.AdminOnly, policy => policy.RequireRole(AppRoles.Admin));
    options.AddPolicy(AppPolicies.StaffOnly, policy => policy.RequireRole(AppRoles.Agent, AppRoles.Admin));
    options.AddPolicy(AppPolicies.CustomerOnly, policy => policy.RequireRole(AppRoles.Customer));
});

// ICurrentUser adapts HttpContext.User claims into the request-scoped abstraction used by Application services.
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ASP.NET Core middleware pipeline is equivalent to the Laravel HTTP kernel/middleware; order matters.
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Roles are always seeded; the initial admin is created only when SeedAdmin credentials are configured.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        builder.Configuration["SeedAdmin:Email"] ?? string.Empty,
        builder.Configuration["SeedAdmin:Password"] ?? string.Empty,
        builder.Configuration["SeedAdmin:FullName"] ?? string.Empty);
}

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

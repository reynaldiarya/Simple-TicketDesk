using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Localization;
using Microsoft.OpenApi;
using SimpleTicketDesk.Application;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Infrastructure;
using SimpleTicketDesk.Infrastructure.Identity;
using SimpleTicketDesk.Infrastructure.Storage;
using SimpleTicketDesk.Web.Services;

// Composition root: DI container, middleware pipeline, and routing are wired here (the Laravel bootstrap/app.php equivalent).
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // REST API enums (status, priority, audit action) serialize as readable strings instead of numeric values.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// Stage 5 API docs: Swagger/OpenAPI describes the read-only endpoints under /api; the endpoints still require sign-in.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Simple TicketDesk API",
        Version = "v1",
        Description = "Read-only helpdesk endpoints. Sign in through /Account/Login first; API calls reuse that Identity cookie session and return 401 when unauthenticated. Customers only see their own tickets and never receive internal notes."
    });
});

// Configuration sections: Stage 3 attachment/storage limits plus Stage 4 email queue and automation schedules.
builder.Services.Configure<AttachmentOptions>(builder.Configuration.GetSection(AttachmentOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<TicketAutomationOptions>(builder.Configuration.GetSection(TicketAutomationOptions.SectionName));

// Model binding and numeric inputs use dot decimals on every machine; this keeps SLA forms stable regardless of OS locale.
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture);
    options.SupportedCultures = new[] { CultureInfo.InvariantCulture };
    options.SupportedUICultures = new[] { CultureInfo.InvariantCulture };
});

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
app.UseRequestLocalization();
app.UseHttpsRedirection();

// Swagger UI stays public documentation; every /api endpoint enforces Identity authentication itself.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Simple TicketDesk API v1");
    options.DocumentTitle = "Simple TicketDesk API docs";
});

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

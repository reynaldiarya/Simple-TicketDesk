using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using SimpleTicketDesk.Application;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Infrastructure;
using SimpleTicketDesk.Infrastructure.Identity;
using SimpleTicketDesk.Infrastructure.Persistence;
using SimpleTicketDesk.Infrastructure.Storage;
using SimpleTicketDesk.Web.Hubs;
using SimpleTicketDesk.Web.Middleware;
using SimpleTicketDesk.Web.Services;

// Composition root: DI container, middleware pipeline, and routing are wired here (the Laravel bootstrap/app.php equivalent).
var builder = WebApplication.CreateBuilder(args);

// Serilog writes structured events with message templates and properties; CorrelationId is added per request by middleware.
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "SimpleTicketDesk");

    if (context.HostingEnvironment.IsDevelopment())
    {
        // Readable console lines for local development, still carrying structured properties.
        configuration.WriteTo.Console(
            outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} CorrelationId={CorrelationId}{NewLine}{Exception}");
    }
    else
    {
        // Container logs stay machine-parseable JSON with all structured properties intact.
        configuration.WriteTo.Console(new CompactJsonFormatter());
    }
});

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // REST API enums (status, priority, audit action) serialize as readable strings instead of numeric values.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

// SignalR pushes live ticket notifications; camelCase payloads match the browser client's property names.
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddScoped<ITicketRealtimeNotifier, SignalRTicketRealtimeNotifier>();

// API docs: Swagger/OpenAPI describes the read-only endpoints under /api; the endpoints still require sign-in.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Simple TicketDesk API",
        Version = "v1",
        Description =
            "Read-only helpdesk endpoints. Sign in through /Account/Login first; API calls reuse that Identity cookie session and return 401 when unauthenticated. Customers only see their own tickets and never receive internal notes."
    });
});

// Configuration sections: attachment/storage limits, email queue, and automation schedules.
builder.Services.Configure<AttachmentOptions>(builder.Configuration.GetSection(AttachmentOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<TicketAutomationOptions>(
    builder.Configuration.GetSection(TicketAutomationOptions.SectionName));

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

// Correlation middleware runs first so exception, authentication, and request logs all share the same correlation id.
app.UseMiddleware<CorrelationIdMiddleware>();

// One structured HTTP completion event per request; the default template excludes query strings, bodies, and headers.
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("CorrelationId", httpContext.TraceIdentifier);
    };
});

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

// Roles are always seeded; containers opt into Database:AutoMigrate so a fresh database becomes usable on first start.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
    {
        await dbContext.Database.MigrateAsync();
    }

    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        app.Configuration["SeedAdmin:Email"] ?? string.Empty,
        app.Configuration["SeedAdmin:Password"] ?? string.Empty,
        app.Configuration["SeedAdmin:FullName"] ?? string.Empty);
}

app.MapStaticAssets();
app.MapHub<TicketHub>("/hubs/tickets");
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Entry-point marker exposed publicly so WebApplicationFactory integration tests can host the real app pipeline.
public partial class Program
{
}
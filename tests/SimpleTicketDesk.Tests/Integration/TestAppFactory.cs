using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace SimpleTicketDesk.Tests.Integration;

// Boots the real Web pipeline for HTTP integration tests with a dedicated PostgreSQL database and isolated attachment storage.
public sealed class TestAppFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@simpleticketdesk.test";

    public const string AdminPassword = "TestAdmin12345";

    public const string AdminFullName = "Test Administrator";

    private readonly string _attachmentStoragePath = Path.Combine(
        Path.GetTempPath(),
        "SimpleTicketDesk.Tests",
        "attachments-" + Guid.NewGuid().ToString("N"));

    public TestAppFactory()
    {
        // A dedicated test database is supplied through the environment so tests can never migrate or write into the development database.
        ConnectionString = Environment.GetEnvironmentVariable("SIMPLETICKETDESK_TEST_CONNECTION") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException(
                "Set SIMPLETICKETDESK_TEST_CONNECTION to a PostgreSQL connection string before running the integration tests.");
        }
    }

    public string ConnectionString { get; }

    public string AttachmentStoragePath => _attachmentStoragePath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Database:AutoMigrate"] = "true",
                ["SeedAdmin:Email"] = AdminEmail,
                ["SeedAdmin:Password"] = AdminPassword,
                ["SeedAdmin:FullName"] = AdminFullName,
                ["Storage:AttachmentsPath"] = _attachmentStoragePath,
                ["Email:Enabled"] = "false",
                ["Automation:ScanIntervalSeconds"] = "3600",
                ["Automation:ResolvedAutoCloseAfterDays"] = "3"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        try
        {
            if (Directory.Exists(_attachmentStoragePath))
            {
                Directory.Delete(_attachmentStoragePath, recursive: true);
            }
        }
        catch (IOException)
        {
            // Temporary attachment files can be left behind if the OS still holds a handle; they are safe to remove later.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

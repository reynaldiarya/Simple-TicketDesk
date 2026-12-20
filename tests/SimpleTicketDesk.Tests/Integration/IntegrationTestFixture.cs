using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Categories;

namespace SimpleTicketDesk.Tests.Integration;

// Shared fixture keeps one host and one migrated database for the integration collection, so tests run serially against real HTTP endpoints.
public sealed class IntegrationTestFixture : IAsyncLifetime
{
    public TestAppFactory Factory { get; } = new();

    public int ActiveCategoryId { get; private set; }

    public string ActiveCategoryName { get; } = "Test Category " + Guid.NewGuid().ToString("N");

    public async Task InitializeAsync()
    {
        // Accessing Server triggers Program startup, including migration and admin/role seeding.
        _ = Factory.Server;

        using var scope = Factory.Services.CreateScope();
        var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var result = await categoryService.CreateAsync(ActiveCategoryName, isActive: true);

        Assert.True(result.Succeeded, result.Error);
        ActiveCategoryId = result.Value;
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<IntegrationTestFixture>
{
    public const string Name = "Integration";
}

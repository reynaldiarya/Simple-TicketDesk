using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Integration;

// HTTP helpers exercise the same form posts, cookies, antiforgery tokens, and JSON payloads a real browser or API client sends.
internal static class HttpTestExtensions
{
    public const string DefaultPassword = "TestPass12345";

    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static HttpClient CreateHttpClient(this TestAppFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("http://localhost")
        });
    }

    public static string UniqueEmail(string prefix)
    {
        return $"{prefix}-{Guid.NewGuid():N}@simpleticketdesk.test";
    }

    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"No antiforgery token was rendered on {url}.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client,
        string url,
        IReadOnlyDictionary<string, string> fields,
        string? antiforgeryToken = null)
    {
        var values = new Dictionary<string, string>(fields);
        if (antiforgeryToken is not null)
        {
            values["__RequestVerificationToken"] = antiforgeryToken;
        }

        return await client.PostAsync(url, new FormUrlEncodedContent(values));
    }

    public static async Task RegisterCustomerAsync(
        this HttpClient client,
        string fullName,
        string email,
        string password = DefaultPassword)
    {
        var token = await client.GetAntiforgeryTokenAsync("/Account/Register");
        var response = await client.PostFormAsync(
            "/Account/Register",
            new Dictionary<string, string>
            {
                ["FullName"] = fullName,
                ["Email"] = email,
                ["Password"] = password,
                ["ConfirmPassword"] = password
            },
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith("/Account/Login", response.Headers.Location?.ToString() ?? string.Empty,
            StringComparison.Ordinal);
    }

    public static async Task LoginAsync(
        this HttpClient client,
        string email,
        string password)
    {
        var token = await client.GetAntiforgeryTokenAsync("/Account/Login");
        var response = await client.PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password
            },
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.DoesNotContain("/Account/Login", response.Headers.Location?.ToString() ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<int> CreateTicketAsync(
        this HttpClient client,
        string title,
        string description,
        int categoryId,
        TicketPriority priority,
        IReadOnlyDictionary<string, string>? extraFields = null)
    {
        var token = await client.GetAntiforgeryTokenAsync("/Tickets/Create");
        var fields = new Dictionary<string, string>
        {
            ["Title"] = title,
            ["Description"] = description,
            ["CategoryId"] = categoryId.ToString(CultureInfo.InvariantCulture),
            ["Priority"] = ((int)priority).ToString(CultureInfo.InvariantCulture)
        };

        if (extraFields is not null)
        {
            foreach (var pair in extraFields)
            {
                fields[pair.Key] = pair.Value;
            }
        }

        var response = await client.PostFormAsync("/Tickets/Create", fields, token);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var location = response.Headers.Location?.ToString() ?? string.Empty;
        var match = Regex.Match(location, @"/Tickets/Details/(\d+)");
        Assert.True(match.Success, $"Ticket creation redirected to an unexpected location: {location}");
        return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    public static async Task<HttpResponseMessage> AddCommentAsync(
        this HttpClient client,
        int ticketId,
        string body,
        bool isInternal = false)
    {
        var token = await client.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var fields = new Dictionary<string, string>
        {
            ["Body"] = body
        };

        if (isInternal)
        {
            fields["IsInternal"] = "true";
        }

        var response = await client.PostFormAsync($"/Tickets/AddComment/{ticketId}", fields, token);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response;
    }

    public static async Task<HttpResponseMessage> ChangeStatusAsync(
        this HttpClient client,
        int ticketId,
        TicketStatus newStatus)
    {
        var token = await client.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var response = await client.PostFormAsync(
            $"/Tickets/ChangeStatus/{ticketId}",
            new Dictionary<string, string>
            {
                ["newStatus"] = ((int)newStatus).ToString(CultureInfo.InvariantCulture)
            },
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response;
    }

    public static async Task<HttpResponseMessage> TakeTicketAsync(this HttpClient client, int ticketId)
    {
        var token = await client.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var response = await client.PostFormAsync($"/Tickets/Take/{ticketId}", new Dictionary<string, string>(), token);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response;
    }

    public static async Task PromoteToAgentAsync(this TestAppFactory factory, string email)
    {
        await factory.SetRoleAndTeamAsync(email, AppRoles.Agent);
    }

    // Exercises the admin user edit form so role and optional team membership are stored together like the UI does.
    public static async Task SetRoleAndTeamAsync(
        this TestAppFactory factory,
        string email,
        string role,
        int? teamId = null)
    {
        using var adminClient = factory.CreateHttpClient();
        await adminClient.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);

        string? userId;
        using (var scope = factory.Services.CreateScope())
        {
            var userAdminService = scope.ServiceProvider.GetRequiredService<IUserAdminService>();
            var users = await userAdminService.GetAllAsync();
            userId = users.SingleOrDefault(user => user.Email == email)?.Id;
        }

        Assert.False(string.IsNullOrWhiteSpace(userId), $"Registered user '{email}' was not found.");

        var fields = new Dictionary<string, string>
        {
            ["Role"] = role
        };

        if (teamId.HasValue)
        {
            fields["TeamId"] = teamId.Value.ToString(CultureInfo.InvariantCulture);
        }

        var token = await adminClient.GetAntiforgeryTokenAsync($"/Users/Edit/{userId}");
        var response = await adminClient.PostFormAsync($"/Users/Edit/{userId}", fields, token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith("/Users", response.Headers.Location?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        var value = JsonSerializer.Deserialize<T>(json, JsonOptions);
        Assert.NotNull(value);
        return value!;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        // Property names are camelCase and enums are strings in the public API contract.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
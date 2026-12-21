using System.Net;
using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Integration;

// Covers authentication boundaries, customer isolation, and staff-only/internal content protection through MVC and the REST API.
[Collection(IntegrationCollection.Name)]
public sealed class ApiAuthenticationAndVisibilityTests
{
    private readonly IntegrationTestFixture _fixture;

    public ApiAuthenticationAndVisibilityTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ProtectedEndpoints_RejectAnonymousCallers()
    {
        using var client = _fixture.Factory.CreateHttpClient();

        var apiResponse = await client.GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.Unauthorized, apiResponse.StatusCode);
        Assert.Equal("application/json", apiResponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Authentication required.", await apiResponse.Content.ReadAsStringAsync());

        var apiDetailsResponse = await client.GetAsync("/api/tickets/1");
        Assert.Equal(HttpStatusCode.Unauthorized, apiDetailsResponse.StatusCode);

        var ticketsPage = await client.GetAsync("/Tickets");
        Assert.Equal(HttpStatusCode.Redirect, ticketsPage.StatusCode);
        Assert.Contains("/Account/Login", ticketsPage.Headers.Location?.ToString() ?? string.Empty);

        var dashboard = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, dashboard.StatusCode);
        Assert.Contains("/Account/Login", dashboard.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task CorrelationId_IsEchoedWhenSafe_AndGeneratedOtherwise()
    {
        using var client = _fixture.Factory.CreateHttpClient();

        using var suppliedRequest = new HttpRequestMessage(HttpMethod.Get, "/api/tickets");
        suppliedRequest.Headers.Add("X-Correlation-ID", "client-trace-123");
        var suppliedResponse = await client.SendAsync(suppliedRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, suppliedResponse.StatusCode);
        Assert.Equal("client-trace-123", Assert.Single(suppliedResponse.Headers.GetValues("X-Correlation-ID")));

        using var unsafeRequest = new HttpRequestMessage(HttpMethod.Get, "/api/tickets");
        unsafeRequest.Headers.TryAddWithoutValidation("X-Correlation-ID", "unsafe value!");
        var unsafeResponse = await client.SendAsync(unsafeRequest);
        var generatedId = Assert.Single(unsafeResponse.Headers.GetValues("X-Correlation-ID"));
        Assert.NotEqual("unsafe value!", generatedId);
        Assert.Matches("^[a-f0-9]{32}$", generatedId);

        var noHeaderResponse = await client.GetAsync("/api/tickets");
        Assert.Matches("^[a-f0-9]{32}$", Assert.Single(noHeaderResponse.Headers.GetValues("X-Correlation-ID")));
    }

    [Fact]
    public async Task Customer_SeesOnlyOwnTickets_AndNeverInternalNotesOrAuditTrail()
    {
        var aliceEmail = HttpTestExtensions.UniqueEmail("alice");
        var bobEmail = HttpTestExtensions.UniqueEmail("bob");
        var title = "Printer issue " + Guid.NewGuid().ToString("N");

        using var alice = _fixture.Factory.CreateHttpClient();
        await alice.RegisterCustomerAsync("Alice Example", aliceEmail);
        await alice.LoginAsync(aliceEmail, HttpTestExtensions.DefaultPassword);
        var ticketId = await alice.CreateTicketAsync(
            title,
            "The office printer does not turn on.",
            _fixture.ActiveCategoryId,
            TicketPriority.High);

        var aliceDetailsBeforeStaff = await (await alice.GetAsync($"/api/tickets/{ticketId}"))
            .ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(title, aliceDetailsBeforeStaff.Title);
        Assert.Equal(TicketPriority.High, aliceDetailsBeforeStaff.Priority);
        Assert.Equal(TicketStatus.Open, aliceDetailsBeforeStaff.Status);
        Assert.Equal("Alice Example", aliceDetailsBeforeStaff.CreatedByName);
        Assert.Equal(_fixture.ActiveCategoryName, aliceDetailsBeforeStaff.CategoryName);
        Assert.NotNull(aliceDetailsBeforeStaff.FirstResponseDueAt);
        Assert.NotNull(aliceDetailsBeforeStaff.ResolutionDueAt);
        Assert.Equal(
            TimeSpan.FromHours(20),
            aliceDetailsBeforeStaff.ResolutionDueAt!.Value - aliceDetailsBeforeStaff.FirstResponseDueAt!.Value);

        // Another customer must not discover the ticket through either the API or the MVC detail page.
        using var bob = _fixture.Factory.CreateHttpClient();
        await bob.RegisterCustomerAsync("Bob Example", bobEmail);
        await bob.LoginAsync(bobEmail, HttpTestExtensions.DefaultPassword);

        var bobTicketList = await (await bob.GetAsync("/api/tickets")).ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.DoesNotContain(bobTicketList.Items, item => item.Id == ticketId);

        var bobTicketResponse = await bob.GetAsync($"/api/tickets/{ticketId}");
        Assert.Equal(HttpStatusCode.NotFound, bobTicketResponse.StatusCode);

        var bobDetailsPage = await bob.GetAsync($"/Tickets/Details/{ticketId}");
        Assert.Equal(HttpStatusCode.NotFound, bobDetailsPage.StatusCode);

        // Staff add one internal note and one public reply, then change priority so an audit entry exists.
        var internalBody = "Internal diagnostic note " + Guid.NewGuid().ToString("N");
        var publicBody = "Public reply " + Guid.NewGuid().ToString("N");

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);
        await admin.AddCommentAsync(ticketId, internalBody, isInternal: true);
        await admin.AddCommentAsync(ticketId, publicBody);

        var editToken = await admin.GetAntiforgeryTokenAsync($"/Tickets/Edit/{ticketId}");
        var editResponse = await admin.PostFormAsync(
            $"/Tickets/Edit/{ticketId}",
            new Dictionary<string, string>
            {
                ["Title"] = title,
                ["Description"] = "The office printer does not turn on.",
                ["CategoryId"] = _fixture.ActiveCategoryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Priority"] = ((int)TicketPriority.Urgent).ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            editToken);
        Assert.Equal(HttpStatusCode.Redirect, editResponse.StatusCode);

        // Customer payload keeps only the public reply and never receives audit history.
        var aliceDetailsAfterStaff = await (await alice.GetAsync($"/api/tickets/{ticketId}"))
            .ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketPriority.Urgent, aliceDetailsAfterStaff.Priority);
        var aliceComment = Assert.Single(aliceDetailsAfterStaff.Comments);
        Assert.Equal(publicBody, aliceComment.Body);
        Assert.False(aliceComment.IsInternal);
        Assert.DoesNotContain(aliceDetailsAfterStaff.Comments, comment => comment.IsInternal);
        Assert.Empty(aliceDetailsAfterStaff.AuditLogs);

        var aliceApiList = await (await alice.GetAsync("/api/tickets")).ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(aliceApiList.Items, item => item.Id == ticketId && item.Priority == TicketPriority.Urgent);

        var aliceDetailsHtml = await (await alice.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains(publicBody, aliceDetailsHtml);
        Assert.DoesNotContain(internalBody, aliceDetailsHtml);
        Assert.DoesNotContain("Audit trail", aliceDetailsHtml);

        // Staff see both comments, the priority audit entry, and the internal-note marker.
        var adminDetails = await (await admin.GetAsync($"/api/tickets/{ticketId}"))
            .ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Contains(adminDetails.Comments, comment => comment.IsInternal && comment.Body == internalBody);
        Assert.Contains(adminDetails.Comments, comment => !comment.IsInternal && comment.Body == publicBody);
        var priorityAudit = Assert.Single(adminDetails.AuditLogs);
        Assert.Equal(AuditAction.PriorityChanged, priorityAudit.Action);
        Assert.Equal(nameof(TicketPriority.High), priorityAudit.OldValue);
        Assert.Equal(nameof(TicketPriority.Urgent), priorityAudit.NewValue);

        var adminDetailsHtml = await (await admin.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains(internalBody, adminDetailsHtml);
        Assert.Contains("Audit trail", adminDetailsHtml);
    }

    [Fact]
    public async Task Customer_CannotOpenStaffOrAdminPagesOrActions()
    {
        var email = HttpTestExtensions.UniqueEmail("customer");
        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Restricted Customer", email);
        await customer.LoginAsync(email, HttpTestExtensions.DefaultPassword);

        foreach (var path in new[]
                     { "/Users", "/AuditLogs", "/Categories", "/SlaPolicies", "/CannedResponses", "/Teams" })
        {
            var response = await customer.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location?.ToString() ?? string.Empty);
        }

        var ticketId = await customer.CreateTicketAsync(
            "Access check " + Guid.NewGuid().ToString("N"),
            "Customer tries to call a staff-only action.",
            _fixture.ActiveCategoryId,
            TicketPriority.Low);

        var token = await customer.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var takeResponse = await customer.PostFormAsync(
            $"/Tickets/Take/{ticketId}",
            new Dictionary<string, string>(),
            token);
        Assert.Equal(HttpStatusCode.Redirect, takeResponse.StatusCode);
        Assert.Contains("/Account/AccessDenied", takeResponse.Headers.Location?.ToString() ?? string.Empty);

        // The forbidden POST must not have assigned the ticket.
        var details = await (await customer.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Null(details.AssignedAgentId);
    }
}
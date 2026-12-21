using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Integration;

// Drives the main helpdesk journey: register, create, take, reply, resolve, close, and inspect the audit trail.
[Collection(IntegrationCollection.Name)]
public sealed class TicketWorkflowFlowTests
{
    private readonly IntegrationTestFixture _fixture;

    public TicketWorkflowFlowTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task MainFlow_CustomerCreates_AgentTakesAndResolves_CustomerCloses_WithAuditTrail()
    {
        var customerEmail = HttpTestExtensions.UniqueEmail("flow-customer");
        var agentEmail = HttpTestExtensions.UniqueEmail("flow-agent");
        var title = "Laptop will not boot " + Guid.NewGuid().ToString("N");

        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Flow Customer", customerEmail);
        await customer.LoginAsync(customerEmail, HttpTestExtensions.DefaultPassword);

        var ticketId = await customer.CreateTicketAsync(
            title,
            "The laptop shows a black screen after pressing power.",
            _fixture.ActiveCategoryId,
            TicketPriority.Medium);

        var created = await (await customer.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.Open, created.Status);
        Assert.Equal(TicketPriority.Medium, created.Priority);
        Assert.Null(created.FirstRespondedAt);
        Assert.Null(created.ResolvedAt);
        Assert.Equal(
            TimeSpan.FromHours(40),
            created.ResolutionDueAt!.Value - created.FirstResponseDueAt!.Value);

        // The workflow table rejects a customer jumping straight from Open to Closed.
        await customer.ChangeStatusAsync(ticketId, TicketStatus.Closed);
        var afterInvalidTransition = await (await customer.GetAsync($"/api/tickets/{ticketId}"))
            .ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.Open, afterInvalidTransition.Status);

        using var agent = _fixture.Factory.CreateHttpClient();
        await agent.RegisterCustomerAsync("Flow Agent", agentEmail);
        await _fixture.Factory.PromoteToAgentAsync(agentEmail);
        await agent.LoginAsync(agentEmail, HttpTestExtensions.DefaultPassword);

        // Agents see unassigned tickets in their queue and the queue-oriented dashboard.
        var queue = await (await agent.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(queue.Items, item => item.Id == ticketId);

        var agentDashboard = await (await agent.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("Ticket queue", agentDashboard);
        Assert.DoesNotContain("Ticket desk overview", agentDashboard);

        await agent.TakeTicketAsync(ticketId);
        var taken = await (await agent.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.False(string.IsNullOrWhiteSpace(taken.AssignedAgentId));
        Assert.Equal("Flow Agent", taken.AssignedAgentName);

        await agent.ChangeStatusAsync(ticketId, TicketStatus.InProgress);
        var inProgress = await (await agent.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.InProgress, inProgress.Status);
        Assert.NotNull(inProgress.FirstRespondedAt);

        var replyBody = "Please try a different power adapter.";
        await agent.AddCommentAsync(ticketId, replyBody);

        await agent.ChangeStatusAsync(ticketId, TicketStatus.Resolved);
        var resolved = await (await agent.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.Resolved, resolved.Status);
        Assert.NotNull(resolved.ResolvedAt);
        Assert.Contains(resolved.Comments, comment => comment.Body == replyBody && !comment.IsInternal);

        // Customer sees the reply and resolves the ticket by closing it.
        var customerDetailsHtml =
            await (await customer.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains(replyBody, customerDetailsHtml);
        Assert.Contains("Close ticket", customerDetailsHtml);

        await customer.ChangeStatusAsync(ticketId, TicketStatus.Closed);
        var closed = await (await customer.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.Closed, closed.Status);

        // Closed is terminal: even a customer-driven transition attempt leaves the status unchanged.
        await customer.ChangeStatusAsync(ticketId, TicketStatus.InProgress);
        var stillClosed =
            await (await customer.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(TicketStatus.Closed, stillClosed.Status);

        var auditLogs = await (await agent.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Contains(auditLogs.AuditLogs, entry =>
            entry.Action == AuditAction.AssignmentChanged
            && entry.NewValue == "Flow Agent"
            && entry.ActorName == "Flow Agent");
        Assert.Contains(auditLogs.AuditLogs, entry =>
            entry.Action == AuditAction.StatusChanged
            && entry.OldValue == "Open"
            && entry.NewValue == "In Progress");
        Assert.Contains(auditLogs.AuditLogs, entry =>
            entry.Action == AuditAction.StatusChanged
            && entry.OldValue == "In Progress"
            && entry.NewValue == "Resolved");
        Assert.Contains(auditLogs.AuditLogs, entry =>
            entry.Action == AuditAction.StatusChanged
            && entry.OldValue == "Resolved"
            && entry.NewValue == "Closed"
            && entry.ActorName == "Flow Customer");

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);
        var auditPage = await admin.GetAsync("/AuditLogs");
        Assert.Equal(HttpStatusCode.OK, auditPage.StatusCode);
        var auditHtml = await auditPage.Content.ReadAsStringAsync();
        Assert.Contains(closed.TicketNumber, auditHtml);
        Assert.Contains("Flow Agent", auditHtml);
    }

    [Fact]
    public async Task Admin_AssignsAgent_AndDashboardStatisticsAreRoleAware()
    {
        var customerEmail = HttpTestExtensions.UniqueEmail("dashboard-customer");
        var agentEmail = HttpTestExtensions.UniqueEmail("dashboard-agent");
        var title = "VPN access request " + Guid.NewGuid().ToString("N");

        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Dashboard Customer", customerEmail);
        await customer.LoginAsync(customerEmail, HttpTestExtensions.DefaultPassword);
        var ticketId = await customer.CreateTicketAsync(
            title,
            "I need VPN access for remote work.",
            _fixture.ActiveCategoryId,
            TicketPriority.Low);

        using var agentProbe = _fixture.Factory.CreateHttpClient();
        await agentProbe.RegisterCustomerAsync("Dashboard Agent", agentEmail);
        await _fixture.Factory.PromoteToAgentAsync(agentEmail);

        string agentId;
        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var userAdminService = scope.ServiceProvider.GetRequiredService<IUserAdminService>();
            var users = await userAdminService.GetAllAsync();
            agentId = users.Single(user => user.Email == agentEmail).Id;
        }

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);

        // Admin dashboard shows Stage 5 statistics; customer and agent dashboards stay role-appropriate.
        var adminDashboard = await (await admin.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("Ticket desk overview", adminDashboard);
        Assert.Contains("Total tickets", adminDashboard);
        Assert.Contains("Registered users", adminDashboard);

        var customerDashboard = await (await customer.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("My tickets", customerDashboard);
        Assert.DoesNotContain("Ticket desk overview", customerDashboard);

        var token = await admin.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var assignResponse = await admin.PostFormAsync(
            $"/Tickets/AssignAgent/{ticketId}",
            new Dictionary<string, string>
            {
                ["agentUserId"] = agentId
            },
            token);
        Assert.Equal(HttpStatusCode.Redirect, assignResponse.StatusCode);

        var adminDetails =
            await (await admin.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        Assert.Equal(agentId, adminDetails.AssignedAgentId);
        Assert.Equal("Dashboard Agent", adminDetails.AssignedAgentName);
        Assert.Contains(adminDetails.AuditLogs, entry =>
            entry.Action == AuditAction.AssignmentChanged
            && entry.OldValue == "Unassigned"
            && entry.NewValue == "Dashboard Agent");

        // Admin's API list sees every ticket, while the customer still sees only their own.
        var adminList = await (await admin.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(adminList.Items, item => item.Id == ticketId && item.AssignedAgentName == "Dashboard Agent");

        using var agent = _fixture.Factory.CreateHttpClient();
        await agent.LoginAsync(agentEmail, HttpTestExtensions.DefaultPassword);
        var agentList = await (await agent.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(agentList.Items, item => item.Id == ticketId);

        var customerList = await (await customer.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(customerList.Items, item => item.Id == ticketId);
    }
}
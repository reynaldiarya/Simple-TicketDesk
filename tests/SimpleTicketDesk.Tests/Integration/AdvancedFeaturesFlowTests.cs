using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Integration;

// Covers the optional advanced features over real HTTP: canned reply picker, post-closure survey, and team-scoped queues.
[Collection(IntegrationCollection.Name)]
public sealed class AdvancedFeaturesFlowTests
{
    private readonly IntegrationTestFixture _fixture;

    public AdvancedFeaturesFlowTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CannedResponses_AdminCreates_AgentSeesPicker_CustomerDoesNot()
    {
        var templateTitle = "Request error details " + Guid.NewGuid().ToString("N");
        var templateBody = "Please reply with the exact error message and when it started. " +
                           Guid.NewGuid().ToString("N");

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);

        var createToken = await admin.GetAntiforgeryTokenAsync("/CannedResponses/Create");
        var createResponse = await admin.PostFormAsync(
            "/CannedResponses/Create",
            new Dictionary<string, string>
            {
                ["Title"] = templateTitle,
                ["Body"] = templateBody,
                ["IsActive"] = "true"
            },
            createToken);
        Assert.Equal(HttpStatusCode.Redirect, createResponse.StatusCode);
        Assert.EndsWith("/CannedResponses", createResponse.Headers.Location?.ToString() ?? string.Empty,
            StringComparison.Ordinal);

        var customerEmail = HttpTestExtensions.UniqueEmail("canned-customer");
        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Canned Customer", customerEmail);
        await customer.LoginAsync(customerEmail, HttpTestExtensions.DefaultPassword);

        var ticketId = await customer.CreateTicketAsync(
            "Reply shortcuts check " + Guid.NewGuid().ToString("N"),
            "Customer needs help with expected reply shortcuts.",
            _fixture.ActiveCategoryId,
            TicketPriority.Medium);

        // Customers never receive staff reply templates or the picker.
        var customerDetails =
            await (await customer.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("for=\"canned-response-select\"", customerDetails);
        Assert.DoesNotContain(templateTitle, customerDetails);

        var agentEmail = HttpTestExtensions.UniqueEmail("canned-agent");
        using var agentProbe = _fixture.Factory.CreateHttpClient();
        await agentProbe.RegisterCustomerAsync("Canned Agent", agentEmail);
        await _fixture.Factory.PromoteToAgentAsync(agentEmail);

        using var agent = _fixture.Factory.CreateHttpClient();
        await agent.LoginAsync(agentEmail, HttpTestExtensions.DefaultPassword);

        var agentDetails = await (await agent.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains("for=\"canned-response-select\"", agentDetails);
        Assert.Contains("Canned response", agentDetails);
        Assert.Contains(templateTitle, agentDetails);
        Assert.Contains(templateBody, agentDetails);
    }

    [Fact]
    public async Task SatisfactionSurvey_CustomerSubmitsOnceAfterClosure_AndAdminDashboardTracksIt()
    {
        var customerEmail = HttpTestExtensions.UniqueEmail("survey-customer");
        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Survey Customer", customerEmail);
        await customer.LoginAsync(customerEmail, HttpTestExtensions.DefaultPassword);

        var ticketId = await customer.CreateTicketAsync(
            "Survey flow " + Guid.NewGuid().ToString("N"),
            "Ticket closure unlocks the customer satisfaction survey.",
            _fixture.ActiveCategoryId,
            TicketPriority.Low);

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);

        // Staff resolve the ticket; only the customer can close it and then rate the support received.
        await admin.ChangeStatusAsync(ticketId, TicketStatus.InProgress);
        await admin.ChangeStatusAsync(ticketId, TicketStatus.Resolved);

        var openDetails = await (await customer.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Rate your support experience", openDetails);

        await customer.ChangeStatusAsync(ticketId, TicketStatus.Closed);

        var closedDetails = await (await customer.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains("Rate your support experience", closedDetails);

        var comment = "Quick and clear resolution " + Guid.NewGuid().ToString("N");
        var submitToken = await customer.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var submitResponse = await customer.PostFormAsync(
            $"/Tickets/SubmitSurvey/{ticketId}",
            new Dictionary<string, string>
            {
                ["Rating"] = "5",
                ["Comment"] = comment
            },
            submitToken);
        Assert.Equal(HttpStatusCode.Redirect, submitResponse.StatusCode);

        var afterSubmit = await (await customer.GetAsync($"/Tickets/Details/{ticketId}")).Content.ReadAsStringAsync();
        Assert.Contains("Customer satisfaction", afterSubmit);
        Assert.Contains("5 / 5", afterSubmit);
        Assert.Contains(comment, afterSubmit);
        Assert.DoesNotContain("Rate your support experience", afterSubmit);

        // A second submission is rejected and cannot overwrite the first rating.
        var retryToken = await customer.GetAntiforgeryTokenAsync($"/Tickets/Details/{ticketId}");
        var retryResponse = await customer.PostFormAsync(
            $"/Tickets/SubmitSurvey/{ticketId}",
            new Dictionary<string, string>
            {
                ["Rating"] = "1",
                ["Comment"] = "Changed mind"
            },
            retryToken);
        Assert.Equal(HttpStatusCode.Redirect, retryResponse.StatusCode);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var surveyRepository = scope.ServiceProvider.GetRequiredService<ISatisfactionSurveyRepository>();
            var survey = await surveyRepository.GetByTicketAsync(ticketId, CancellationToken.None);
            Assert.NotNull(survey);
            Assert.Equal(5, survey.Rating);
            Assert.Equal(comment, survey.Comment);
        }

        var adminDashboard = await (await admin.GetAsync("/")).Content.ReadAsStringAsync();
        Assert.Contains("Average satisfaction", adminDashboard);
        Assert.Contains("Survey responses", adminDashboard);
    }

    [Fact]
    public async Task TeamQueues_SeparateUnassignedTicketsByTeamAndGeneralQueue()
    {
        var suffix = Guid.NewGuid().ToString("N");
        int teamAId;
        int teamBId;
        int categoryAId;
        int categoryBId;
        int categoryGeneralId;
        string teamAName = "Network Team " + suffix;

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var teamService = scope.ServiceProvider.GetRequiredService<ITeamService>();
            var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();

            var teamA = await teamService.CreateAsync(teamAName, "Handles network tickets.", isActive: true);
            var teamB = await teamService.CreateAsync("Billing Team " + suffix, "Handles billing tickets.",
                isActive: true);
            Assert.True(teamA.Succeeded, teamA.Error);
            Assert.True(teamB.Succeeded, teamB.Error);
            teamAId = teamA.Value;
            teamBId = teamB.Value;

            var categoryA = await categoryService.CreateAsync("Network Category " + suffix, isActive: true, teamAId);
            var categoryB = await categoryService.CreateAsync("Billing Category " + suffix, isActive: true, teamBId);
            var categoryGeneral =
                await categoryService.CreateAsync("General Category " + suffix, isActive: true, teamId: null);
            Assert.True(categoryA.Succeeded, categoryA.Error);
            Assert.True(categoryB.Succeeded, categoryB.Error);
            Assert.True(categoryGeneral.Succeeded, categoryGeneral.Error);
            categoryAId = categoryA.Value;
            categoryBId = categoryB.Value;
            categoryGeneralId = categoryGeneral.Value;
        }

        var customerEmail = HttpTestExtensions.UniqueEmail("team-customer");
        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Team Customer", customerEmail);
        await customer.LoginAsync(customerEmail, HttpTestExtensions.DefaultPassword);

        var ticketA = await customer.CreateTicketAsync(
            "Team A ticket " + suffix,
            "Routed to the network team queue.",
            categoryAId,
            TicketPriority.High);
        var ticketB = await customer.CreateTicketAsync(
            "Team B ticket " + suffix,
            "Routed to the billing team queue.",
            categoryBId,
            TicketPriority.Medium);
        var ticketGeneral = await customer.CreateTicketAsync(
            "General ticket " + suffix,
            "Routed to the shared general queue.",
            categoryGeneralId,
            TicketPriority.Low);

        var teamAAgentEmail = HttpTestExtensions.UniqueEmail("team-a-agent");
        var teamBAgentEmail = HttpTestExtensions.UniqueEmail("team-b-agent");
        var generalAgentEmail = HttpTestExtensions.UniqueEmail("general-agent");

        using (var probe = _fixture.Factory.CreateHttpClient())
        {
            await probe.RegisterCustomerAsync("Team A Agent", teamAAgentEmail);
            await probe.RegisterCustomerAsync("Team B Agent", teamBAgentEmail);
            await probe.RegisterCustomerAsync("General Agent", generalAgentEmail);
        }

        await _fixture.Factory.SetRoleAndTeamAsync(teamAAgentEmail, AppRoles.Agent, teamAId);
        await _fixture.Factory.SetRoleAndTeamAsync(teamBAgentEmail, AppRoles.Agent, teamBId);
        await _fixture.Factory.SetRoleAndTeamAsync(generalAgentEmail, AppRoles.Agent);

        using var teamAAgent = _fixture.Factory.CreateHttpClient();
        await teamAAgent.LoginAsync(teamAAgentEmail, HttpTestExtensions.DefaultPassword);
        var teamAQueue = await (await teamAAgent.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(teamAQueue.Items, item => item.Id == ticketA);
        Assert.DoesNotContain(teamAQueue.Items, item => item.Id == ticketB);
        Assert.DoesNotContain(teamAQueue.Items, item => item.Id == ticketGeneral);

        using var teamBAgent = _fixture.Factory.CreateHttpClient();
        await teamBAgent.LoginAsync(teamBAgentEmail, HttpTestExtensions.DefaultPassword);
        var teamBQueue = await (await teamBAgent.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(teamBQueue.Items, item => item.Id == ticketB);
        Assert.DoesNotContain(teamBQueue.Items, item => item.Id == ticketA);
        Assert.DoesNotContain(teamBQueue.Items, item => item.Id == ticketGeneral);

        using var generalAgent = _fixture.Factory.CreateHttpClient();
        await generalAgent.LoginAsync(generalAgentEmail, HttpTestExtensions.DefaultPassword);
        var generalQueue = await (await generalAgent.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(generalQueue.Items, item => item.Id == ticketGeneral);
        Assert.DoesNotContain(generalQueue.Items, item => item.Id == ticketA);
        Assert.DoesNotContain(generalQueue.Items, item => item.Id == ticketB);

        // The team is shown on the ticket detail page for staff and customers alike.
        var teamDetails = await (await teamAAgent.GetAsync($"/Tickets/Details/{ticketA}")).Content.ReadAsStringAsync();
        Assert.Contains(teamAName, teamDetails);

        using var admin = _fixture.Factory.CreateHttpClient();
        await admin.LoginAsync(TestAppFactory.AdminEmail, TestAppFactory.AdminPassword);
        var adminQueue = await (await admin.GetAsync("/api/tickets?pageSize=100"))
            .ReadJsonAsync<PagedResult<TicketListItemDto>>();
        Assert.Contains(adminQueue.Items, item => item.Id == ticketA);
        Assert.Contains(adminQueue.Items, item => item.Id == ticketB);
        Assert.Contains(adminQueue.Items, item => item.Id == ticketGeneral);
    }
}
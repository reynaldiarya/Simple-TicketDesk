using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Tests.Integration;

// Verifies attachment validation, authorized download through the controller, and cross-customer 404 hiding.
[Collection(IntegrationCollection.Name)]
public sealed class TicketAttachmentFlowTests
{
    private readonly IntegrationTestFixture _fixture;

    public TicketAttachmentFlowTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Customer_CanUploadAndDownloadOwnAttachment_OtherCustomerGetsNotFound()
    {
        var ownerEmail = HttpTestExtensions.UniqueEmail("owner");
        var otherEmail = HttpTestExtensions.UniqueEmail("other");
        const string fileText = "Attachment content for the integration test.";

        using var owner = _fixture.Factory.CreateHttpClient();
        await owner.RegisterCustomerAsync("Attachment Owner", ownerEmail);
        await owner.LoginAsync(ownerEmail, HttpTestExtensions.DefaultPassword);

        var token = await owner.GetAntiforgeryTokenAsync("/Tickets/Create");
        var ticketId = await PostMultipartTicketAsync(owner, token, "Upload test " + Guid.NewGuid().ToString("N"),
            "note.txt", fileText);

        var details = await (await owner.GetAsync($"/api/tickets/{ticketId}")).ReadJsonAsync<TicketApiDetailsDto>();
        var attachment = Assert.Single(details.Attachments);
        Assert.Equal("note.txt", attachment.FileName);
        Assert.Equal("text/plain", attachment.ContentType);
        Assert.Equal(Encoding.UTF8.GetByteCount(fileText), attachment.SizeBytes);

        var download = await owner.GetAsync($"/Attachments/Download/{attachment.Id}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("text/plain", download.Content.Headers.ContentType?.MediaType);
        Assert.Contains("nosniff", download.Headers.GetValues("X-Content-Type-Options"));
        Assert.Equal(fileText, await download.Content.ReadAsStringAsync());

        // A different customer receives 404 so attachment ids cannot be enumerated across owners.
        using var other = _fixture.Factory.CreateHttpClient();
        await other.RegisterCustomerAsync("Attachment Other", otherEmail);
        await other.LoginAsync(otherEmail, HttpTestExtensions.DefaultPassword);
        var forbiddenDownload = await other.GetAsync($"/Attachments/Download/{attachment.Id}");
        Assert.Equal(HttpStatusCode.NotFound, forbiddenDownload.StatusCode);
    }

    [Fact]
    public async Task CreateTicket_RejectsDisallowedAttachmentType()
    {
        var email = HttpTestExtensions.UniqueEmail("bad-upload");
        using var customer = _fixture.Factory.CreateHttpClient();
        await customer.RegisterCustomerAsync("Bad Upload", email);
        await customer.LoginAsync(email, HttpTestExtensions.DefaultPassword);

        var token = await customer.GetAntiforgeryTokenAsync("/Tickets/Create");
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Bad upload " + Guid.NewGuid().ToString("N")), "Title" },
            { new StringContent("Attempt to upload an executable."), "Description" },
            {
                new StringContent(
                    _fixture.ActiveCategoryId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "CategoryId"
            },
            {
                new StringContent(
                    ((int)SimpleTicketDesk.Domain.Enums.TicketPriority.Medium).ToString(System.Globalization.CultureInfo
                        .InvariantCulture)),
                "Priority"
            },
            { new StringContent(token), "__RequestVerificationToken" }
        };
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("not really an executable"));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "Files", "payload.exe");

        var response = await customer.PostAsync("/Tickets/Create", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("not allowed", html);
    }

    private async Task<int> PostMultipartTicketAsync(
        HttpClient client,
        string antiforgeryToken,
        string title,
        string fileName,
        string fileText)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent("Please review the attached note."), "Description" },
            {
                new StringContent(
                    _fixture.ActiveCategoryId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "CategoryId"
            },
            {
                new StringContent(
                    ((int)SimpleTicketDesk.Domain.Enums.TicketPriority.Medium).ToString(System.Globalization.CultureInfo
                        .InvariantCulture)),
                "Priority"
            },
            { new StringContent(antiforgeryToken), "__RequestVerificationToken" }
        };
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(fileText));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "Files", fileName);

        var response = await client.PostAsync("/Tickets/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var match = Regex.Match(response.Headers.Location?.ToString() ?? string.Empty, @"/Tickets/Details/(\d+)");
        Assert.True(match.Success,
            $"Ticket creation redirected to an unexpected location: {response.Headers.Location}");
        return int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
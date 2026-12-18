namespace SimpleTicketDesk.Web.ViewModels;

// ViewModel halaman error; RequestId membantu mencocokkan error dengan log server.
public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

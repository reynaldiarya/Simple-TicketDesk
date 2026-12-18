namespace SimpleTicketDesk.Web.ViewModels;

// Error page ViewModel; RequestId helps correlate an error event with server logs.
public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

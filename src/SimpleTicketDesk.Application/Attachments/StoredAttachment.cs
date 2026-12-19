namespace SimpleTicketDesk.Application.Attachments;

// Minimal metadata needed by the service to fetch and return an authorized attachment.
public sealed class StoredAttachment
{
    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public string StoredPath { get; init; } = string.Empty;
}

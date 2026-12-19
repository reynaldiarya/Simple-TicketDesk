namespace SimpleTicketDesk.Application.Attachments;

// Transport-neutral upload passed from Web to Application so Application never depends on IFormFile.
public sealed class AttachmentUpload
{
    public string FileName { get; init; } = string.Empty;

    // Browser-provided MIME type; kept for diagnostics only because it can be spoofed.
    public string ContentType { get; init; } = string.Empty;

    public long Length { get; init; }

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

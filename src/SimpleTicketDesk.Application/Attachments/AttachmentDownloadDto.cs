namespace SimpleTicketDesk.Application.Attachments;

// Validated download payload returned to the controller; bytes are read through IFileStorage only after authorization.
public sealed class AttachmentDownloadDto
{
    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

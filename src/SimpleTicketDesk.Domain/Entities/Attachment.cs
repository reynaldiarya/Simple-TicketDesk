namespace SimpleTicketDesk.Domain.Entities;

// File attached to a ticket (CommentId null) or to a comment; StoredPath is relative to the out-of-wwwroot storage root.
public class Attachment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket? Ticket { get; set; }

    // Null for ticket-level attachments; set when the file belongs to a specific comment.
    public int? CommentId { get; set; }

    public TicketComment? Comment { get; set; }

    // Original display name (sanitized) shown in the UI and sent as the download filename.
    public string FileName { get; set; } = string.Empty;

    // Generated server-side path so user-supplied file names never touch the filesystem path.
    public string StoredPath { get; set; } = string.Empty;

    // Canonical MIME type derived from the validated extension/signature, never trusted from the browser.
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime CreatedAt { get; set; }
}

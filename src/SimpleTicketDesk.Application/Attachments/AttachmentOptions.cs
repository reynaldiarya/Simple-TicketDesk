namespace SimpleTicketDesk.Application.Attachments;

// Attachment rules bound from the "Attachments" configuration section so limits/types change without recompiling.
public sealed class AttachmentOptions
{
    public const string SectionName = "Attachments";

    // Defaults: 5 MB per file and a conservative set of common support-desk types.
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;

    public int MaxFilesPerUpload { get; set; } = 5;

    public string[] AllowedExtensions { get; set; } = { ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".txt" };
}

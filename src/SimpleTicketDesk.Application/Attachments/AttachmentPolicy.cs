using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.Attachments;

// Validated, normalized attachment ready to be written to storage.
public sealed class ValidatedAttachment
{
    public string FileName { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

// Application-level file validation: size, extension allowlist, canonical MIME type, and magic-byte checks.
public sealed class AttachmentPolicy
{
    private readonly AttachmentOptions _options;

    public AttachmentPolicy(IOptions<AttachmentOptions> options)
    {
        _options = options.Value;
    }

    public ServiceResult<IReadOnlyList<ValidatedAttachment>> ValidateMany(IReadOnlyList<AttachmentUpload>? uploads)
    {
        if (uploads is null || uploads.Count == 0)
        {
            return ServiceResult<IReadOnlyList<ValidatedAttachment>>.Success(Array.Empty<ValidatedAttachment>());
        }

        if (uploads.Count > _options.MaxFilesPerUpload)
        {
            return ServiceResult<IReadOnlyList<ValidatedAttachment>>.Failure(
                $"A maximum of {_options.MaxFilesPerUpload} files can be attached at once.");
        }

        var normalized = new List<ValidatedAttachment>(uploads.Count);
        foreach (var upload in uploads)
        {
            var result = ValidateOne(upload);
            if (!result.Succeeded || result.Value is null)
            {
                return ServiceResult<IReadOnlyList<ValidatedAttachment>>.Failure(result.Error ??
                    "Attachment is invalid.");
            }

            normalized.Add(result.Value);
        }

        return ServiceResult<IReadOnlyList<ValidatedAttachment>>.Success(normalized);
    }

    private ServiceResult<ValidatedAttachment> ValidateOne(AttachmentUpload upload)
    {
        var originalName = upload.FileName?.Trim() ?? string.Empty;
        if (originalName.Length == 0)
        {
            return ServiceResult<ValidatedAttachment>.Failure("Attachment file name is required.");
        }

        // Strip any path segments supplied by the client so only a display name is stored.
        var safeName = Path.GetFileName(originalName.Replace('\\', '/'));
        if (safeName.Length == 0 || safeName.Length > 255)
        {
            return ServiceResult<ValidatedAttachment>.Failure("Attachment file name must not exceed 255 characters.");
        }

        if (safeName.Any(char.IsControl))
        {
            return ServiceResult<ValidatedAttachment>.Failure("Attachment file name contains invalid characters.");
        }

        if (upload.Length <= 0)
        {
            return ServiceResult<ValidatedAttachment>.Failure($"Attachment '{safeName}' is empty.");
        }

        if (upload.Length > _options.MaxFileSizeBytes)
        {
            return ServiceResult<ValidatedAttachment>.Failure(
                $"Attachment '{safeName}' exceeds the {FormatLimit(_options.MaxFileSizeBytes)} limit.");
        }

        // Content length must match the declared length and stay within the same limit.
        if (upload.Content.LongLength != upload.Length || upload.Content.LongLength > _options.MaxFileSizeBytes)
        {
            return ServiceResult<ValidatedAttachment>.Failure($"Attachment '{safeName}' could not be read correctly.");
        }

        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        var allowedExtensions = _options.AllowedExtensions
            .Select(NormalizeExtension)
            .Where(value => value.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (extension.Length == 0 || !allowedExtensions.Contains(extension))
        {
            var allowedText = string.Join(", ",
                allowedExtensions.OrderBy(value => value, StringComparer.OrdinalIgnoreCase));
            return ServiceResult<ValidatedAttachment>.Failure(
                $"File type '{extension}' is not allowed for '{safeName}'. Allowed types: {allowedText}.");
        }

        // Derive the stored MIME type from the validated extension; never trust the browser-provided Content-Type.
        var contentType = CanonicalContentType(extension);
        if (contentType is null)
        {
            return ServiceResult<ValidatedAttachment>.Failure(
                $"File type '{extension}' is not supported by the attachment validator.");
        }

        if (!HasValidSignature(extension, upload.Content))
        {
            return ServiceResult<ValidatedAttachment>.Failure(
                $"The content of '{safeName}' does not match its {extension} extension.");
        }

        return ServiceResult<ValidatedAttachment>.Success(new ValidatedAttachment
        {
            FileName = safeName,
            Extension = extension,
            ContentType = contentType,
            Content = upload.Content
        });
    }

    private static string NormalizeExtension(string? extension)
    {
        var trimmed = extension?.Trim().ToLowerInvariant() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        return trimmed.StartsWith('.') ? trimmed : "." + trimmed;
    }

    private static string FormatLimit(long bytes)
    {
        const double megabyte = 1024d * 1024d;
        return bytes >= megabyte
            ? $"{bytes / megabyte:0.##} MB"
            : $"{bytes / 1024d:0.##} KB";
    }

    private static string? CanonicalContentType(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".txt" => "text/plain",
        _ => null
    };

    // Magic-byte checks stop a renamed executable/script from being uploaded as an allowed type.
    private static bool HasValidSignature(string extension, byte[] content)
    {
        return extension switch
        {
            ".pdf" => StartsWith(content, "%PDF-"u8),
            ".png" => StartsWith(content, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => StartsWith(content, new byte[] { 0xFF, 0xD8, 0xFF }),
            ".gif" => StartsWith(content, "GIF87a"u8) || StartsWith(content, "GIF89a"u8),
            ".txt" => IsPlainText(content),
            _ => false
        };
    }

    private static bool StartsWith(byte[] content, ReadOnlySpan<byte> signature)
    {
        return content.AsSpan().StartsWith(signature);
    }

    private static bool IsPlainText(byte[] content)
    {
        foreach (var value in content)
        {
            if (value == 0)
            {
                return false;
            }

            // Allow tab, line feed, carriage return, and printable characters only.
            if (value < 0x20 && value != 0x09 && value != 0x0A && value != 0x0D)
            {
                return false;
            }
        }

        return true;
    }
}
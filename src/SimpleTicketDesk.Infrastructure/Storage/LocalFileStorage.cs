using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Attachments;

namespace SimpleTicketDesk.Infrastructure.Storage;

// Storage settings bound from the "Storage" configuration section; paths are resolved relative to the Web content root.
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string AttachmentsPath { get; set; } = "App_Data/attachments";
}

// Stores attachment bytes on local disk outside wwwroot; downloads always pass through an authorized controller action.
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IWebHostEnvironment environment, IOptions<StorageOptions> options)
    {
        var configuredPath = string.IsNullOrWhiteSpace(options.Value.AttachmentsPath)
            ? "App_Data/attachments"
            : options.Value.AttachmentsPath;

        var rootPath = Path.GetFullPath(
            Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(environment.ContentRootPath, configuredPath));

        // PRD risk mitigation: attachment files must never be served directly by the static file middleware.
        if (!string.IsNullOrWhiteSpace(environment.WebRootPath))
        {
            var webRootPath = Path.GetFullPath(environment.WebRootPath);
            if (rootPath.Equals(webRootPath, StringComparison.OrdinalIgnoreCase)
                || rootPath.StartsWith(webRootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Attachment storage must be configured outside wwwroot.");
            }
        }

        Directory.CreateDirectory(rootPath);
        _rootPath = rootPath;
    }

    public async Task<string> SaveAsync(string extension, byte[] content, CancellationToken cancellationToken = default)
    {
        // Generated names prevent path traversal and collisions; the original name stays in the database.
        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(_rootPath, storedFileName);

        try
        {
            await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
        }
        catch
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            throw;
        }

        return storedFileName;
    }

    public async Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(storedPath);
        return File.Exists(fullPath)
            ? await File.ReadAllBytesAsync(fullPath, cancellationToken)
            : null;
    }

    public Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(storedPath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(string storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
        {
            throw new InvalidOperationException("Stored attachment path is empty.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, storedPath));
        var rootWithSeparator = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Attachment path escapes the configured storage root.");
        }

        return fullPath;
    }
}

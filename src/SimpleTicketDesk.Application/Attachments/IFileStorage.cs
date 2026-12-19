namespace SimpleTicketDesk.Application.Attachments;

// Storage abstraction for attachment bytes; Infrastructure implements it on local disk outside wwwroot (Laravel's Storage disk equivalent).
public interface IFileStorage
{
    // Returns a generated relative stored path under the configured storage root.
    Task<string> SaveAsync(string extension, byte[] content, CancellationToken cancellationToken = default);

    Task<byte[]?> ReadAsync(string storedPath, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storedPath, CancellationToken cancellationToken = default);
}

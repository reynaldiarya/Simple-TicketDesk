using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for attachment metadata; download queries join against the visible ticket scope.
public sealed class AttachmentRepository : ITicketAttachmentRepository
{
    private readonly AppDbContext _dbContext;

    public AttachmentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AttachmentDto>> GetByTicketAsync(
        int ticketId,
        bool includeInternal,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Attachments
            .AsNoTracking()
            .Where(attachment => attachment.TicketId == ticketId);

        // Attachments on internal notes must never be listed to customers.
        if (!includeInternal)
        {
            query = query.Where(attachment =>
                attachment.CommentId == null ||
                !attachment.Comment!.IsInternal);
        }

        return await query
            .OrderBy(attachment => attachment.CreatedAt)
            .ThenBy(attachment => attachment.Id)
            .Select(attachment => new AttachmentDto
            {
                Id = attachment.Id,
                CommentId = attachment.CommentId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                SizeBytes = attachment.SizeBytes,
                CreatedAt = attachment.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<StoredAttachment?> GetForDownloadAsync(
        int attachmentId,
        TicketVisibility visibility,
        bool includeInternal,
        CancellationToken cancellationToken)
    {
        // Joining against the visible-ticket query enforces ownership, queue scope, soft delete, and internal-note rules in SQL.
        var query = _dbContext.Attachments
            .AsNoTracking()
            .Join(
                _dbContext.Tickets.ApplyVisibility(visibility),
                attachment => attachment.TicketId,
                ticket => ticket.Id,
                (attachment, _) => attachment)
            .Where(attachment => attachment.Id == attachmentId);

        if (!includeInternal)
        {
            query = query.Where(attachment =>
                attachment.CommentId == null ||
                !attachment.Comment!.IsInternal);
        }

        return await query
            .Select(attachment => new StoredAttachment
            {
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                StoredPath = attachment.StoredPath
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task AddAsync(Attachment attachment, CancellationToken cancellationToken)
    {
        _dbContext.Attachments.Add(attachment);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}

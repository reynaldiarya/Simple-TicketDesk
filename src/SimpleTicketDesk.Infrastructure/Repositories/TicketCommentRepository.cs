using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for ticket comments: chronological read projection plus insert for new replies/notes.
public sealed class TicketCommentRepository : ITicketCommentRepository
{
    private readonly AppDbContext _dbContext;

    public TicketCommentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TicketCommentDto>> GetByTicketAsync(
        int ticketId,
        bool includeInternal,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.TicketComments
            .AsNoTracking()
            .Where(comment => comment.TicketId == ticketId);

        // Internal-note filtering happens in SQL so hidden notes never leave the database for customers.
        if (!includeInternal)
        {
            query = query.Where(comment => !comment.IsInternal);
        }

        return await query
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Select(comment => new TicketCommentDto
            {
                Id = comment.Id,
                AuthorName = _dbContext.Users
                    .Where(user => user.Id == comment.AuthorUserId)
                    .Select(user => user.FullName)
                    .FirstOrDefault() ?? "Unknown",
                Body = comment.Body,
                IsInternal = comment.IsInternal,
                CreatedAt = comment.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(TicketComment comment, CancellationToken cancellationToken)
    {
        _dbContext.TicketComments.Add(comment);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}

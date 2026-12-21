using Microsoft.Extensions.Logging;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.CannedResponses;
using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Application.Users.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets;

// Ticket business rules: validation, ownership visibility, state machine, assignment, comments, attachments, and soft delete.
public sealed class TicketService : ITicketService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;
    private const int MaxCommentLength = 4000;

    private readonly ITicketRepository _ticketRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITicketCommentRepository _commentRepository;
    private readonly ITicketAttachmentRepository _attachmentRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUserAdminService _userAdminService;
    private readonly AttachmentPolicy _attachmentPolicy;
    private readonly IFileStorage _fileStorage;
    private readonly ISlaPolicyRepository _slaPolicyRepository;
    private readonly ITicketNotificationService _notificationService;
    private readonly ITicketRealtimeNotifier _realtimeNotifier;
    private readonly ICannedResponseRepository _cannedResponseRepository;
    private readonly ISatisfactionSurveyService _surveyService;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TicketService> _logger;

    public TicketService(
        ITicketRepository ticketRepository,
        ICategoryRepository categoryRepository,
        ITicketCommentRepository commentRepository,
        ITicketAttachmentRepository attachmentRepository,
        IAuditLogRepository auditLogRepository,
        IUserAdminService userAdminService,
        AttachmentPolicy attachmentPolicy,
        IFileStorage fileStorage,
        ISlaPolicyRepository slaPolicyRepository,
        ITicketNotificationService notificationService,
        ITicketRealtimeNotifier realtimeNotifier,
        ICannedResponseRepository cannedResponseRepository,
        ISatisfactionSurveyService surveyService,
        ICurrentUser currentUser,
        ILogger<TicketService> logger)
    {
        _ticketRepository = ticketRepository;
        _categoryRepository = categoryRepository;
        _commentRepository = commentRepository;
        _attachmentRepository = attachmentRepository;
        _auditLogRepository = auditLogRepository;
        _userAdminService = userAdminService;
        _attachmentPolicy = attachmentPolicy;
        _fileStorage = fileStorage;
        _slaPolicyRepository = slaPolicyRepository;
        _notificationService = notificationService;
        _realtimeNotifier = realtimeNotifier;
        _cannedResponseRepository = cannedResponseRepository;
        _surveyService = surveyService;
        _currentUser = currentUser;
        _logger = logger;
    }

    public Task<PagedResult<TicketListItemDto>> GetPagedAsync(
        TicketFilter filter,
        CancellationToken cancellationToken = default)
    {
        // Normalize in the service so the repository receives safe paging bounds regardless of the caller.
        var normalized = new TicketFilter
        {
            Search = filter.Search?.Trim(),
            Page = filter.Page < 1 ? 1 : filter.Page,
            PageSize = filter.PageSize is < 1 or > MaxPageSize
                ? DefaultPageSize
                : filter.PageSize
        };

        var visibility = GetVisibility();
        if (visibility is null)
        {
            // Controllers require authentication, but the service still fails closed if called without an identity.
            return Task.FromResult(new PagedResult<TicketListItemDto>
            {
                Page = 1,
                PageSize = normalized.PageSize,
                TotalCount = 0
            });
        }

        return _ticketRepository.GetPagedAsync(normalized, visibility, cancellationToken);
    }

    public async Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var visibility = GetVisibility();
        if (visibility is null)
        {
            return null;
        }

        var ticket = await _ticketRepository.GetDetailsAsync(id, visibility, cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        var isAdmin = _currentUser.IsInRole(AppRoles.Admin);
        var isAgent = _currentUser.IsInRole(AppRoles.Agent);
        var isStaff = isAdmin || isAgent;
        var userId = _currentUser.UserId;

        // Internal notes and their attachments are only ever queried for staff; customers never receive them.
        var comments = await _commentRepository.GetByTicketAsync(id, includeInternal: isStaff, cancellationToken);
        var attachments = await _attachmentRepository.GetByTicketAsync(id, includeInternal: isStaff, cancellationToken);
        IReadOnlyList<AuditLogDto> auditLogs = isStaff
            ? await _auditLogRepository.GetByTicketAsync(id, cancellationToken)
            : Array.Empty<AuditLogDto>();

        var attachmentsByComment = attachments
            .Where(attachment => attachment.CommentId.HasValue)
            .GroupBy(attachment => attachment.CommentId!.Value)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<AttachmentDto>)group.ToList());

        var commentsWithAttachments = comments
            .Select(comment => new TicketCommentDto
            {
                Id = comment.Id,
                AuthorName = comment.AuthorName,
                Body = comment.Body,
                IsInternal = comment.IsInternal,
                CreatedAt = comment.CreatedAt,
                Attachments = attachmentsByComment.TryGetValue(comment.Id, out var files)
                    ? files
                    : Array.Empty<AttachmentDto>()
            })
            .ToList();

        var ticketAttachments = attachments.Where(attachment => !attachment.CommentId.HasValue).ToList();

        // Allowed status transitions depend on role and, for agents, on being the assigned agent.
        var allowedNext = new List<TicketStatus>();
        var actor = GetActor();
        if (actor is not null)
        {
            allowedNext = TicketStatusMachine.GetNextStatuses(ticket.Status, actor.Value).ToList();
            if (actor == TicketTransitionActor.Staff && !isAdmin && ticket.AssignedAgentId != userId)
            {
                allowedNext.Clear();
            }
        }

        var isAssignedToCurrentUser = ticket.AssignedAgentId is not null && ticket.AssignedAgentId == userId;
        var canAssign = isAdmin && ticket.Status != TicketStatus.Closed;
        var assignableAgents = canAssign
            ? await _userAdminService.GetAgentsAsync(cancellationToken)
            : Array.Empty<UserDto>();

        // Staff receive active reply templates only while the ticket can still be commented on.
        var canComment = ticket.Status != TicketStatus.Closed;
        var cannedResponses = isStaff && canComment
            ? await _cannedResponseRepository.GetAllAsync(includeInactive: false, cancellationToken)
            : Array.Empty<CannedResponseDto>();

        // Survey visibility follows the ticket: creator and staff see submitted feedback; only the creator can submit it.
        var survey = await _surveyService.GetForTicketAsync(ticket.Id, cancellationToken);
        var canSubmitSurvey = _currentUser.IsInRole(AppRoles.Customer)
                              && !isStaff
                              && !string.IsNullOrEmpty(ticket.CreatedByUserId)
                              && ticket.CreatedByUserId == userId
                              && ticket.Status == TicketStatus.Closed
                              && survey is null;

        return new TicketDetailsDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.CategoryName,
            CreatedByName = ticket.CreatedByName,
            CreatedByUserId = ticket.CreatedByUserId,
            TeamId = ticket.TeamId,
            TeamName = ticket.TeamName,
            Priority = ticket.Priority,
            Status = ticket.Status,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            FirstResponseDueAt = ticket.FirstResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            FirstRespondedAt = ticket.FirstRespondedAt,
            ResolvedAt = ticket.ResolvedAt,
            IsSlaBreached = ticket.IsSlaBreached,
            SlaBreachedAt = ticket.SlaBreachedAt,
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = ticket.AssignedAgentName,
            Attachments = ticketAttachments,
            Comments = commentsWithAttachments,
            AuditLogs = auditLogs,
            AllowedNextStatuses = allowedNext,
            CanTakeTicket = isAgent && !isAdmin && ticket.AssignedAgentId is null &&
                            ticket.Status != TicketStatus.Closed,
            CanAssign = canAssign,
            CanComment = canComment,
            CanAddInternalNote = isStaff && ticket.Status != TicketStatus.Closed,
            IsAssignedToCurrentUser = isAssignedToCurrentUser,
            IsStaff = isStaff,
            AssignableAgents = assignableAgents,
            CannedResponses = cannedResponses,
            Survey = survey,
            CanSubmitSurvey = canSubmitSurvey
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var visibility = GetVisibility();
        if (visibility is null || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return ServiceResult<int>.Failure("You must be signed in to create a ticket.");
        }

        // Defense in depth: the controller also uses the CustomerOnly policy, but the business rule stays in the service.
        if (!_currentUser.IsInRole(AppRoles.Customer))
        {
            return ServiceResult<int>.Failure("Only customers can create tickets.");
        }

        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult<int>.Failure(validationError);
        }

        var attachmentResult = _attachmentPolicy.ValidateMany(request.Attachments);
        if (!attachmentResult.Succeeded || attachmentResult.Value is null)
        {
            return ServiceResult<int>.Failure(attachmentResult.Error ?? "One or more attachments are invalid.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult<int>.Failure("The selected category was not found.");
        }

        if (!category.IsActive)
        {
            return ServiceResult<int>.Failure("An inactive category cannot be used for a new ticket.");
        }

        var now = DateTime.UtcNow;
        var slaHours = await GetSlaHoursAsync(request.Priority, cancellationToken);
        var ticket = new Ticket
        {
            // Unique temporary placeholder: TicketNumber is required and unique, so an empty string cannot be inserted first.
            TicketNumber = $"TMP-{Guid.NewGuid():N}"[..20],
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = category.Id,
            // Snapshot the category's team so later category edits do not move existing tickets between queues.
            TeamId = category.TeamId,
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CreatedByUserId = _currentUser.UserId,
            CreatedAt = now,
            UpdatedAt = now,
            FirstResponseDueAt = now.AddHours(slaHours.FirstResponseHours),
            ResolutionDueAt = now.AddHours(slaHours.ResolutionHours)
        };

        var savedPaths = new List<string>();
        try
        {
            for (var index = 0; index < attachmentResult.Value.Count; index++)
            {
                var validated = attachmentResult.Value[index];
                var storedPath =
                    await _fileStorage.SaveAsync(validated.Extension, validated.Content, cancellationToken);
                savedPaths.Add(storedPath);

                ticket.Attachments.Add(new Attachment
                {
                    Ticket = ticket,
                    FileName = validated.FileName,
                    StoredPath = storedPath,
                    ContentType = validated.ContentType,
                    SizeBytes = validated.Content.LongLength,
                    CreatedAt = now
                });
            }

            await _ticketRepository.AddAsync(ticket, cancellationToken);
            await _ticketRepository.SaveChangesAsync(cancellationToken);

            // The ticket number uses the database id for uniqueness; a second save is needed after the provider generates the id.
            ticket.TicketNumber = $"TKT-{ticket.Id:D6}";
            await _ticketRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Best-effort cleanup so failed database writes do not leave orphaned files on disk.
            await DeleteStoredFilesAsync(savedPaths);
            throw;
        }

        // The ticket is committed; notification failures are logged but never turn a successful creation into an error page.
        await TryNotifyAsync("ticket created",
            () => _notificationService.NotifyTicketCreatedAsync(ticket, cancellationToken));

        // Realtime alert to staff working the queue; body text stays out of the payload.
        await TryNotifyAsync(
            "realtime ticket created",
            () => _realtimeNotifier.NotifyStaffAsync(
                new TicketRealtimeNotification(
                    TicketRealtimeNotification.TicketCreated,
                    ticket.Id,
                    ticket.TicketNumber,
                    ticket.Title,
                    $"New ticket {ticket.TicketNumber}: {ticket.Title}",
                    now),
                ticket.TeamId,
                cancellationToken));

        return ServiceResult<int>.Success(ticket.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        UpdateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to update a ticket.");
        }

        var validationError = ValidateFields(request.Title, request.Description, request.Priority);
        if (validationError is not null)
        {
            return ServiceResult.Failure(validationError);
        }

        // Visibility filtering also enforces ownership: customers cannot update tickets hidden from them.
        var ticket = await _ticketRepository.GetByIdAsync(request.Id, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure("The selected category was not found.");
        }

        // An inactive category may be kept during edit, but it cannot be chosen as a new category.
        if (!category.IsActive && ticket.CategoryId != category.Id)
        {
            return ServiceResult.Failure("An inactive category cannot be selected for a ticket.");
        }

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.CategoryId = category.Id;
        // Moving a ticket to another category also moves it to that category's team queue.
        ticket.TeamId = category.TeamId;

        var now = DateTime.UtcNow;
        var previousPriority = ticket.Priority;
        if (previousPriority != request.Priority)
        {
            ticket.Priority = request.Priority;

            // Priority changes move deadlines only while the ticket is still within SLA; a breached ticket keeps its history.
            if (!ticket.IsSlaBreached)
            {
                var slaHours = await GetSlaHoursAsync(ticket.Priority, cancellationToken);
                ticket.FirstResponseDueAt = ticket.CreatedAt.AddHours(slaHours.FirstResponseHours);
                ticket.ResolutionDueAt = ticket.CreatedAt.AddHours(slaHours.ResolutionHours);
            }

            // Record the priority change together with the ticket row in the same SaveChanges transaction.
            _auditLogRepository.Add(new AuditLog
            {
                TicketId = ticket.Id,
                ActorUserId = _currentUser.UserId,
                Action = AuditAction.PriorityChanged,
                OldValue = previousPriority.ToString(),
                NewValue = request.Priority.ToString(),
                CreatedAt = now
            });
        }

        ticket.UpdatedAt = now;

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        await TryNotifyAsync(
            "realtime ticket taken",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: false, cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to delete a ticket.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(id, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        // Deleting a ticket is a soft delete, not a physical DELETE.
        ticket.IsDeleted = true;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        await TryNotifyAsync(
            "realtime ticket taken",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: false, cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ChangeStatusAsync(
        ChangeTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TicketId <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (!Enum.IsDefined(request.NewStatus))
        {
            return ServiceResult.Failure("The selected status is invalid.");
        }

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to change a ticket status.");
        }

        var actor = GetActor();
        if (actor is null)
        {
            return ServiceResult.Failure("You do not have permission to change ticket statuses.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult.Failure(
                "Closed tickets cannot be changed. Create a new ticket if you need further help.");
        }

        if (ticket.Status == request.NewStatus)
        {
            return ServiceResult.Failure(
                $"The ticket is already {TicketStatusMachine.GetDisplayName(request.NewStatus)}.");
        }

        // Agents must take (or be assigned) a ticket before driving its workflow; Admins can manage any ticket.
        if (actor == TicketTransitionActor.Staff
            && !_currentUser.IsInRole(AppRoles.Admin)
            && ticket.AssignedAgentId != _currentUser.UserId)
        {
            return ServiceResult.Failure("Take this ticket before changing its status.");
        }

        if (!TicketStatusMachine.CanTransition(ticket.Status, request.NewStatus, actor.Value))
        {
            return ServiceResult.Failure(
                $"Status cannot change from {TicketStatusMachine.GetDisplayName(ticket.Status)} to " +
                $"{TicketStatusMachine.GetDisplayName(request.NewStatus)} for your role.");
        }

        var previousStatus = ticket.Status;
        var now = DateTime.UtcNow;
        ticket.Status = request.NewStatus;
        ticket.UpdatedAt = now;

        if (request.NewStatus == TicketStatus.Resolved)
        {
            ticket.ResolvedAt = now;
        }
        else if (previousStatus == TicketStatus.Resolved && request.NewStatus == TicketStatus.InProgress)
        {
            // Reopening restarts the resolution cycle, so the old resolution timestamp no longer applies.
            ticket.ResolvedAt = null;
        }

        // First staff engagement (status move or public reply) stops the first-response SLA clock.
        if (actor == TicketTransitionActor.Staff && ticket.FirstRespondedAt is null)
        {
            ticket.FirstRespondedAt = now;
        }

        // Manual and customer-driven transitions both record the acting user and readable old/new status.
        _auditLogRepository.Add(new AuditLog
        {
            TicketId = ticket.Id,
            ActorUserId = _currentUser.UserId,
            Action = AuditAction.StatusChanged,
            OldValue = TicketStatusMachine.GetDisplayName(previousStatus),
            NewValue = TicketStatusMachine.GetDisplayName(request.NewStatus),
            CreatedAt = now
        });

        await _ticketRepository.SaveChangesAsync(cancellationToken);
        await TryNotifyAsync(
            "status changed",
            () => _notificationService.NotifyStatusChangedAsync(
                ticket,
                previousStatus,
                request.NewStatus,
                _currentUser.UserId,
                cancellationToken));

        // Customers watching their ticket are told when staff move it; the staff feed hears about customer actions instead.
        var statusNotification = new TicketRealtimeNotification(
            TicketRealtimeNotification.TicketStatusChanged,
            ticket.Id,
            ticket.TicketNumber,
            ticket.Title,
            $"{ticket.TicketNumber} moved to {TicketStatusMachine.GetDisplayName(request.NewStatus)} by {GetCurrentUserDisplayName()}.",
            now);
        if (actor == TicketTransitionActor.Customer)
        {
            await TryNotifyAsync(
                "realtime status changed",
                () => _realtimeNotifier.NotifyStaffAsync(statusNotification, ticket.TeamId, cancellationToken));
        }
        else
        {
            await TryNotifyUsersAsync("realtime status changed", new[] { ticket.CreatedByUserId }, statusNotification,
                cancellationToken);
        }

        await TryNotifyAsync(
            "realtime ticket status updated",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: false, cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> TakeAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var visibility = GetVisibility();
        if (visibility is null || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return ServiceResult.Failure("You must be signed in to take a ticket.");
        }

        var isAdmin = _currentUser.IsInRole(AppRoles.Admin);
        var isAgent = _currentUser.IsInRole(AppRoles.Agent);
        if (!isAgent || isAdmin)
        {
            return ServiceResult.Failure("Only agents can take tickets.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(ticketId, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult.Failure("Closed tickets cannot be assigned.");
        }

        if (ticket.AssignedAgentId == _currentUser.UserId)
        {
            return ServiceResult.Failure("You have already taken this ticket.");
        }

        // Single responsible agent rule: an agent can only take an unassigned ticket.
        if (ticket.AssignedAgentId is not null)
        {
            return ServiceResult.Failure("This ticket is already assigned to another agent.");
        }

        ticket.AssignedAgentId = _currentUser.UserId;
        var now = DateTime.UtcNow;
        ticket.UpdatedAt = now;

        // Taking a ticket is an assignment change; the history entry commits in the same SaveChanges call.
        _auditLogRepository.Add(new AuditLog
        {
            TicketId = ticket.Id,
            ActorUserId = _currentUser.UserId,
            Action = AuditAction.AssignmentChanged,
            OldValue = "Unassigned",
            NewValue = GetCurrentUserDisplayName(),
            CreatedAt = now
        });

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        await TryNotifyAsync(
            "realtime ticket taken",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: false, cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> AssignAgentAsync(
        int ticketId,
        string agentUserId,
        CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return ServiceResult.Failure("You must be signed in to assign a ticket.");
        }

        if (!_currentUser.IsInRole(AppRoles.Admin))
        {
            return ServiceResult.Failure("Only admins can assign tickets to agents.");
        }

        if (string.IsNullOrWhiteSpace(agentUserId))
        {
            return ServiceResult.Failure("Select an agent to assign this ticket to.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(ticketId, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult.Failure("Closed tickets cannot be assigned.");
        }

        var trimmedAgentId = agentUserId.Trim();
        var agent = await _userAdminService.GetByIdAsync(trimmedAgentId, cancellationToken);
        if (agent is null)
        {
            return ServiceResult.Failure("The selected agent was not found.");
        }

        if (agent.Role != AppRoles.Agent)
        {
            return ServiceResult.Failure("Tickets can only be assigned to users with the Agent role.");
        }

        if (ticket.AssignedAgentId == trimmedAgentId)
        {
            return ServiceResult.Failure("This ticket is already assigned to that agent.");
        }

        // Snapshot the previous agent's display name before overwriting the foreign key.
        var previousAgentName = "Unassigned";
        if (!string.IsNullOrWhiteSpace(ticket.AssignedAgentId))
        {
            var previousAgent = await _userAdminService.GetByIdAsync(ticket.AssignedAgentId, cancellationToken);
            previousAgentName = previousAgent is null
                ? ticket.AssignedAgentId
                : string.IsNullOrWhiteSpace(previousAgent.FullName)
                    ? previousAgent.Email
                    : previousAgent.FullName;
        }

        var newAgentName = string.IsNullOrWhiteSpace(agent.FullName) ? agent.Email : agent.FullName;
        var now = DateTime.UtcNow;

        ticket.AssignedAgentId = trimmedAgentId;
        ticket.UpdatedAt = now;

        _auditLogRepository.Add(new AuditLog
        {
            TicketId = ticket.Id,
            ActorUserId = _currentUser.UserId,
            Action = AuditAction.AssignmentChanged,
            OldValue = previousAgentName,
            NewValue = newAgentName,
            CreatedAt = now
        });

        await _ticketRepository.SaveChangesAsync(cancellationToken);

        // Tell the newly assigned agent right away when someone else assigned the ticket.
        await TryNotifyUsersAsync(
            "realtime ticket assigned",
            new[] { trimmedAgentId },
            new TicketRealtimeNotification(
                TicketRealtimeNotification.TicketAssigned,
                ticket.Id,
                ticket.TicketNumber,
                ticket.Title,
                $"You were assigned ticket {ticket.TicketNumber}: {ticket.Title}",
                now),
            cancellationToken);

        await TryNotifyAsync(
            "realtime ticket assigned updated",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: false, cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> AddCommentAsync(
        AddCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TicketId <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        var visibility = GetVisibility();
        if (visibility is null || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return ServiceResult.Failure("You must be signed in to post a comment.");
        }

        var isStaff = _currentUser.IsInRole(AppRoles.Admin) || _currentUser.IsInRole(AppRoles.Agent);
        var isCustomer = !isStaff && _currentUser.IsInRole(AppRoles.Customer);
        if (!isStaff && !isCustomer)
        {
            return ServiceResult.Failure("You do not have permission to post comments.");
        }

        var body = request.Body?.Trim() ?? string.Empty;
        if (body.Length == 0)
        {
            return ServiceResult.Failure("Comment is required.");
        }

        if (body.Length > MaxCommentLength)
        {
            return ServiceResult.Failure($"Comment must not exceed {MaxCommentLength} characters.");
        }

        if (request.IsInternal && !isStaff)
        {
            return ServiceResult.Failure("Only agents and admins can add internal notes.");
        }

        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId, visibility, cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        // Closed tickets are final and cannot receive replies or internal notes.
        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult.Failure("Closed tickets cannot be replied to. Create a new ticket instead.");
        }

        var attachmentResult = _attachmentPolicy.ValidateMany(request.Attachments);
        if (!attachmentResult.Succeeded || attachmentResult.Value is null)
        {
            return ServiceResult.Failure(attachmentResult.Error ?? "One or more attachments are invalid.");
        }

        var now = DateTime.UtcNow;
        var previousStatus = ticket.Status;
        var statusChangedByReply = false;
        var comment = new TicketComment
        {
            TicketId = ticket.Id,
            AuthorUserId = _currentUser.UserId,
            Body = body,
            IsInternal = request.IsInternal,
            CreatedAt = now
        };

        var savedPaths = new List<string>();
        try
        {
            for (var index = 0; index < attachmentResult.Value.Count; index++)
            {
                var validated = attachmentResult.Value[index];
                var storedPath =
                    await _fileStorage.SaveAsync(validated.Extension, validated.Content, cancellationToken);
                savedPaths.Add(storedPath);

                comment.Attachments.Add(new Attachment
                {
                    Comment = comment,
                    TicketId = ticket.Id,
                    FileName = validated.FileName,
                    StoredPath = storedPath,
                    ContentType = validated.ContentType,
                    SizeBytes = validated.Content.LongLength,
                    CreatedAt = now
                });
            }

            // A customer's public reply on Waiting for Customer automatically returns it to In Progress.
            if (!request.IsInternal
                && isCustomer
                && ticket.Status == TicketStatus.WaitingForCustomer
                && TicketStatusMachine.CanTransition(ticket.Status, TicketStatus.InProgress,
                    TicketTransitionActor.System))
            {
                ticket.Status = TicketStatus.InProgress;
                statusChangedByReply = true;
            }

            ticket.UpdatedAt = now;

            if (!request.IsInternal && isStaff && ticket.FirstRespondedAt is null)
            {
                ticket.FirstRespondedAt = now;
            }

            // A customer reply that wakes a Waiting for Customer ticket is a system status transition attributed to that customer.
            if (statusChangedByReply)
            {
                _auditLogRepository.Add(new AuditLog
                {
                    TicketId = ticket.Id,
                    ActorUserId = _currentUser.UserId,
                    Action = AuditAction.StatusChanged,
                    OldValue = TicketStatusMachine.GetDisplayName(previousStatus),
                    NewValue = TicketStatusMachine.GetDisplayName(ticket.Status),
                    CreatedAt = now
                });
            }

            await _commentRepository.AddAsync(comment, cancellationToken);
            await _commentRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DeleteStoredFilesAsync(savedPaths);
            throw;
        }

        if (!request.IsInternal)
        {
            if (statusChangedByReply)
            {
                await TryNotifyAsync(
                    "status changed",
                    () => _notificationService.NotifyStatusChangedAsync(
                        ticket,
                        previousStatus,
                        ticket.Status,
                        _currentUser.UserId,
                        cancellationToken));
            }

            await TryNotifyAsync(
                "comment added",
                () => _notificationService.NotifyCommentAddedAsync(ticket, comment, isStaff, cancellationToken));

            // Realtime alert without the comment body: staff replies reach the creator, customer replies reach the assigned agent or queue.
            var commentNotification = new TicketRealtimeNotification(
                TicketRealtimeNotification.TicketCommentAdded,
                ticket.Id,
                ticket.TicketNumber,
                ticket.Title,
                isStaff
                    ? $"Staff replied to {ticket.TicketNumber}: {ticket.Title}"
                    : $"Customer replied to {ticket.TicketNumber}: {ticket.Title}",
                now);
            if (isStaff)
            {
                await TryNotifyUsersAsync("realtime comment added", new[] { ticket.CreatedByUserId },
                    commentNotification, cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(ticket.AssignedAgentId))
            {
                await TryNotifyUsersAsync("realtime comment added", new[] { ticket.AssignedAgentId },
                    commentNotification, cancellationToken);
            }
            else
            {
                await TryNotifyAsync(
                    "realtime comment added",
                    () => _realtimeNotifier.NotifyStaffAsync(commentNotification, ticket.TeamId, cancellationToken));
            }
        }

        // Notify viewers currently open on this ticket page; internal notes stay strictly in the staff room.
        await TryNotifyAsync(
            "realtime ticket conversation",
            () => _realtimeNotifier.NotifyTicketUpdatedAsync(ticket.Id, staffOnly: request.IsInternal,
                cancellationToken));

        return ServiceResult.Success();
    }

    public async Task<AttachmentDownloadDto?> GetAttachmentAsync(
        int attachmentId,
        CancellationToken cancellationToken = default)
    {
        if (attachmentId <= 0)
        {
            return null;
        }

        var visibility = GetVisibility();
        if (visibility is null)
        {
            return null;
        }

        var includeInternal = _currentUser.IsInRole(AppRoles.Admin) || _currentUser.IsInRole(AppRoles.Agent);
        var stored = await _attachmentRepository.GetForDownloadAsync(
            attachmentId,
            visibility,
            includeInternal,
            cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var content = await _fileStorage.ReadAsync(stored.StoredPath, cancellationToken);
        if (content is null)
        {
            return null;
        }

        return new AttachmentDownloadDto
        {
            FileName = stored.FileName,
            ContentType = stored.ContentType,
            Content = content
        };
    }

    // Maps the signed-in user to a row-level visibility scope: Admin sees all, Agent sees their team/general queue plus own assignments, Customer sees own tickets only.
    private TicketVisibility? GetVisibility()
    {
        if (!_currentUser.IsAuthenticated || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return null;
        }

        if (_currentUser.IsInRole(AppRoles.Admin))
        {
            return TicketVisibility.All;
        }

        if (_currentUser.IsInRole(AppRoles.Agent))
        {
            // The team claim is written at sign-in; agents with a team work a scoped queue, others work the general queue.
            return TicketVisibility.ForAgent(_currentUser.UserId, _currentUser.TeamId);
        }

        return TicketVisibility.OwnedBy(_currentUser.UserId);
    }

    private TicketTransitionActor? GetActor()
    {
        if (!_currentUser.IsAuthenticated)
        {
            return null;
        }

        // Admin takes precedence when a user somehow holds multiple roles.
        if (_currentUser.IsInRole(AppRoles.Admin) || _currentUser.IsInRole(AppRoles.Agent))
        {
            return TicketTransitionActor.Staff;
        }

        if (_currentUser.IsInRole(AppRoles.Customer))
        {
            return TicketTransitionActor.Customer;
        }

        return null;
    }

    private string GetCurrentUserDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(_currentUser.FullName))
        {
            return _currentUser.FullName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(_currentUser.Email))
        {
            return _currentUser.Email.Trim();
        }

        return _currentUser.UserId ?? "Unknown";
    }

    private async Task<(double FirstResponseHours, double ResolutionHours)> GetSlaHoursAsync(
        TicketPriority priority,
        CancellationToken cancellationToken)
    {
        var policy = await _slaPolicyRepository.GetByPriorityAsync(priority, cancellationToken);
        if (policy is null
            || !double.IsFinite(policy.FirstResponseHours)
            || !double.IsFinite(policy.ResolutionHours)
            || policy.FirstResponseHours <= 0
            || policy.ResolutionHours <= 0)
        {
            // Fall back to default SLA targets if a policy row was removed or contains invalid data.
            return SlaDefaults.For(priority);
        }

        return (policy.FirstResponseHours, policy.ResolutionHours);
    }

    private async Task TryNotifyAsync(string notificationEvent, Func<Task> notify)
    {
        try
        {
            await notify();
        }
        catch (Exception ex)
        {
            // Notifications are best-effort after the database commit; failures never block the user's request.
            _logger.LogError(ex, "Failed to queue notification for {NotificationEvent}.", notificationEvent);
        }
    }

    private async Task TryNotifyUsersAsync(
        string notificationEvent,
        IEnumerable<string?> userIds,
        TicketRealtimeNotification notification,
        CancellationToken cancellationToken)
    {
        var recipients = userIds
            .Where(userId => !string.IsNullOrWhiteSpace(userId) &&
                             !string.Equals(userId, _currentUser.UserId, StringComparison.Ordinal))
            .Select(userId => userId!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (recipients.Count == 0)
        {
            return;
        }

        await TryNotifyAsync(
            notificationEvent,
            () => _realtimeNotifier.NotifyUsersAsync(recipients, notification, cancellationToken));
    }

    private async Task DeleteStoredFilesAsync(IEnumerable<string> storedPaths)
    {
        foreach (var storedPath in storedPaths)
        {
            try
            {
                await _fileStorage.DeleteAsync(storedPath, CancellationToken.None);
            }
            catch
            {
                // Best-effort cleanup: keep the original exception/failure as the caller's outcome.
            }
        }
    }

    // Domain validation still runs in the service so rules do not depend solely on MVC ModelState.
    private static string? ValidateFields(string? title, string? description, TicketPriority priority)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
        {
            return "Ticket title is required.";
        }

        if (trimmedTitle.Length > 200)
        {
            return "Ticket title must not exceed 200 characters.";
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            return "Ticket description is required.";
        }

        if (trimmedDescription.Length > 4000)
        {
            return "Ticket description must not exceed 4000 characters.";
        }

        if (!Enum.IsDefined(priority))
        {
            return "Ticket priority is invalid.";
        }

        return null;
    }
}
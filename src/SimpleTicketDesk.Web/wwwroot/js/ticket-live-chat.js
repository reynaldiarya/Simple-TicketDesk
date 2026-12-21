// Live chat controller for the ticket details page: joins the ticket SignalR room, submits replies via fetch, and syncs timeline updates without page refresh.
(() => {
  "use strict";

  const root = document.getElementById("ticket-live-chat");
  if (!root) {
    return;
  }

  const ticketId = Number(root.dataset.ticketId);
  const ticketUrl = root.dataset.ticketUrl;
  const attachmentBaseUrl = root.dataset.attachmentUrl || "/Attachments/Download";
  if (!Number.isInteger(ticketId) || ticketId <= 0 || !ticketUrl) {
    return;
  }

  const timeline = document.getElementById("conversation-timeline");
  const emptyState = document.getElementById("conversation-empty");
  const liveBadge = document.getElementById("live-chat-status");
  const form = document.getElementById("comment-form");
  const formWrapper = document.getElementById("comment-form-wrapper");
  const closedAlert = document.getElementById("comment-closed-alert");
  const bodyInput = document.getElementById("comment-body");
  const filesInput = document.getElementById("comment-files");
  const internalCheckbox = document.getElementById("comment-is-internal");
  const submitButton = document.getElementById("comment-submit");
  const formError = document.getElementById("comment-form-error");
  const formErrorText = document.getElementById("comment-form-error-text");
  const auditTimeline = document.getElementById("audit-timeline");
  const auditEmpty = document.getElementById("audit-empty");

  const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

  const renderedCommentIds = new Set();
  if (timeline) {
    timeline.querySelectorAll("[data-comment-id]").forEach((el) => {
      const id = Number(el.getAttribute("data-comment-id"));
      if (Number.isInteger(id) && id > 0) {
        renderedCommentIds.add(id);
      }
    });
    // Start scrolled to the most recent message when the conversation is already populated.
    if (timeline.children.length > 0) {
      timeline.scrollTop = timeline.scrollHeight;
    }
  }

  let renderedAuditCount = auditTimeline ? auditTimeline.querySelectorAll(".app-timeline__item").length : 0;
  let syncInFlight = false;
  let queuedSync = false;

  function pad2(n) {
    return String(n).padStart(2, "0");
  }

  function formatUtcDateTime(value, includeSeconds) {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return "";
    }

    const day = pad2(date.getUTCDate());
    const month = MONTHS[date.getUTCMonth()];
    const year = date.getUTCFullYear();
    const hours = pad2(date.getUTCHours());
    const minutes = pad2(date.getUTCMinutes());
    if (!includeSeconds) {
      return `${day} ${month} ${year} ${hours}:${minutes}`;
    }

    const seconds = pad2(date.getUTCSeconds());
    return `${day} ${month} ${year} ${hours}:${minutes}:${seconds}`;
  }

  function formatFileSize(bytes) {
    if (typeof bytes !== "number" || !Number.isFinite(bytes)) {
      return "0 B";
    }
    if (bytes < 1024) {
      return `${bytes} B`;
    }
    if (bytes < 1024 * 1024) {
      return `${Number((bytes / 1024).toFixed(1))} KB`;
    }
    return `${Number((bytes / (1024 * 1024)).toFixed(2))} MB`;
  }

  function isNearBottom(container) {
    if (!container) {
      return true;
    }
    return container.scrollHeight - container.scrollTop - container.clientHeight < 90;
  }

  function scrollToBottom(container) {
    if (!container) {
      return;
    }
    container.scrollTop = container.scrollHeight;
  }

  function statusMeta(status) {
    switch (status) {
      case "Open":
        return { label: "Open", tone: "badge--info" };
      case "InProgress":
        return { label: "In Progress", tone: "badge--primary" };
      case "WaitingForCustomer":
        return { label: "Waiting for Customer", tone: "badge--warning" };
      case "Resolved":
        return { label: "Resolved", tone: "badge--success" };
      case "Closed":
        return { label: "Closed", tone: "" };
      default:
        return { label: status || "", tone: "" };
    }
  }

  function auditMeta(action) {
    switch (action) {
      case "StatusChanged":
        return { label: "Status changed", tone: "badge--info" };
      case "AssignmentChanged":
        return { label: "Assignment changed", tone: "badge--primary" };
      case "PriorityChanged":
        return { label: "Priority changed", tone: "badge--warning" };
      default:
        return { label: action || "", tone: "" };
    }
  }

  function buildStatusBadge(status) {
    const meta = statusMeta(status);
    const badge = document.createElement("span");
    badge.className = meta.tone ? `badge badge--soft ${meta.tone}` : "badge badge--soft";
    badge.textContent = meta.label;
    return badge;
  }

  function buildCommentElement(comment, highlight) {
    const article = document.createElement("article");
    article.className = "app-timeline__item";
    if (comment.isInternal) {
      article.classList.add("app-timeline__item--internal");
    }
    if (highlight) {
      article.classList.add("app-timeline__item--new");
    }
    article.setAttribute("data-comment-id", String(comment.id));

    const header = document.createElement("div");
    header.className = "flex items-center flex-wrap gap-2";

    const author = document.createElement("span");
    author.className = "font-medium";
    author.textContent = comment.authorName || "User";
    header.appendChild(author);

    if (comment.isInternal) {
      const internalBadge = document.createElement("span");
      internalBadge.className = "badge badge--warning badge--soft";
      internalBadge.textContent = "Internal note";
      header.appendChild(internalBadge);
    }

    const timeWrapper = document.createElement("span");
    timeWrapper.className = "text-muted-foreground";
    const time = document.createElement("time");
    if (comment.createdAt) {
      time.setAttribute("datetime", comment.createdAt);
      time.textContent = formatUtcDateTime(comment.createdAt, false);
    }
    timeWrapper.appendChild(time);
    header.appendChild(timeWrapper);

    const body = document.createElement("p");
    body.className = "app-description";
    body.textContent = comment.body || "";

    article.append(header, body);

    if (Array.isArray(comment.attachments) && comment.attachments.length > 0) {
      const attachmentList = document.createElement("div");
      attachmentList.className = "app-attachment-list";

      for (const attachment of comment.attachments) {
        const link = document.createElement("a");
        link.className = "app-attachment";
        link.href = `${attachmentBaseUrl}/${encodeURIComponent(attachment.id)}`;
        link.textContent = `${attachment.fileName} `;

        const size = document.createElement("span");
        size.className = "text-muted-foreground";
        size.textContent = `(${formatFileSize(attachment.sizeBytes)})`;
        link.appendChild(size);

        attachmentList.appendChild(link);
      }

      article.appendChild(attachmentList);
    }

    return article;
  }

  function buildAuditElement(entry) {
    const meta = auditMeta(entry.action);
    const article = document.createElement("article");
    article.className = "app-timeline__item";

    const header = document.createElement("div");
    header.className = "flex items-center flex-wrap gap-2";

    const badge = document.createElement("span");
    badge.className = meta.tone ? `badge badge--soft ${meta.tone}` : "badge badge--soft";
    badge.textContent = meta.label;

    const actor = document.createElement("span");
    actor.className = "font-medium";
    actor.textContent = entry.actorName || "";

    const timeWrapper = document.createElement("span");
    timeWrapper.className = "text-muted-foreground";
    const time = document.createElement("time");
    if (entry.createdAt) {
      time.setAttribute("datetime", entry.createdAt);
      time.textContent = formatUtcDateTime(entry.createdAt, true);
    }
    timeWrapper.appendChild(time);

    header.append(badge, actor, timeWrapper);

    const description = document.createElement("p");
    description.className = "app-description";

    const oldSpan = document.createElement("span");
    oldSpan.className = "text-muted-foreground";
    oldSpan.textContent = entry.oldValue || "";

    const arrow = document.createElement("span");
    arrow.setAttribute("aria-hidden", "true");
    arrow.textContent = " \u2192 ";

    const newSpan = document.createElement("span");
    newSpan.className = "font-medium";
    newSpan.textContent = entry.newValue || "";

    description.append(oldSpan, arrow, newSpan);
    article.append(header, description);
    return article;
  }

  function applyTicketUpdate(ticket, forceScroll) {
    if (!ticket) {
      return;
    }

    if (timeline && Array.isArray(ticket.comments)) {
      const shouldScroll = forceScroll || isNearBottom(timeline);
      let addedAny = false;

      for (const comment of ticket.comments) {
        if (!comment || renderedCommentIds.has(comment.id)) {
          continue;
        }
        renderedCommentIds.add(comment.id);
        timeline.appendChild(buildCommentElement(comment, true));
        addedAny = true;
      }

      if (ticket.comments.length > 0) {
        if (emptyState) {
          emptyState.hidden = true;
        }
        timeline.hidden = false;
      }

      if (addedAny && shouldScroll) {
        scrollToBottom(timeline);
      }
    }

    if (auditTimeline && Array.isArray(ticket.auditLogs) && ticket.auditLogs.length > renderedAuditCount) {
      for (let i = renderedAuditCount; i < ticket.auditLogs.length; i += 1) {
        auditTimeline.appendChild(buildAuditElement(ticket.auditLogs[i]));
      }
      renderedAuditCount = ticket.auditLogs.length;
      if (auditEmpty) {
        auditEmpty.hidden = true;
      }
      auditTimeline.hidden = false;
    }

    if (ticket.status) {
      root.querySelectorAll("[data-ticket-status-badge]").forEach((slot) => {
        slot.replaceChildren(buildStatusBadge(ticket.status));
      });

      if (ticket.status === "Closed") {
        if (formWrapper) {
          formWrapper.hidden = true;
        }
        if (closedAlert) {
          closedAlert.hidden = false;
        }
      }
    }

    if (ticket.updatedAt) {
      const updatedTime = root.querySelector("[data-ticket-updated-at]");
      if (updatedTime) {
        updatedTime.setAttribute("datetime", ticket.updatedAt);
        updatedTime.textContent = formatUtcDateTime(ticket.updatedAt, false);
      }
    }

    const assignedAgentEl = root.querySelector("[data-ticket-assigned-agent]");
    if (assignedAgentEl && "assignedAgentName" in ticket) {
      assignedAgentEl.textContent = ticket.assignedAgentName || "Unassigned";
    }
  }

  async function syncTicket(forceScroll) {
    if (syncInFlight) {
      queuedSync = true;
      return;
    }

    syncInFlight = true;
    try {
      const response = await fetch(ticketUrl, {
        cache: "no-store",
        headers: { Accept: "application/json" }
      });
      if (!response.ok) {
        return;
      }
      const ticket = await response.json();
      applyTicketUpdate(ticket, Boolean(forceScroll));
    } catch (error) {
      console.warn("Unable to refresh live conversation.", error);
    } finally {
      syncInFlight = false;
      if (queuedSync) {
        queuedSync = false;
        syncTicket(false);
      }
    }
  }

  function updateLiveBadge(state) {
    if (!liveBadge) {
      return;
    }

    liveBadge.classList.remove("badge--success", "badge--warning", "badge--info", "badge--danger");
    switch (state) {
      case "connected":
        liveBadge.classList.add("badge--success");
        liveBadge.textContent = "Live";
        break;
      case "reconnecting":
        liveBadge.classList.add("badge--warning");
        liveBadge.textContent = "Reconnecting...";
        break;
      case "offline":
        liveBadge.classList.add("badge--danger");
        liveBadge.textContent = "Offline";
        break;
      default:
        liveBadge.classList.add("badge--info");
        liveBadge.textContent = "Connecting...";
        break;
    }
  }

  function showError(message) {
    if (!formError || !formErrorText) {
      return;
    }
    formErrorText.textContent = message;
    formError.hidden = false;
  }

  function clearError() {
    if (!formError || !formErrorText) {
      return;
    }
    formError.hidden = true;
    formErrorText.textContent = "";
  }

  if (form && bodyInput && submitButton) {
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      clearError();

      if (!bodyInput.value.trim()) {
        showError("Comment is required.");
        bodyInput.focus();
        return;
      }

      const defaultLabel = submitButton.textContent;
      submitButton.disabled = true;
      submitButton.textContent = "Sending...";

      try {
        const response = await fetch(form.action, {
          method: "POST",
          body: new FormData(form),
          headers: {
            "X-Requested-With": "XMLHttpRequest",
            Accept: "application/json"
          }
        });

        const payload = await response.json().catch(() => null);
        if (!response.ok || !payload || !payload.succeeded) {
          showError((payload && payload.error) || "Comment could not be posted.");
          return;
        }

        bodyInput.value = "";
        if (filesInput) {
          filesInput.value = "";
        }
        if (internalCheckbox) {
          internalCheckbox.checked = false;
        }

        if (payload.ticket) {
          applyTicketUpdate(payload.ticket, true);
        } else {
          await syncTicket(true);
        }
        bodyInput.focus();
      } catch (error) {
        console.warn("Live reply failed.", error);
        showError("Network error while sending message. Please try again.");
      } finally {
        submitButton.disabled = false;
        submitButton.textContent = defaultLabel;
      }
    });

    bodyInput.addEventListener("keydown", (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
        event.preventDefault();
        if (typeof form.requestSubmit === "function") {
          form.requestSubmit();
        } else {
          submitButton.click();
        }
      }
    });
  }

  const unwatch = window.TicketDeskRealtime
    ? window.TicketDeskRealtime.watchTicket(ticketId, {
        onUpdated: () => syncTicket(false),
        onStateChange: updateLiveBadge
      })
    : () => {};

  if (!window.TicketDeskRealtime) {
    updateLiveBadge("offline");
  }

  document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "visible") {
      syncTicket(false);
    }
  });

  window.addEventListener("pagehide", () => {
    unwatch();
  });
})();

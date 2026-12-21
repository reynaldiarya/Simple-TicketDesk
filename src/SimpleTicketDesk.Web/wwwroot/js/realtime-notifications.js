// Connects the navbar bell to the staff/user SignalR hub and renders live ticket notifications as toasts and a short history.
(() => {
  "use strict";

  if (typeof window.signalR === "undefined") {
    return;
  }

  const badge = document.getElementById("notification-badge");
  const list = document.getElementById("notification-list");
  const toastHost = document.getElementById("realtime-toasts");
  if (!badge || !list || !toastHost) {
    return;
  }

  const MAX_ITEMS = 10;
  const items = [];
  let unread = 0;

  function formatTime(value) {
    const date = new Date(value);
    return Number.isNaN(date.getTime())
      ? ""
      : date.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
  }

  function detailsUrl(item) {
    return `/Tickets/Details/${encodeURIComponent(item.ticketId)}`;
  }

  function renderList() {
    list.replaceChildren();

    if (items.length === 0) {
      const empty = document.createElement("li");
      empty.className = "app-notification-empty text-xs text-muted-foreground";
      empty.textContent = "No notifications yet.";
      list.appendChild(empty);
      return;
    }

    for (const item of items) {
      const row = document.createElement("li");
      row.className = "app-notification-item";

      const link = document.createElement("a");
      link.className = "app-notification-link";
      link.href = detailsUrl(item);

      const message = document.createElement("span");
      message.className = "app-notification-message";
      message.textContent = item.message;

      const time = document.createElement("span");
      time.className = "app-notification-time text-xs text-muted-foreground";
      time.textContent = formatTime(item.occurredAtUtc);

      link.append(message, time);
      row.appendChild(link);
      list.appendChild(row);
    }
  }

  function updateBadge() {
    badge.hidden = unread === 0;
    badge.textContent = unread > 9 ? "9+" : String(unread);
  }

  function showToast(item) {
    const toast = document.createElement("div");
    toast.className = "app-toast";
    toast.setAttribute("role", "status");

    const link = document.createElement("a");
    link.className = "app-toast__message";
    link.href = detailsUrl(item);
    link.textContent = item.message;

    const dismiss = document.createElement("button");
    dismiss.type = "button";
    dismiss.className = "app-toast__dismiss";
    dismiss.setAttribute("aria-label", "Dismiss notification");
    dismiss.textContent = "×";
    dismiss.addEventListener("click", () => toast.remove());

    toast.append(link, dismiss);
    toastHost.appendChild(toast);
    window.setTimeout(() => toast.remove(), 8000);
  }

  function handleNotification(notification) {
    if (!notification || typeof notification.message !== "string") {
      return;
    }

    items.unshift(notification);
    items.length = Math.min(items.length, MAX_ITEMS);
    unread += 1;
    updateBadge();
    renderList();
    showToast(notification);
  }

  const connection = new window.signalR.HubConnectionBuilder()
    .withUrl("/hubs/tickets")
    .withAutomaticReconnect()
    .build();

  let activeWatcher = null;

  function notifyWatcherState(state) {
    if (activeWatcher && typeof activeWatcher.onStateChange === "function") {
      activeWatcher.onStateChange(state);
    }
  }

  function joinWatchedTicket() {
    if (!activeWatcher || connection.state !== window.signalR.HubConnectionState.Connected) {
      return;
    }

    connection.invoke("JoinTicket", activeWatcher.ticketId).catch((error) => {
      console.warn("Unable to join live ticket room.", error);
    });
  }

  connection.on("TicketNotification", handleNotification);
  connection.on("TicketUpdated", (payload) => {
    if (activeWatcher && payload && payload.ticketId === activeWatcher.ticketId && typeof activeWatcher.onUpdated === "function") {
      activeWatcher.onUpdated(payload);
    }
  });

  connection.onreconnecting(() => notifyWatcherState("reconnecting"));
  connection.onreconnected(() => {
    joinWatchedTicket();
    notifyWatcherState("connected");
  });
  connection.onclose(() => notifyWatcherState("offline"));

  window.TicketDeskRealtime = {
    watchTicket(ticketId, callbacks) {
      const numericId = Number(ticketId);
      if (!Number.isInteger(numericId) || numericId <= 0) {
        return () => {};
      }

      activeWatcher = {
        ticketId: numericId,
        onUpdated: callbacks && callbacks.onUpdated,
        onStateChange: callbacks && callbacks.onStateChange
      };

      if (connection.state === window.signalR.HubConnectionState.Connected) {
        joinWatchedTicket();
        notifyWatcherState("connected");
      } else if (connection.state === window.signalR.HubConnectionState.Reconnecting) {
        notifyWatcherState("reconnecting");
      } else {
        notifyWatcherState("connecting");
      }

      return () => {
        if (activeWatcher && activeWatcher.ticketId === numericId) {
          if (connection.state === window.signalR.HubConnectionState.Connected) {
            connection.invoke("LeaveTicket", numericId).catch(() => {});
          }
          activeWatcher = null;
        }
      };
    }
  };

  connection.start()
    .then(() => {
      joinWatchedTicket();
      notifyWatcherState("connected");
    })
    .catch((error) => {
      notifyWatcherState("offline");
      // Realtime updates are an enhancement; pages keep working if the hub cannot be reached.
      console.warn("Realtime notifications are unavailable.", error);
    });

  const trigger = document.querySelector('[data-stisla-menu-trigger="topbarNotifications"]');
  if (trigger) {
    // Opening the dropdown marks current items as seen; the short history stays visible.
    trigger.addEventListener("click", () => {
      unread = 0;
      updateBadge();
    });
  }
})();

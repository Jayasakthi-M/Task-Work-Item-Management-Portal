/**
 * UI helper utilities for safe HTML rendering, formatting, toasts, and modals.
 */

export function escapeHtml(value) {
  if (value === null || value === undefined) return "";
  return String(value)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

export function sanitizeHexColor(color, fallback = "#4F46E5") {
  if (typeof color === "string" && /^#[0-9A-Fa-f]{6}$/.test(color.trim())) {
    return color.trim();
  }
  return fallback;
}

export function formatDate(isoString) {
  if (!isoString) return "—";
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return "—";
  return date.toLocaleDateString(undefined, {
    year: "numeric",
    month: "short",
    day: "numeric"
  });
}

export function formatDateTime(isoString) {
  if (!isoString) return "—";
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return "—";
  return date.toLocaleString(undefined, {
    year: "numeric",
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  });
}

export function toDateInputValue(isoString) {
  if (!isoString) return "";
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return "";
  return date.toISOString().slice(0, 10);
}

export function showToast(message, type = "info", durationMs = 4200) {
  const container = document.getElementById("toast-container");
  if (!container) return;

  const toast = document.createElement("div");
  toast.className = `toast toast--${type}`;

  const text = document.createElement("span");
  text.textContent = message;

  const closeBtn = document.createElement("button");
  closeBtn.className = "toast-close";
  closeBtn.type = "button";
  closeBtn.setAttribute("aria-label", "Dismiss notification");
  closeBtn.innerHTML = "&times;";
  closeBtn.addEventListener("click", () => toast.remove());

  toast.append(text, closeBtn);
  container.appendChild(toast);

  if (durationMs > 0) {
    setTimeout(() => {
      if (toast.isConnected) toast.remove();
    }, durationMs);
  }
}

export function openModal(modalId) {
  const modal = document.getElementById(modalId);
  if (modal) {
    modal.classList.remove("hidden");
  }
}

export function closeModal(modalId) {
  const modal = document.getElementById(modalId);
  if (modal) {
    modal.classList.add("hidden");
  }
}

export function clearFormErrors(formEl, alertEl) {
  if (alertEl) {
    alertEl.textContent = "";
    alertEl.classList.add("hidden");
  }
  if (!formEl) return;
  formEl.querySelectorAll(".field-error").forEach((el) => {
    el.textContent = "";
  });
}

export function displayApiErrors(error, formEl, alertEl) {
  clearFormErrors(formEl, alertEl);

  const unmappedMessages = [];

  if (error.errors && formEl) {
    Object.entries(error.errors).forEach(([field, messages]) => {
      if (!Array.isArray(messages) || messages.length === 0) return;
      // Match case-insensitively on data-error-for
      const target = Array.from(formEl.querySelectorAll(".field-error")).find(
        (el) => el.dataset.errorFor?.toLowerCase() === field.toLowerCase()
      );
      if (target) {
        target.textContent = messages[0];
      } else {
        unmappedMessages.push(messages[0]);
      }
    });
  }

  if (alertEl) {
    const baseMsg = error.message || "An unexpected error occurred.";
    alertEl.textContent =
      unmappedMessages.length > 0 ? `${baseMsg} ${unmappedMessages.join(" ")}` : baseMsg;
    alertEl.classList.remove("hidden");
  }
}

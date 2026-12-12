/**
 * REST API client using Fetch API and async/await.
 * Automatically resolves same-origin (/api) when hosted by ASP.NET Core,
 * or falls back to http://localhost:5000/api when opened via Live Server / file://.
 */

const resolveApiBaseUrl = () => {
  if (typeof window.TASK_PORTAL_API_BASE === "string" && window.TASK_PORTAL_API_BASE.trim()) {
    return window.TASK_PORTAL_API_BASE.replace(/\/+$/, "");
  }

  const { protocol, hostname, port } = window.location;
  if (protocol === "file:") {
    return "http://localhost:5000/api";
  }

  // If served directly from ASP.NET Core (ports 5000 / 5001), use relative /api
  if (port === "5000" || port === "5001" || port === "") {
    return "/api";
  }

  return `http://${hostname || "localhost"}:5000/api`;
};

export const API_BASE_URL = resolveApiBaseUrl();

export class ApiError extends Error {
  constructor(message, status, errors = null, traceId = null) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.errors = errors;
    this.traceId = traceId;
  }
}

async function request(path, options = {}) {
  const url = `${API_BASE_URL}${path}`;
  const config = {
    headers: {
      "Content-Type": "application/json",
      ...(options.headers || {})
    },
    ...options
  };

  let response;
  try {
    response = await fetch(url, config);
  } catch (networkErr) {
    throw new ApiError(
      `Cannot reach backend API at ${API_BASE_URL}. Ensure the ASP.NET Core server is running.`,
      0
    );
  }

  let payload = null;
  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("application/json")) {
    payload = await response.json();
  }

  if (!response.ok || (payload && payload.success === false)) {
    const message = payload?.message || `Request failed with status ${response.status}.`;
    throw new ApiError(message, response.status, payload?.errors || null, payload?.traceId || null);
  }

  return payload;
}

function buildQueryString(params = {}) {
  const searchParams = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && String(value).trim() !== "") {
      searchParams.set(key, String(value).trim());
    }
  });
  const qs = searchParams.toString();
  return qs ? `?${qs}` : "";
}

export const api = {
  checkHealth: () => request("/health"),

  // Tasks
  getTasks: (params) => request(`/tasks${buildQueryString(params)}`),
  getGroupedTasks: (params) => request(`/tasks/grouped${buildQueryString(params)}`),
  getTaskSummary: () => request("/tasks/summary"),
  getTaskById: (id) => request(`/tasks/${id}`),
  createTask: (body) => request("/tasks", { method: "POST", body: JSON.stringify(body) }),
  updateTask: (id, body) => request(`/tasks/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  updateTaskStatus: (id, statusId) =>
    request(`/tasks/${id}/status`, { method: "PATCH", body: JSON.stringify({ statusId }) }),
  deleteTask: (id) => request(`/tasks/${id}`, { method: "DELETE" }),

  // Categories
  getCategories: () => request("/categories"),
  createCategory: (body) => request("/categories", { method: "POST", body: JSON.stringify(body) }),
  updateCategory: (id, body) => request(`/categories/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  deleteCategory: (id) => request(`/categories/${id}`, { method: "DELETE" }),

  // Statuses
  getStatuses: () => request("/statuses"),
  createStatus: (body) => request("/statuses", { method: "POST", body: JSON.stringify(body) }),
  updateStatus: (id, body) => request(`/statuses/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  deleteStatus: (id) => request(`/statuses/${id}`, { method: "DELETE" })
};

import { api } from "./api.js";
import {
  clearFormErrors,
  closeModal,
  displayApiErrors,
  escapeHtml,
  formatDate,
  formatDateTime,
  openModal,
  sanitizeHexColor,
  showToast,
  toDateInputValue
} from "./ui.js";

const state = {
  categories: [],
  statuses: [],
  tasks: [],
  groupedTasks: [],
  summary: null,
  filters: {
    search: "",
    categoryId: "",
    statusId: "",
    priority: "",
    sortBy: "updatedAt",
    sortDir: "desc",
    groupBy: "none"
  },
  pendingDelete: null,
  viewingTaskId: null
};

let searchDebounceTimer = null;

document.addEventListener("DOMContentLoaded", () => {
  bindEvents();
  initializePortal();
});

async function initializePortal() {
  await checkApiHealth();
  await loadMetadata();
  await Promise.all([loadDashboardSummary(), loadTasks()]);
}

async function checkApiHealth() {
  const badge = document.getElementById("connection-badge");
  const text = document.getElementById("connection-text");
  try {
    await api.checkHealth();
    badge.className = "status-pill status-pill--ok";
    text.textContent = "SQL Server Connected";
  } catch (err) {
    badge.className = "status-pill status-pill--error";
    text.textContent = "API Offline";
    showToast(err.message, "error", 6500);
  }
}

async function loadMetadata() {
  try {
    const [catRes, statusRes] = await Promise.all([api.getCategories(), api.getStatuses()]);
    state.categories = catRes.data || [];
    state.statuses = statusRes.data || [];
    populateDropdowns();
    renderMetaLists();
  } catch (err) {
    showToast(`Failed to load categories/statuses: ${err.message}`, "error");
  }
}

async function loadDashboardSummary() {
  try {
    const res = await api.getTaskSummary();
    state.summary = res.data;
    renderSummary();
  } catch (err) {
    showToast(`Failed to load dashboard summary: ${err.message}`, "error");
  }
}

async function loadTasks() {
  const container = document.getElementById("tasks-container");
  container.innerHTML = `<div class="loading-state">Loading work items from SQL Server...</div>`;

  try {
    const { groupBy, ...queryParams } = state.filters;
    if (groupBy && groupBy !== "none") {
      const res = await api.getGroupedTasks({ ...queryParams, groupBy });
      state.groupedTasks = res.data || [];
      const total = state.groupedTasks.reduce((acc, g) => acc + g.count, 0);
      state.tasks = state.groupedTasks.flatMap((g) => g.tasks || []);
      updateResultsCount(total, true);
      renderGroupedTasks(state.groupedTasks);
    } else {
      const res = await api.getTasks(queryParams);
      state.tasks = res.data || [];
      state.groupedTasks = [];
      updateResultsCount(state.tasks.length, false);
      renderFlatTasks(state.tasks);
    }
  } catch (err) {
    container.innerHTML = `
      <div class="empty-state">
        <h3>Unable to load work items</h3>
        <p>${escapeHtml(err.message)}</p>
      </div>`;
    showToast(err.message, "error");
  }
}

function updateResultsCount(count, isGrouped) {
  const el = document.getElementById("results-count");
  const mode = isGrouped ? `grouped by ${state.filters.groupBy}` : "flat list";
  el.textContent = `Showing ${count} work item(s) (${mode})`;
}

function populateDropdowns() {
  const filterCat = document.getElementById("filter-category");
  const taskCat = document.getElementById("task-category");
  const currentFilterCat = filterCat.value;
  const currentTaskCat = taskCat.value;

  filterCat.innerHTML = `<option value="">All Categories</option>`;
  taskCat.innerHTML = `<option value="">-- Select Category --</option>`;

  state.categories.forEach((c) => {
    const opt1 = new Option(`${c.name} (${c.taskCount})`, String(c.categoryId));
    const opt2 = new Option(c.name, String(c.categoryId));
    filterCat.add(opt1);
    taskCat.add(opt2);
  });

  if (currentFilterCat) filterCat.value = currentFilterCat;
  if (currentTaskCat) taskCat.value = currentTaskCat;

  const filterStatus = document.getElementById("filter-status");
  const taskStatus = document.getElementById("task-status");
  const currentFilterStatus = filterStatus.value;
  const currentTaskStatus = taskStatus.value;

  filterStatus.innerHTML = `<option value="">All Statuses</option>`;
  taskStatus.innerHTML = `<option value="">-- Select Status --</option>`;

  state.statuses.forEach((s) => {
    const opt1 = new Option(`${s.name} (${s.taskCount})`, String(s.statusId));
    const opt2 = new Option(s.name, String(s.statusId));
    filterStatus.add(opt1);
    taskStatus.add(opt2);
  });

  if (currentFilterStatus) filterStatus.value = currentFilterStatus;
  if (currentTaskStatus) taskStatus.value = currentTaskStatus;
}

function renderSummary() {
  const s = state.summary;
  if (!s) return;

  document.getElementById("kpi-total").textContent = String(s.totalTasks);
  document.getElementById("kpi-open").textContent = String(s.openTasks);
  document.getElementById("kpi-completed").textContent = String(s.completedTasks);
  document.getElementById("kpi-overdue").textContent = String(s.overdueTasks);
  document.getElementById("kpi-hours").textContent = `${Number(s.totalEstimatedHours || 0).toFixed(1)}h`;

  const breakdownEl = document.getElementById("status-breakdown");
  if (!s.byStatus || s.byStatus.length === 0) {
    breakdownEl.innerHTML = `<span class="muted-caption">No statuses configured.</span>`;
    return;
  }

  breakdownEl.innerHTML = s.byStatus
    .map((item) => {
      const color = sanitizeHexColor(item.colorHex, "#64748B");
      return `
        <div class="status-chip-card" style="border-left-color: ${color};">
          <div>
            <div class="status-chip-name">${escapeHtml(item.statusName)}</div>
            <div class="status-chip-meta">${Number(item.totalEstimatedHours || 0).toFixed(1)}h est.${item.overdueCount > 0 ? ` &middot; ${item.overdueCount} overdue` : ""}</div>
          </div>
          <div class="status-chip-count" style="color: ${color};">${item.taskCount}</div>
        </div>
      `;
    })
    .join("");
}

function renderFlatTasks(tasks) {
  const container = document.getElementById("tasks-container");
  if (!tasks || tasks.length === 0) {
    container.innerHTML = `
      <div class="empty-state">
        <h3>No matching work items found</h3>
        <p>Try clearing your filters or create a new task using the "+ New Task" button.</p>
      </div>`;
    return;
  }

  container.innerHTML = `
    <div class="group-section">
      ${renderTaskTable(tasks)}
    </div>`;
}

function renderGroupedTasks(groups) {
  const container = document.getElementById("tasks-container");
  if (!groups || groups.length === 0) {
    container.innerHTML = `
      <div class="empty-state">
        <h3>No matching work items found</h3>
        <p>Try adjusting your search or filter criteria.</p>
      </div>`;
    return;
  }

  container.innerHTML = groups
    .map((group) => {
      const color = sanitizeHexColor(group.accentColor, "#4F46E5");
      return `
        <section class="group-section">
          <div class="group-header" style="border-left-color: ${color};">
            <div class="group-title">
              <span class="badge-dot" style="background: ${color};"></span>
              <span>${escapeHtml(group.groupLabel)}</span>
              <span class="badge badge-category">${group.count} item(s)</span>
            </div>
            <div class="group-meta">${Number(group.totalEstimatedHours || 0).toFixed(1)}h total estimated</div>
          </div>
          ${renderTaskTable(group.tasks)}
        </section>
      `;
    })
    .join("");
}

function renderTaskTable(tasks) {
  const rows = tasks
    .map((task) => {
      const catColor = sanitizeHexColor(task.categoryColor, "#4F46E5");
      const statusOptions = state.statuses
        .map(
          (st) =>
            `<option value="${st.statusId}" ${st.statusId === task.statusId ? "selected" : ""}>${escapeHtml(st.name)}</option>`
        )
        .join("");

      return `
        <tr>
          <td>
            <button class="task-title-btn" type="button" data-action="view" data-id="${task.taskId}">
              ${escapeHtml(task.title)}
            </button>
            ${task.isOverdue ? `<span class="badge badge-overdue">Overdue</span>` : ""}
            ${task.description ? `<p class="task-desc-snippet">${escapeHtml(task.description)}</p>` : ""}
          </td>
          <td>
            <span class="badge badge-category">
              <span class="badge-dot" style="background: ${catColor};"></span>
              ${escapeHtml(task.categoryName)}
            </span>
          </td>
          <td>
            <select
              class="inline-status-select"
              data-action="quick-status"
              data-id="${task.taskId}"
              aria-label="Change status for ${escapeHtml(task.title)}"
            >
              ${statusOptions}
            </select>
          </td>
          <td>
            <span class="badge badge-priority--${escapeHtml(task.priority)}">${escapeHtml(task.priority)}</span>
          </td>
          <td>${escapeHtml(task.assignee || "Unassigned")}</td>
          <td>${formatDate(task.dueDate)}</td>
          <td>${task.estimatedHours !== null && task.estimatedHours !== undefined ? `${task.estimatedHours}h` : "—"}</td>
          <td>
            <div class="row-actions">
              <button class="btn btn-secondary btn-sm" type="button" data-action="view" data-id="${task.taskId}">View</button>
              <button class="btn btn-secondary btn-sm" type="button" data-action="edit" data-id="${task.taskId}">Edit</button>
              <button class="btn btn-danger btn-sm" type="button" data-action="delete" data-id="${task.taskId}">Delete</button>
            </div>
          </td>
        </tr>
      `;
    })
    .join("");

  return `
    <div class="task-table-wrap">
      <table class="task-table">
        <thead>
          <tr>
            <th>Work Item</th>
            <th>Category</th>
            <th>Status</th>
            <th>Priority</th>
            <th>Assignee</th>
            <th>Due Date</th>
            <th>Est.</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>${rows}</tbody>
      </table>
    </div>`;
}

function renderMetaLists() {
  const catList = document.getElementById("categories-list");
  if (state.categories.length === 0) {
    catList.innerHTML = `<p class="muted-caption">No categories found.</p>`;
  } else {
    catList.innerHTML = state.categories
      .map((c) => {
        const color = sanitizeHexColor(c.colorHex, "#4F46E5");
        return `
          <div class="meta-item">
            <div class="meta-item-info">
              <span class="meta-color-swatch" style="background: ${color};"></span>
              <div>
                <strong>${escapeHtml(c.name)}</strong>
                <span class="muted-caption">(${c.taskCount} task${c.taskCount === 1 ? "" : "s"})</span>
                ${c.description ? `<div class="meta-item-sub">${escapeHtml(c.description)}</div>` : ""}
              </div>
            </div>
            <div class="row-actions">
              <button class="btn btn-secondary btn-sm" type="button" data-meta="edit-category" data-id="${c.categoryId}">Edit</button>
              <button class="btn btn-danger btn-sm" type="button" data-meta="delete-category" data-id="${c.categoryId}">Delete</button>
            </div>
          </div>
        `;
      })
      .join("");
  }

  const statusList = document.getElementById("statuses-list");
  if (state.statuses.length === 0) {
    statusList.innerHTML = `<p class="muted-caption">No statuses found.</p>`;
  } else {
    statusList.innerHTML = state.statuses
      .map((s) => {
        const color = sanitizeHexColor(s.colorHex, "#64748B");
        return `
          <div class="meta-item">
            <div class="meta-item-info">
              <span class="meta-color-swatch" style="background: ${color};"></span>
              <div>
                <strong>${escapeHtml(s.name)}</strong>
                <span class="muted-caption">
                  Order: ${s.displayOrder} &middot; ${s.taskCount} task${s.taskCount === 1 ? "" : "s"}
                  ${s.isCompletedState ? " &middot; Completed State" : ""}
                </span>
                ${s.description ? `<div class="meta-item-sub">${escapeHtml(s.description)}</div>` : ""}
              </div>
            </div>
            <div class="row-actions">
              <button class="btn btn-secondary btn-sm" type="button" data-meta="edit-status" data-id="${s.statusId}">Edit</button>
              <button class="btn btn-danger btn-sm" type="button" data-meta="delete-status" data-id="${s.statusId}">Delete</button>
            </div>
          </div>
        `;
      })
      .join("");
  }
}

function bindEvents() {
  // Topbar actions
  document.getElementById("btn-new-task").addEventListener("click", () => openTaskModal());
  document.getElementById("btn-manage-meta").addEventListener("click", () => openModal("meta-modal"));

  // Filter & toolbar events
  document.getElementById("filter-search").addEventListener("input", (e) => {
    clearTimeout(searchDebounceTimer);
    searchDebounceTimer = setTimeout(() => {
      state.filters.search = e.target.value;
      loadTasks();
    }, 280);
  });

  document.getElementById("filter-category").addEventListener("change", (e) => {
    state.filters.categoryId = e.target.value;
    loadTasks();
  });

  document.getElementById("filter-status").addEventListener("change", (e) => {
    state.filters.statusId = e.target.value;
    loadTasks();
  });

  document.getElementById("filter-priority").addEventListener("change", (e) => {
    state.filters.priority = e.target.value;
    loadTasks();
  });

  document.getElementById("sort-by").addEventListener("change", (e) => {
    state.filters.sortBy = e.target.value;
    loadTasks();
  });

  document.getElementById("btn-sort-dir").addEventListener("click", (e) => {
    const btn = e.currentTarget;
    const nextDir = btn.dataset.dir === "desc" ? "asc" : "desc";
    btn.dataset.dir = nextDir;
    btn.textContent = nextDir === "desc" ? "↓ Desc" : "↑ Asc";
    state.filters.sortDir = nextDir;
    loadTasks();
  });

  document.getElementById("group-by").addEventListener("change", (e) => {
    state.filters.groupBy = e.target.value;
    loadTasks();
  });

  document.getElementById("btn-reset-filters").addEventListener("click", () => {
    state.filters = {
      search: "",
      categoryId: "",
      statusId: "",
      priority: "",
      sortBy: "updatedAt",
      sortDir: "desc",
      groupBy: "none"
    };
    document.getElementById("filter-search").value = "";
    document.getElementById("filter-category").value = "";
    document.getElementById("filter-status").value = "";
    document.getElementById("filter-priority").value = "";
    document.getElementById("sort-by").value = "updatedAt";
    const dirBtn = document.getElementById("btn-sort-dir");
    dirBtn.dataset.dir = "desc";
    dirBtn.textContent = "↓ Desc";
    document.getElementById("group-by").value = "none";
    loadTasks();
  });

  document.getElementById("btn-refresh").addEventListener("click", async () => {
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
    showToast("Dashboard refreshed.", "info", 2200);
  });

  // Delegated task table events
  const tasksContainer = document.getElementById("tasks-container");
  tasksContainer.addEventListener("click", (e) => {
    const target = e.target.closest("[data-action]");
    if (!target) return;
    const id = Number(target.dataset.id);
    const action = target.dataset.action;

    if (action === "view") openViewModal(id);
    if (action === "edit") openTaskModal(id);
    if (action === "delete") promptDeleteTask(id);
  });

  tasksContainer.addEventListener("change", async (e) => {
    const select = e.target.closest('select[data-action="quick-status"]');
    if (!select) return;
    const id = Number(select.dataset.id);
    const statusId = Number(select.value);
    await handleQuickStatusChange(id, statusId);
  });

  // Task form submission
  document.getElementById("task-form").addEventListener("submit", handleTaskFormSubmit);

  // View modal -> Edit shortcut
  document.getElementById("btn-view-edit").addEventListener("click", () => {
    if (state.viewingTaskId) {
      closeModal("view-modal");
      openTaskModal(state.viewingTaskId);
    }
  });

  // Delete confirmation
  document.getElementById("btn-confirm-delete").addEventListener("click", handleConfirmDelete);

  // Meta modal tabs
  document.getElementById("tab-categories").addEventListener("click", () => switchMetaTab("categories"));
  document.getElementById("tab-statuses").addEventListener("click", () => switchMetaTab("statuses"));

  // Category & Status forms
  document.getElementById("category-form").addEventListener("submit", handleCategorySubmit);
  document.getElementById("btn-cancel-category").addEventListener("click", resetCategoryForm);
  document.getElementById("status-form").addEventListener("submit", handleStatusSubmit);
  document.getElementById("btn-cancel-status").addEventListener("click", resetStatusForm);

  // Delegated meta list edit/delete buttons
  document.getElementById("meta-modal").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-meta]");
    if (!btn) return;
    const id = Number(btn.dataset.id);
    const action = btn.dataset.meta;

    if (action === "edit-category") startEditCategory(id);
    if (action === "delete-category") promptDeleteCategory(id);
    if (action === "edit-status") startEditStatus(id);
    if (action === "delete-status") promptDeleteStatus(id);
  });

  // Close modal buttons & backdrop click & Escape key
  document.querySelectorAll("[data-close-modal]").forEach((btn) => {
    btn.addEventListener("click", () => closeModal(btn.dataset.closeModal));
  });

  document.querySelectorAll(".modal-backdrop").forEach((backdrop) => {
    backdrop.addEventListener("click", (e) => {
      if (e.target === backdrop) {
        backdrop.classList.add("hidden");
      }
    });
  });

  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
      document.querySelectorAll(".modal-backdrop:not(.hidden)").forEach((m) => m.classList.add("hidden"));
    }
  });
}

async function openTaskModal(taskId = null) {
  const form = document.getElementById("task-form");
  const alertEl = document.getElementById("task-form-error");
  clearFormErrors(form, alertEl);
  form.reset();

  if (taskId) {
    try {
      const res = await api.getTaskById(taskId);
      const task = res.data;
      document.getElementById("task-modal-title").textContent = `Edit Work Item #${task.taskId}`;
      document.getElementById("task-id").value = String(task.taskId);
      document.getElementById("task-title").value = task.title;
      document.getElementById("task-description").value = task.description || "";
      document.getElementById("task-category").value = String(task.categoryId);
      document.getElementById("task-status").value = String(task.statusId);
      document.getElementById("task-priority").value = task.priority;
      document.getElementById("task-due-date").value = toDateInputValue(task.dueDate);
      document.getElementById("task-hours").value = task.estimatedHours ?? "";
      document.getElementById("task-assignee").value = task.assignee || "";
      document.getElementById("btn-save-task").textContent = "Update Task";
    } catch (err) {
      showToast(err.message, "error");
      return;
    }
  } else {
    document.getElementById("task-modal-title").textContent = "Create Work Item";
    document.getElementById("task-id").value = "";
    if (state.categories.length > 0) {
      document.getElementById("task-category").value = String(state.categories[0].categoryId);
    }
    if (state.statuses.length > 0) {
      document.getElementById("task-status").value = String(state.statuses[0].statusId);
    }
    document.getElementById("task-priority").value = "Medium";
    document.getElementById("btn-save-task").textContent = "Create Task";
  }

  openModal("task-modal");
  document.getElementById("task-title").focus();
}

async function handleTaskFormSubmit(e) {
  e.preventDefault();
  const form = e.currentTarget;
  const alertEl = document.getElementById("task-form-error");
  const saveBtn = document.getElementById("btn-save-task");
  clearFormErrors(form, alertEl);

  const taskId = document.getElementById("task-id").value;
  const dueDateVal = document.getElementById("task-due-date").value;
  const hoursVal = document.getElementById("task-hours").value;

  const payload = {
    title: document.getElementById("task-title").value.trim(),
    description: document.getElementById("task-description").value.trim() || null,
    categoryId: Number(document.getElementById("task-category").value) || 0,
    statusId: Number(document.getElementById("task-status").value) || 0,
    priority: document.getElementById("task-priority").value,
    dueDate: dueDateVal ? `${dueDateVal}T00:00:00Z` : null,
    estimatedHours: hoursVal !== "" ? Number(hoursVal) : null,
    assignee: document.getElementById("task-assignee").value.trim() || null
  };

  saveBtn.disabled = true;
  try {
    const res = taskId
      ? await api.updateTask(Number(taskId), payload)
      : await api.createTask(payload);

    closeModal("task-modal");
    showToast(res.message || "Task saved successfully.", "success");
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
  } catch (err) {
    displayApiErrors(err, form, alertEl);
  } finally {
    saveBtn.disabled = false;
  }
}

async function openViewModal(taskId) {
  try {
    const res = await api.getTaskById(taskId);
    const t = res.data;
    state.viewingTaskId = t.taskId;

    const catColor = sanitizeHexColor(t.categoryColor, "#4F46E5");
    const statusColor = sanitizeHexColor(t.statusColor, "#64748B");

    document.getElementById("view-modal-body").innerHTML = `
      <div class="detail-title-row">
        <h3>#${t.taskId} &mdash; ${escapeHtml(t.title)}</h3>
        ${t.isOverdue ? `<span class="badge badge-overdue">Overdue</span>` : ""}
      </div>
      <div class="detail-title-row">
        <span class="badge badge-category">
          <span class="badge-dot" style="background: ${catColor};"></span>
          ${escapeHtml(t.categoryName)}
        </span>
        <span class="badge badge-category">
          <span class="badge-dot" style="background: ${statusColor};"></span>
          ${escapeHtml(t.statusName)}
        </span>
        <span class="badge badge-priority--${escapeHtml(t.priority)}">${escapeHtml(t.priority)} Priority</span>
      </div>
      <p class="detail-description">${escapeHtml(t.description || "No description provided.")}</p>
      <div class="detail-meta-grid">
        <div class="detail-meta-item">
          <span>Assignee</span>
          <strong>${escapeHtml(t.assignee || "Unassigned")}</strong>
        </div>
        <div class="detail-meta-item">
          <span>Due Date</span>
          <strong>${formatDate(t.dueDate)}</strong>
        </div>
        <div class="detail-meta-item">
          <span>Estimated Effort</span>
          <strong>${t.estimatedHours !== null && t.estimatedHours !== undefined ? `${t.estimatedHours} hours` : "—"}</strong>
        </div>
        <div class="detail-meta-item">
          <span>Completion State</span>
          <strong>${t.isCompletedState ? "Completed" : "Active / Open"}</strong>
        </div>
        <div class="detail-meta-item">
          <span>Created At</span>
          <strong>${formatDateTime(t.createdAt)}</strong>
        </div>
        <div class="detail-meta-item">
          <span>Last Updated</span>
          <strong>${formatDateTime(t.updatedAt)}</strong>
        </div>
      </div>
    `;

    openModal("view-modal");
  } catch (err) {
    showToast(err.message, "error");
  }
}

async function handleQuickStatusChange(taskId, statusId) {
  try {
    const res = await api.updateTaskStatus(taskId, statusId);
    showToast(res.message || "Status updated.", "success");
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
  } catch (err) {
    showToast(err.message, "error");
    await loadTasks();
  }
}

function promptDeleteTask(taskId) {
  const task = state.tasks.find((t) => t.taskId === taskId);
  const title = task ? task.title : `#${taskId}`;
  state.pendingDelete = { type: "task", id: taskId };
  document.getElementById("delete-modal-message").textContent =
    `Are you sure you want to permanently delete task "${title}"? This action cannot be undone.`;
  openModal("delete-modal");
}

function promptDeleteCategory(categoryId) {
  const cat = state.categories.find((c) => c.categoryId === categoryId);
  state.pendingDelete = { type: "category", id: categoryId };
  document.getElementById("delete-modal-message").textContent =
    `Delete category "${cat ? cat.name : categoryId}"? Categories with assigned tasks cannot be deleted.`;
  openModal("delete-modal");
}

function promptDeleteStatus(statusId) {
  const st = state.statuses.find((s) => s.statusId === statusId);
  state.pendingDelete = { type: "status", id: statusId };
  document.getElementById("delete-modal-message").textContent =
    `Delete status "${st ? st.name : statusId}"? Statuses currently used by tasks cannot be deleted.`;
  openModal("delete-modal");
}

async function handleConfirmDelete() {
  if (!state.pendingDelete) return;
  const { type, id } = state.pendingDelete;
  const btn = document.getElementById("btn-confirm-delete");
  btn.disabled = true;

  try {
    let res;
    if (type === "task") res = await api.deleteTask(id);
    if (type === "category") res = await api.deleteCategory(id);
    if (type === "status") res = await api.deleteStatus(id);

    closeModal("delete-modal");
    state.pendingDelete = null;
    showToast(res?.message || "Deleted successfully.", "success");
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
  } catch (err) {
    closeModal("delete-modal");
    showToast(err.message, "error", 5500);
  } finally {
    btn.disabled = false;
  }
}

function switchMetaTab(tab) {
  const isCat = tab === "categories";
  document.getElementById("tab-categories").classList.toggle("active", isCat);
  document.getElementById("tab-statuses").classList.toggle("active", !isCat);
  document.getElementById("panel-categories").classList.toggle("hidden", !isCat);
  document.getElementById("panel-statuses").classList.toggle("hidden", isCat);
}

function startEditCategory(categoryId) {
  const cat = state.categories.find((c) => c.categoryId === categoryId);
  if (!cat) return;
  document.getElementById("cat-id").value = String(cat.categoryId);
  document.getElementById("cat-name").value = cat.name;
  document.getElementById("cat-color").value = sanitizeHexColor(cat.colorHex, "#4F46E5");
  document.getElementById("cat-desc").value = cat.description || "";
  document.getElementById("btn-save-category").textContent = "Update";
  document.getElementById("btn-cancel-category").classList.remove("hidden");
}

function resetCategoryForm() {
  const form = document.getElementById("category-form");
  form.reset();
  document.getElementById("cat-id").value = "";
  document.getElementById("cat-color").value = "#4F46E5";
  document.getElementById("btn-save-category").textContent = "Add Category";
  document.getElementById("btn-cancel-category").classList.add("hidden");
  clearFormErrors(form, document.getElementById("category-form-error"));
}

async function handleCategorySubmit(e) {
  e.preventDefault();
  const form = e.currentTarget;
  const alertEl = document.getElementById("category-form-error");
  clearFormErrors(form, alertEl);

  const id = document.getElementById("cat-id").value;
  const payload = {
    name: document.getElementById("cat-name").value.trim(),
    colorHex: document.getElementById("cat-color").value,
    description: document.getElementById("cat-desc").value.trim() || null
  };

  try {
    const res = id
      ? await api.updateCategory(Number(id), payload)
      : await api.createCategory(payload);

    resetCategoryForm();
    showToast(res.message || "Category saved.", "success");
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
  } catch (err) {
    displayApiErrors(err, form, alertEl);
  }
}

function startEditStatus(statusId) {
  const st = state.statuses.find((s) => s.statusId === statusId);
  if (!st) return;
  document.getElementById("status-id").value = String(st.statusId);
  document.getElementById("status-name").value = st.name;
  document.getElementById("status-order").value = String(st.displayOrder);
  document.getElementById("status-color").value = sanitizeHexColor(st.colorHex, "#64748B");
  document.getElementById("status-desc").value = st.description || "";
  document.getElementById("status-completed").checked = Boolean(st.isCompletedState);
  document.getElementById("btn-save-status").textContent = "Update";
  document.getElementById("btn-cancel-status").classList.remove("hidden");
}

function resetStatusForm() {
  const form = document.getElementById("status-form");
  form.reset();
  document.getElementById("status-id").value = "";
  document.getElementById("status-order").value = "5";
  document.getElementById("status-color").value = "#64748B";
  document.getElementById("btn-save-status").textContent = "Add Status";
  document.getElementById("btn-cancel-status").classList.add("hidden");
  clearFormErrors(form, document.getElementById("status-form-error"));
}

async function handleStatusSubmit(e) {
  e.preventDefault();
  const form = e.currentTarget;
  const alertEl = document.getElementById("status-form-error");
  clearFormErrors(form, alertEl);

  const id = document.getElementById("status-id").value;
  const payload = {
    name: document.getElementById("status-name").value.trim(),
    displayOrder: Number(document.getElementById("status-order").value) || 0,
    colorHex: document.getElementById("status-color").value,
    description: document.getElementById("status-desc").value.trim() || null,
    isCompletedState: document.getElementById("status-completed").checked
  };

  try {
    const res = id
      ? await api.updateStatus(Number(id), payload)
      : await api.createStatus(payload);

    resetStatusForm();
    showToast(res.message || "Status saved.", "success");
    await Promise.all([loadMetadata(), loadDashboardSummary(), loadTasks()]);
  } catch (err) {
    displayApiErrors(err, form, alertEl);
  }
}

# Task & Work Item Management Portal

A full-stack **Task and Work Item Management Portal** built with **C# ASP.NET Core Web API (.NET 10)**, **Entity Framework Core**, **Microsoft SQL Server**, and a responsive **HTML5 / CSS3 / Vanilla JavaScript (Fetch API)** frontend dashboard.

---

## Key Features

- **Full CRUD Operations** for **Tasks**, **Categories**, and **Statuses** backed by Microsoft SQL Server.
- **Relational SQL Server Schema** with clustered primary keys, foreign key constraints (`ON DELETE NO ACTION`), unique constraints, check constraints, non-clustered covering indexes, SQL views (`vw_TaskDetails`, `vw_CategoryStatusSummary`), and stored procedures (`usp_GetTaskSummaryByStatus`, `usp_SearchAndFilterTasks`).
- **LINQ & Async/Await** across all EF Core queries: multi-field search, category/status/priority filtering, dynamic sorting (`dueDate`, `priority`, `title`, `category`, `status`, `createdAt`, `updatedAt`), and server-side grouping (`GroupBy` by Category, Status, or Priority).
- **Server-Side Validation & Exception Handling**: Data Annotation model validation + domain/foreign-key validation + global `ExceptionHandlingMiddleware` returning standardized JSON error envelopes (`400`, `404`, `409`, `500`, `503`).
- **Modern Responsive Dashboard**:
  - Live KPI summary cards & workflow status breakdown powered by `usp_GetTaskSummaryByStatus`
  - Search, category/status/priority filters, sorting, and LINQ grouping
  - Create, edit, view details, delete confirmation, and inline quick status updates
  - Integrated Category & Status management modal
  - Meaningful toast notifications and field-level form validation errors

---

## Project Structure

```text
├── README.md
├── .gitignore
├── database/
│   ├── 01_create_database_and_tables.sql
│   ├── 02_views_indexes_stored_procedures.sql
│   └── 03_seed_sample_data.sql
├── backend/
│   ├── TaskPortal.sln
│   └── TaskPortal.Api/
│       ├── TaskPortal.Api.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── Controllers/
│       │   ├── CategoriesController.cs
│       │   ├── StatusesController.cs
│       │   └── TasksController.cs
│       ├── Data/
│       │   ├── AppDbContext.cs
│       │   └── DbInitializer.cs
│       ├── DTOs/
│       │   ├── ApiResponse.cs
│       │   ├── CategoryDtos.cs
│       │   ├── StatusDtos.cs
│       │   └── TaskDtos.cs
│       ├── Exceptions/
│       │   ├── ConflictException.cs
│       │   ├── DomainValidationException.cs
│       │   └── NotFoundException.cs
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs
│       ├── Models/
│       │   ├── Category.cs
│       │   ├── WorkStatus.cs
│       │   └── WorkTask.cs
│       └── Services/
│           ├── Interfaces/
│           │   ├── ICategoryService.cs
│           │   ├── IStatusService.cs
│           │   └── ITaskService.cs
│           ├── CategoryService.cs
│           ├── StatusService.cs
│           └── TaskService.cs
└── frontend/
    ├── index.html
    ├── css/
    │   └── styles.css
    └── js/
        ├── api.js
        ├── ui.js
        └── app.js
```

---

## Prerequisites

1. **.NET 10 SDK** (10.0.x or later) — [Download .NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. **Microsoft SQL Server** (one of the following):
   - **SQL Server Developer Edition** (`localhost`) — default configuration
   - SQL Server Express (`localhost\SQLEXPRESS`)
   - SQL Server LocalDB (`(localdb)\mssqllocaldb`)
   - SQL Server in Docker
3. **SQL Server Management Studio (SSMS)** or **`sqlcmd`** CLI (optional, for running SQL scripts manually)
4. **Git** (2.x+)

---

## Step 1: Initialize the SQL Server Database

Run the three SQL scripts in order inside SSMS or via `sqlcmd`:

### Option A: Using `sqlcmd` (Windows PowerShell)

```powershell
# For SQL Server Developer Edition (default instance: localhost)
sqlcmd -S "localhost" -E -C -i .\database\01_create_database_and_tables.sql
sqlcmd -S "localhost" -E -C -i .\database\02_views_indexes_stored_procedures.sql
sqlcmd -S "localhost" -E -C -i .\database\03_seed_sample_data.sql
```

*(Replace `localhost` with `localhost\SQLEXPRESS` or `(localdb)\mssqllocaldb` if using another SQL Server instance.)*

### Option B: Automatic Initialization on API Startup

When the ASP.NET Core API starts, `DbInitializer.InitializeAsync` automatically ensures `TaskPortalDb`, its tables, views (`vw_TaskDetails`, `vw_CategoryStatusSummary`), stored procedures (`usp_GetTaskSummaryByStatus`, `usp_SearchAndFilterTasks`), and sample seed records exist if the database is empty.

---

## Step 2: Configure the SQL Server Connection String

Update `backend/TaskPortal.Api/appsettings.json` if your SQL Server instance differs from `localhost`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TaskPortalDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

Common connection string examples:
- **SQL Server Developer Edition (default):** `Server=localhost;Database=TaskPortalDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`
- **SQL Server LocalDB:** `Server=(localdb)\\mssqllocaldb;Database=TaskPortalDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`
- **SQL Server Express:** `Server=localhost\\SQLEXPRESS;Database=TaskPortalDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`
- **SQL Server with SQL Auth:** `Server=localhost,1433;Database=TaskPortalDb;User Id=sa;Password=YourStrongPassword!;TrustServerCertificate=True;MultipleActiveResultSets=true`

---

## Step 3: Build and Run the Backend API

```powershell
cd backend\TaskPortal.Api
dotnet restore
dotnet build
dotnet run
```

By default (from `Properties/launchSettings.json`), the API listens on:
- **HTTP:** `http://localhost:5000`
- **Swagger UI:** `http://localhost:5000/swagger`
- **Health Check:** `http://localhost:5000/api/health`

---

## Step 4: Open the Frontend Dashboard

### Option A: Served Directly by ASP.NET Core (Recommended)

`Program.cs` mounts the `frontend/` directory as static files on the API host. Once `dotnet run` is active, simply open:

- **`http://localhost:5000`**

### Option B: Standalone Static Server (Live Server / Python)

If you prefer serving `frontend/` separately:

```powershell
cd frontend
python -m http.server 5500
```

Then open **`http://localhost:5500`**. `frontend/js/api.js` automatically detects the port and sends Fetch API requests to `http://localhost:5000/api` (CORS is pre-configured in `appsettings.json` and `Program.cs`).

---

## REST API Endpoints

| Resource | Method | Endpoint | Description |
| :--- | :--- | :--- | :--- |
| Health | `GET` | `/api/health` | Verifies API and SQL Server connectivity |
| Tasks | `GET` | `/api/tasks` | List tasks with `search`, `categoryId`, `statusId`, `priority`, `sortBy`, `sortDir` |
| Tasks | `GET` | `/api/tasks/grouped` | Group tasks via LINQ (`groupBy=category\|status\|priority\|none`) |
| Tasks | `GET` | `/api/tasks/summary` | Dashboard KPIs via stored procedure `usp_GetTaskSummaryByStatus` |
| Tasks | `GET` | `/api/tasks/{id}` | Retrieve a single task by ID |
| Tasks | `POST` | `/api/tasks` | Create a new task |
| Tasks | `PUT` | `/api/tasks/{id}` | Update an existing task |
| Tasks | `PATCH` | `/api/tasks/{id}/status` | Quick-update a task's status |
| Tasks | `DELETE` | `/api/tasks/{id}` | Delete a task |
| Categories | `GET` | `/api/categories` | List all categories with task counts |
| Categories | `GET` | `/api/categories/{id}` | Get a category by ID |
| Categories | `POST` | `/api/categories` | Create a category |
| Categories | `PUT` | `/api/categories/{id}` | Update a category |
| Categories | `DELETE` | `/api/categories/{id}` | Delete a category (blocked with `409 Conflict` if tasks exist) |
| Statuses | `GET` | `/api/statuses` | List all statuses ordered by `DisplayOrder` |
| Statuses | `GET` | `/api/statuses/{id}` | Get a status by ID |
| Statuses | `POST` | `/api/statuses` | Create a status |
| Statuses | `PUT` | `/api/statuses/{id}` | Update a status |
| Statuses | `DELETE` | `/api/statuses/{id}` | Delete a status (blocked with `409 Conflict` if tasks exist) |

---

## Git Workflow Documentation (Feature Branches & Pull Requests)

This project follows a **GitHub Flow / Feature-Branch Workflow** so `main` always stays deployable and every change is peer-reviewed.

### 1. Branch Naming Conventions

- `main`: Production-ready, protected branch (direct pushes disabled).
- `develop`: Optional integration branch for staging multi-feature releases.
- `feature/<short-kebab-description>`: New features (e.g., `feature/task-grouping-linq`, `feature/category-crud-modal`).
- `bugfix/<short-kebab-description>`: Bug fixes (e.g., `bugfix/due-date-timezone-offset`).
- `docs/<short-kebab-description>`: Documentation updates (e.g., `docs/api-setup-guide`).

### 2. Initialize Repository & Push Baseline

```bash
git init
git branch -M main
git add .
git commit -m "chore: initialize Task & Work Item Management Portal"
git remote add origin <your-repository-url>
git push -u origin main
```

### 3. Feature Branch Workflow

1. **Sync `main` before starting new work:**
   ```bash
   git checkout main
   git pull origin main
   ```

2. **Create a dedicated feature branch:**
   ```bash
   git checkout -b feature/task-priority-filters
   ```

3. **Make incremental, focused commits (Conventional Commits):**
   ```bash
   git status
   git add backend/TaskPortal.Api/Services/TaskService.cs
   git commit -m "feat(api): add LINQ priority filtering and sorting"
   ```
   Recommended commit prefixes: `feat:`, `fix:`, `refactor:`, `docs:`, `test:`, `chore:`.

4. **Verify build & database scripts locally before pushing:**
   ```powershell
   cd backend\TaskPortal.Api
   dotnet build
   ```

5. **Rebase/sync with latest `main` and push the feature branch:**
   ```bash
   git fetch origin
   git rebase origin/main
   git push -u origin feature/task-priority-filters
   ```

### 4. Pull Request (PR) Process

1. Open a **Pull Request** from `feature/<name>` into `main` on GitHub / Azure DevOps / GitLab.
2. Fill in the **PR Description**:
   - **Summary:** What problem does this change solve?
   - **Changes Made:** Backend endpoints, SQL schema updates, frontend UI changes.
   - **Testing / Verification:** `dotnet build` output, API endpoints tested via Swagger/UI, SQL script verification.
3. **Code Review Checklist:**
   - [ ] `dotnet build` succeeds with zero errors or new warnings.
   - [ ] Async/await used on all EF Core and Fetch API calls.
   - [ ] Server-side validation and error handling preserved.
   - [ ] SQL changes are captured in `database/` scripts and remain idempotent.
   - [ ] No hardcoded secrets or sensitive connection credentials committed.
4. **Merge & Cleanup:**
   - Use **Squash and Merge** (or Merge Commit per team policy) once all checks pass and at least one reviewer approves.
   - Delete the remote and local feature branch after merge:
     ```bash
     git checkout main
     git pull origin main
     git branch -d feature/task-priority-filters
     ```
This repository uses feature branches and pull requests to manage project updates.
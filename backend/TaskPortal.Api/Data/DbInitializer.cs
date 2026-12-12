using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.Models;

namespace TaskPortal.Api.Data;

/// <summary>
/// Ensures database schema, SQL Server views/stored procedures, and initial sample records exist.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context, ILogger logger)
    {
        await context.Database.EnsureCreatedAsync();
        await EnsureDatabaseObjectsAsync(context, logger);
        await SeedSampleDataAsync(context, logger);
    }

    private static async Task EnsureDatabaseObjectsAsync(AppDbContext context, ILogger logger)
    {
        const string createTaskDetailsViewSql = """
            CREATE OR ALTER VIEW dbo.vw_TaskDetails
            AS
            SELECT
                t.TaskId,
                t.Title,
                t.Description,
                t.Priority,
                t.DueDate,
                t.EstimatedHours,
                t.Assignee,
                t.CategoryId,
                c.Name AS CategoryName,
                c.ColorHex AS CategoryColor,
                t.StatusId,
                s.Name AS StatusName,
                s.ColorHex AS StatusColor,
                s.DisplayOrder AS StatusDisplayOrder,
                s.IsCompletedState,
                CASE
                    WHEN t.DueDate IS NOT NULL AND t.DueDate < SYSUTCDATETIME() AND s.IsCompletedState = 0
                        THEN CAST(1 AS BIT)
                    ELSE CAST(0 AS BIT)
                END AS IsOverdue,
                t.CreatedAt,
                t.UpdatedAt
            FROM dbo.Tasks AS t
            INNER JOIN dbo.Categories AS c ON t.CategoryId = c.CategoryId
            INNER JOIN dbo.Statuses   AS s ON t.StatusId   = s.StatusId;
            """;

        const string createCategoryStatusViewSql = """
            CREATE OR ALTER VIEW dbo.vw_CategoryStatusSummary
            AS
            SELECT
                c.CategoryId,
                c.Name AS CategoryName,
                s.StatusId,
                s.Name AS StatusName,
                s.DisplayOrder,
                COUNT(t.TaskId) AS TaskCount,
                ISNULL(SUM(t.EstimatedHours), 0) AS TotalEstimatedHours
            FROM dbo.Categories AS c
            CROSS JOIN dbo.Statuses AS s
            LEFT JOIN dbo.Tasks AS t
                ON t.CategoryId = c.CategoryId
               AND t.StatusId   = s.StatusId
            GROUP BY
                c.CategoryId,
                c.Name,
                s.StatusId,
                s.Name,
                s.DisplayOrder;
            """;

        const string createSummaryProcSql = """
            CREATE OR ALTER PROCEDURE dbo.usp_GetTaskSummaryByStatus
            AS
            BEGIN
                SET NOCOUNT ON;

                SELECT
                    s.StatusId,
                    s.Name AS StatusName,
                    s.ColorHex,
                    s.DisplayOrder,
                    s.IsCompletedState,
                    COUNT(t.TaskId) AS TaskCount,
                    CAST(ISNULL(SUM(t.EstimatedHours), 0) AS DECIMAL(10, 2)) AS TotalEstimatedHours,
                    SUM(
                        CASE
                            WHEN t.TaskId IS NOT NULL
                             AND t.DueDate IS NOT NULL
                             AND t.DueDate < SYSUTCDATETIME()
                             AND s.IsCompletedState = 0
                            THEN 1
                            ELSE 0
                        END
                    ) AS OverdueCount
                FROM dbo.Statuses AS s
                LEFT JOIN dbo.Tasks AS t ON t.StatusId = s.StatusId
                GROUP BY
                    s.StatusId,
                    s.Name,
                    s.ColorHex,
                    s.DisplayOrder,
                    s.IsCompletedState
                ORDER BY
                    s.DisplayOrder ASC,
                    s.Name ASC;
            END;
            """;

        const string createSearchProcSql = """
            CREATE OR ALTER PROCEDURE dbo.usp_SearchAndFilterTasks
                @SearchTerm NVARCHAR(200) = NULL,
                @CategoryId INT = NULL,
                @StatusId   INT = NULL,
                @Priority   NVARCHAR(20) = NULL
            AS
            BEGIN
                SET NOCOUNT ON;

                SELECT
                    v.TaskId,
                    v.Title,
                    v.Description,
                    v.Priority,
                    v.DueDate,
                    v.EstimatedHours,
                    v.Assignee,
                    v.CategoryId,
                    v.CategoryName,
                    v.CategoryColor,
                    v.StatusId,
                    v.StatusName,
                    v.StatusColor,
                    v.IsCompletedState,
                    v.IsOverdue,
                    v.CreatedAt,
                    v.UpdatedAt
                FROM dbo.vw_TaskDetails AS v
                WHERE
                    (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
                    AND (@StatusId IS NULL OR v.StatusId = @StatusId)
                    AND (@Priority IS NULL OR v.Priority = @Priority)
                    AND (
                        @SearchTerm IS NULL
                        OR LTRIM(RTRIM(@SearchTerm)) = N''
                        OR v.Title LIKE N'%' + @SearchTerm + N'%'
                        OR v.Description LIKE N'%' + @SearchTerm + N'%'
                        OR v.Assignee LIKE N'%' + @SearchTerm + N'%'
                        OR v.CategoryName LIKE N'%' + @SearchTerm + N'%'
                        OR v.StatusName LIKE N'%' + @SearchTerm + N'%'
                    )
                ORDER BY
                    CASE v.Priority
                        WHEN N'Critical' THEN 1
                        WHEN N'High'     THEN 2
                        WHEN N'Medium'   THEN 3
                        WHEN N'Low'      THEN 4
                        ELSE 5
                    END ASC,
                    v.DueDate ASC,
                    v.TaskId DESC;
            END;
            """;

        await context.Database.ExecuteSqlRawAsync(createTaskDetailsViewSql);
        await context.Database.ExecuteSqlRawAsync(createCategoryStatusViewSql);
        await context.Database.ExecuteSqlRawAsync(createSummaryProcSql);
        await context.Database.ExecuteSqlRawAsync(createSearchProcSql);

        logger.LogInformation("Verified SQL Server views and stored procedures in TaskPortalDb.");
    }

    private static async Task SeedSampleDataAsync(AppDbContext context, ILogger logger)
    {
        if (!await context.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new() { Name = "Engineering", Description = "Backend services, APIs, database migrations, and core architecture.", ColorHex = "#4F46E5" },
                new() { Name = "Design & UX", Description = "UI prototypes, design tokens, accessibility, and user flows.", ColorHex = "#EC4899" },
                new() { Name = "QA & Testing", Description = "Integration tests, regression suites, and release verification.", ColorHex = "#10B981" },
                new() { Name = "DevOps & Cloud", Description = "CI/CD pipelines, monitoring, containers, and SQL Server hosting.", ColorHex = "#F59E0B" },
                new() { Name = "Documentation", Description = "Runbooks, API specs, onboarding guides, and architecture notes.", ColorHex = "#06B6D4" }
            };
            await context.Categories.AddRangeAsync(categories);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} default categories.", categories.Count);
        }

        if (!await context.Statuses.AnyAsync())
        {
            var statuses = new List<WorkStatus>
            {
                new() { Name = "Backlog", Description = "Triaged work items scheduled for upcoming sprints.", DisplayOrder = 1, ColorHex = "#64748B", IsCompletedState = false },
                new() { Name = "In Progress", Description = "Work items actively under implementation.", DisplayOrder = 2, ColorHex = "#2563EB", IsCompletedState = false },
                new() { Name = "In Review", Description = "Pull request submitted and awaiting peer review or QA.", DisplayOrder = 3, ColorHex = "#D97706", IsCompletedState = false },
                new() { Name = "Done", Description = "Verified, merged, and completed work items.", DisplayOrder = 4, ColorHex = "#059669", IsCompletedState = true }
            };
            await context.Statuses.AddRangeAsync(statuses);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} default statuses.", statuses.Count);
        }

        if (!await context.Tasks.AnyAsync())
        {
            var catMap = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.CategoryId);
            var statusMap = await context.Statuses.ToDictionaryAsync(s => s.Name, s => s.StatusId);
            var now = DateTime.UtcNow;

            var tasks = new List<WorkTask>
            {
                new()
                {
                    Title = "Implement JWT Refresh Token Rotation",
                    Description = "Add secure sliding refresh token rotation with revocation list persistence in SQL Server.",
                    Priority = "Critical",
                    DueDate = now.AddDays(-1),
                    EstimatedHours = 12.00m,
                    Assignee = "Aarav Sharma",
                    CategoryId = catMap["Engineering"],
                    StatusId = statusMap["In Progress"],
                    CreatedAt = now.AddDays(-4),
                    UpdatedAt = now.AddHours(-3)
                },
                new()
                {
                    Title = "Optimize Task Search Composite Indexes",
                    Description = "Review SQL Server execution plans for vw_TaskDetails and tune non-clustered covering indexes.",
                    Priority = "High",
                    DueDate = now.AddDays(2),
                    EstimatedHours = 6.50m,
                    Assignee = "Priya Nair",
                    CategoryId = catMap["Engineering"],
                    StatusId = statusMap["In Review"],
                    CreatedAt = now.AddDays(-3),
                    UpdatedAt = now.AddHours(-6)
                },
                new()
                {
                    Title = "Design Responsive Kanban & Grouped List View",
                    Description = "Create clean spacing, accessible contrast ratios, and mobile breakpoints for grouped task cards.",
                    Priority = "High",
                    DueDate = now.AddDays(3),
                    EstimatedHours = 8.00m,
                    Assignee = "Meera Iyer",
                    CategoryId = catMap["Design & UX"],
                    StatusId = statusMap["In Progress"],
                    CreatedAt = now.AddDays(-2),
                    UpdatedAt = now.AddHours(-1)
                },
                new()
                {
                    Title = "Automate Regression Suite for Tasks API",
                    Description = "Cover CRUD endpoints, validation errors (400), conflict checks (409), and LINQ sorting.",
                    Priority = "Medium",
                    DueDate = now.AddDays(5),
                    EstimatedHours = 10.00m,
                    Assignee = "Karthik Raja",
                    CategoryId = catMap["QA & Testing"],
                    StatusId = statusMap["Backlog"],
                    CreatedAt = now.AddDays(-2),
                    UpdatedAt = now.AddDays(-1)
                },
                new()
                {
                    Title = "Configure GitHub Actions Build & Lint Workflow",
                    Description = "Run dotnet restore, dotnet build, and SQL script syntax checks on every pull request.",
                    Priority = "High",
                    DueDate = now.AddDays(1),
                    EstimatedHours = 4.00m,
                    Assignee = "Divya Menon",
                    CategoryId = catMap["DevOps & Cloud"],
                    StatusId = statusMap["Done"],
                    CreatedAt = now.AddDays(-6),
                    UpdatedAt = now.AddDays(-1)
                },
                new()
                {
                    Title = "Document Git Feature Branch & PR Guidelines",
                    Description = "Publish branching model, commit conventions, and PR review checklist in README.md.",
                    Priority = "Low",
                    DueDate = now.AddDays(7),
                    EstimatedHours = 2.50m,
                    Assignee = "Rohan Kulkarni",
                    CategoryId = catMap["Documentation"],
                    StatusId = statusMap["Done"],
                    CreatedAt = now.AddDays(-5),
                    UpdatedAt = now.AddDays(-2)
                },
                new()
                {
                    Title = "Build Global Exception Handling Middleware",
                    Description = "Standardize JSON error payloads for DbUpdateException, NotFoundException, and validation.",
                    Priority = "Critical",
                    DueDate = now.AddDays(-2),
                    EstimatedHours = 5.00m,
                    Assignee = "Aarav Sharma",
                    CategoryId = catMap["Engineering"],
                    StatusId = statusMap["In Review"],
                    CreatedAt = now.AddDays(-4),
                    UpdatedAt = now.AddHours(-5)
                },
                new()
                {
                    Title = "Accessibility Audit for Modal Dialogs",
                    Description = "Verify keyboard focus trapping, Escape key handling, and ARIA labels across task forms.",
                    Priority = "Medium",
                    DueDate = now.AddDays(6),
                    EstimatedHours = 4.50m,
                    Assignee = "Meera Iyer",
                    CategoryId = catMap["Design & UX"],
                    StatusId = statusMap["Backlog"],
                    CreatedAt = now.AddDays(-1),
                    UpdatedAt = now.AddHours(-12)
                },
                new()
                {
                    Title = "Load Test Stored Procedure usp_SearchAndFilterTasks",
                    Description = "Benchmark stored procedure latency with 50,000 synthetic task rows under concurrent reads.",
                    Priority = "Medium",
                    DueDate = now.AddDays(9),
                    EstimatedHours = 7.00m,
                    Assignee = "Karthik Raja",
                    CategoryId = catMap["QA & Testing"],
                    StatusId = statusMap["Backlog"],
                    CreatedAt = now.AddDays(-1),
                    UpdatedAt = now.AddHours(-10)
                },
                new()
                {
                    Title = "Set Up SQL Server Automated Daily Backups",
                    Description = "Configure scheduled full backups and transaction log retention policy for TaskPortalDb.",
                    Priority = "High",
                    DueDate = now.AddDays(4),
                    EstimatedHours = 3.50m,
                    Assignee = "Divya Menon",
                    CategoryId = catMap["DevOps & Cloud"],
                    StatusId = statusMap["In Progress"],
                    CreatedAt = now.AddDays(-3),
                    UpdatedAt = now.AddHours(-2)
                }
            };

            await context.Tasks.AddRangeAsync(tasks);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} sample tasks.", tasks.Count);
        }
    }
}

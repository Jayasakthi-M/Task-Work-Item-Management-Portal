/* ============================================================================
   03_seed_sample_data.sql
   Idempotently seeds sample Categories, Statuses, and Tasks.
   ============================================================================ */

USE TaskPortalDb;
GO

/* ----------------------------------------------------------------------------
   Seed Categories
   ---------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Engineering')
    INSERT INTO dbo.Categories (Name, Description, ColorHex)
    VALUES (N'Engineering', N'Backend services, APIs, database migrations, and core architecture.', '#4F46E5');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Design & UX')
    INSERT INTO dbo.Categories (Name, Description, ColorHex)
    VALUES (N'Design & UX', N'UI prototypes, design tokens, accessibility, and user flows.', '#EC4899');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'QA & Testing')
    INSERT INTO dbo.Categories (Name, Description, ColorHex)
    VALUES (N'QA & Testing', N'Integration tests, regression suites, and release verification.', '#10B981');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'DevOps & Cloud')
    INSERT INTO dbo.Categories (Name, Description, ColorHex)
    VALUES (N'DevOps & Cloud', N'CI/CD pipelines, monitoring, containers, and SQL Server hosting.', '#F59E0B');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Documentation')
    INSERT INTO dbo.Categories (Name, Description, ColorHex)
    VALUES (N'Documentation', N'Runbooks, API specs, onboarding guides, and architecture notes.', '#06B6D4');
GO

/* ----------------------------------------------------------------------------
   Seed Statuses
   ---------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Statuses WHERE Name = N'Backlog')
    INSERT INTO dbo.Statuses (Name, Description, DisplayOrder, ColorHex, IsCompletedState)
    VALUES (N'Backlog', N'Triaged work items scheduled for upcoming sprints.', 1, '#64748B', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Statuses WHERE Name = N'In Progress')
    INSERT INTO dbo.Statuses (Name, Description, DisplayOrder, ColorHex, IsCompletedState)
    VALUES (N'In Progress', N'Work items actively under implementation.', 2, '#2563EB', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Statuses WHERE Name = N'In Review')
    INSERT INTO dbo.Statuses (Name, Description, DisplayOrder, ColorHex, IsCompletedState)
    VALUES (N'In Review', N'Pull request submitted and awaiting peer review or QA.', 3, '#D97706', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Statuses WHERE Name = N'Done')
    INSERT INTO dbo.Statuses (Name, Description, DisplayOrder, ColorHex, IsCompletedState)
    VALUES (N'Done', N'Verified, merged, and completed work items.', 4, '#059669', 1);
GO

/* ----------------------------------------------------------------------------
   Seed Sample Tasks (only when dbo.Tasks is empty)
   ---------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Tasks)
BEGIN
    DECLARE @CatEng   INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE Name = N'Engineering');
    DECLARE @CatUx    INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE Name = N'Design & UX');
    DECLARE @CatQa    INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE Name = N'QA & Testing');
    DECLARE @CatOps   INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE Name = N'DevOps & Cloud');
    DECLARE @CatDoc   INT = (SELECT TOP 1 CategoryId FROM dbo.Categories WHERE Name = N'Documentation');

    DECLARE @StBacklog    INT = (SELECT TOP 1 StatusId FROM dbo.Statuses WHERE Name = N'Backlog');
    DECLARE @StInProgress INT = (SELECT TOP 1 StatusId FROM dbo.Statuses WHERE Name = N'In Progress');
    DECLARE @StInReview   INT = (SELECT TOP 1 StatusId FROM dbo.Statuses WHERE Name = N'In Review');
    DECLARE @StDone       INT = (SELECT TOP 1 StatusId FROM dbo.Statuses WHERE Name = N'Done');

    INSERT INTO dbo.Tasks (Title, Description, Priority, DueDate, EstimatedHours, Assignee, CategoryId, StatusId)
    VALUES
    (N'Implement JWT Refresh Token Rotation',
     N'Add secure sliding refresh token rotation with revocation list persistence in SQL Server.',
     N'Critical', DATEADD(DAY, -1, SYSUTCDATETIME()), 12.00, N'Aarav Sharma', @CatEng, @StInProgress),

    (N'Optimize Task Search Composite Indexes',
     N'Review SQL Server execution plans for vw_TaskDetails and tune non-clustered covering indexes.',
     N'High', DATEADD(DAY, 2, SYSUTCDATETIME()), 6.50, N'Priya Nair', @CatEng, @StInReview),

    (N'Design Responsive Kanban & Grouped List View',
     N'Create clean spacing, accessible contrast ratios, and mobile breakpoints for grouped task cards.',
     N'High', DATEADD(DAY, 3, SYSUTCDATETIME()), 8.00, N'Meera Iyer', @CatUx, @StInProgress),

    (N'Automate Regression Suite for Tasks API',
     N'Cover CRUD endpoints, validation errors (400), conflict checks (409), and LINQ sorting.',
     N'Medium', DATEADD(DAY, 5, SYSUTCDATETIME()), 10.00, N'Karthik Raja', @CatQa, @StBacklog),

    (N'Configure GitHub Actions Build & Lint Workflow',
     N'Run dotnet restore, dotnet build, and SQL script syntax checks on every pull request.',
     N'High', DATEADD(DAY, 1, SYSUTCDATETIME()), 4.00, N'Divya Menon', @CatOps, @StDone),

    (N'Document Git Feature Branch & PR Guidelines',
     N'Publish branching model, commit conventions, and PR review checklist in README.md.',
     N'Low', DATEADD(DAY, 7, SYSUTCDATETIME()), 2.50, N'Rohan Kulkarni', @CatDoc, @StDone),

    (N'Build Global Exception Handling Middleware',
     N'Standardize RFC-compliant JSON error payloads for DbUpdateException, NotFoundException, and validation.',
     N'Critical', DATEADD(DAY, -2, SYSUTCDATETIME()), 5.00, N'Aarav Sharma', @CatEng, @StInReview),

    (N'Accessibility Audit for Modal Dialogs',
     N'Verify keyboard focus trapping, Escape key handling, and ARIA labels across task forms.',
     N'Medium', DATEADD(DAY, 6, SYSUTCDATETIME()), 4.50, N'Meera Iyer', @CatUx, @StBacklog),

    (N'Load Test Stored Procedure usp_SearchAndFilterTasks',
     N'Benchmark stored procedure latency with 50,000 synthetic task rows under concurrent reads.',
     N'Medium', DATEADD(DAY, 9, SYSUTCDATETIME()), 7.00, N'Karthik Raja', @CatQa, @StBacklog),

    (N'Set Up SQL Server Automated Daily Backups',
     N'Configure scheduled full backups and transaction log retention policy for TaskPortalDb.',
     N'High', DATEADD(DAY, 4, SYSUTCDATETIME()), 3.50, N'Divya Menon', @CatOps, @StInProgress);
END;
GO

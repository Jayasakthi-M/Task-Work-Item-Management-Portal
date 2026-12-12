/* ============================================================================
   02_views_indexes_stored_procedures.sql
   Creates non-clustered indexes, relational SQL views with JOINs,
   and stored procedures for reporting and filtered task queries.
   ============================================================================ */

USE TaskPortalDb;
GO

/* ----------------------------------------------------------------------------
   Indexes on dbo.Tasks for join, filter, and sort performance
   ---------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_CategoryId' AND object_id = OBJECT_ID(N'dbo.Tasks'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_CategoryId ON dbo.Tasks (CategoryId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_StatusId' AND object_id = OBJECT_ID(N'dbo.Tasks'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_StatusId ON dbo.Tasks (StatusId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_Priority_DueDate' AND object_id = OBJECT_ID(N'dbo.Tasks'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_Priority_DueDate
        ON dbo.Tasks (Priority, DueDate)
        INCLUDE (Title, CategoryId, StatusId, Assignee);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_Category_Status_DueDate' AND object_id = OBJECT_ID(N'dbo.Tasks'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_Category_Status_DueDate
        ON dbo.Tasks (CategoryId, StatusId, DueDate);
END;
GO

/* ----------------------------------------------------------------------------
   View: dbo.vw_TaskDetails
   Multi-table INNER JOIN returning enriched task records with category/status.
   ---------------------------------------------------------------------------- */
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
GO

/* ----------------------------------------------------------------------------
   View: dbo.vw_CategoryStatusSummary
   Aggregated breakdown of task counts and hours across Categories & Statuses.
   ---------------------------------------------------------------------------- */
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
GO

/* ----------------------------------------------------------------------------
   Stored Procedure: dbo.usp_GetTaskSummaryByStatus
   Returns task counts, estimated hours, and overdue counts per workflow status.
   ---------------------------------------------------------------------------- */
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
GO

/* ----------------------------------------------------------------------------
   Stored Procedure: dbo.usp_SearchAndFilterTasks
   Filters tasks dynamically using JOINs across Tasks, Categories, and Statuses.
   ---------------------------------------------------------------------------- */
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
GO

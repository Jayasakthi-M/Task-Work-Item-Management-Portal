/* ============================================================================
   01_create_database_and_tables.sql
   Initializes the TaskPortalDb database and core relational tables with
   primary keys, foreign keys, unique constraints, and check constraints.
   ============================================================================ */

IF DB_ID(N'TaskPortalDb') IS NULL
BEGIN
    CREATE DATABASE TaskPortalDb;
END;
GO

USE TaskPortalDb;
GO

/* ----------------------------------------------------------------------------
   Table: dbo.Categories
   ---------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId  INT            IDENTITY(1,1) NOT NULL,
        Name        NVARCHAR(100)  NOT NULL,
        Description NVARCHAR(500)  NULL,
        ColorHex    VARCHAR(7)     NOT NULL CONSTRAINT DF_Categories_ColorHex DEFAULT ('#4F46E5'),
        CreatedAt   DATETIME2(0)   NOT NULL CONSTRAINT DF_Categories_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_Categories PRIMARY KEY CLUSTERED (CategoryId),
        CONSTRAINT UQ_Categories_Name UNIQUE (Name),
        CONSTRAINT CK_Categories_ColorHex CHECK (ColorHex LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]')
    );
END;
GO

/* ----------------------------------------------------------------------------
   Table: dbo.Statuses
   ---------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Statuses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Statuses
    (
        StatusId         INT            IDENTITY(1,1) NOT NULL,
        Name             NVARCHAR(50)   NOT NULL,
        Description      NVARCHAR(250)  NULL,
        DisplayOrder     INT            NOT NULL CONSTRAINT DF_Statuses_DisplayOrder DEFAULT (0),
        ColorHex         VARCHAR(7)     NOT NULL CONSTRAINT DF_Statuses_ColorHex DEFAULT ('#64748B'),
        IsCompletedState BIT            NOT NULL CONSTRAINT DF_Statuses_IsCompletedState DEFAULT (0),
        CreatedAt        DATETIME2(0)   NOT NULL CONSTRAINT DF_Statuses_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_Statuses PRIMARY KEY CLUSTERED (StatusId),
        CONSTRAINT UQ_Statuses_Name UNIQUE (Name),
        CONSTRAINT CK_Statuses_ColorHex CHECK (ColorHex LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]')
    );
END;
GO

/* ----------------------------------------------------------------------------
   Table: dbo.Tasks
   ---------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Tasks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tasks
    (
        TaskId         INT             IDENTITY(1,1) NOT NULL,
        Title          NVARCHAR(200)   NOT NULL,
        Description    NVARCHAR(2000)  NULL,
        Priority       NVARCHAR(20)    NOT NULL CONSTRAINT DF_Tasks_Priority DEFAULT (N'Medium'),
        DueDate        DATETIME2(0)    NULL,
        EstimatedHours DECIMAL(6,2)    NULL,
        Assignee       NVARCHAR(120)   NULL,
        CategoryId     INT             NOT NULL,
        StatusId       INT             NOT NULL,
        CreatedAt      DATETIME2(0)    NOT NULL CONSTRAINT DF_Tasks_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt      DATETIME2(0)    NOT NULL CONSTRAINT DF_Tasks_UpdatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_Tasks PRIMARY KEY CLUSTERED (TaskId),
        CONSTRAINT FK_Tasks_Categories FOREIGN KEY (CategoryId)
            REFERENCES dbo.Categories(CategoryId) ON DELETE NO ACTION,
        CONSTRAINT FK_Tasks_Statuses FOREIGN KEY (StatusId)
            REFERENCES dbo.Statuses(StatusId) ON DELETE NO ACTION,
        CONSTRAINT CK_Tasks_Priority CHECK (Priority IN (N'Low', N'Medium', N'High', N'Critical')),
        CONSTRAINT CK_Tasks_EstimatedHours CHECK (EstimatedHours IS NULL OR EstimatedHours >= 0)
    );
END;
GO

-- Drop old tables if they exist to apply the new schema
IF OBJECT_ID('dbo.TutorialProgress', 'U') IS NOT NULL DROP TABLE dbo.TutorialProgress;
IF OBJECT_ID('dbo.Tutorials', 'U') IS NOT NULL DROP TABLE dbo.Tutorials;
IF OBJECT_ID('dbo.TutorialCategories', 'U') IS NOT NULL DROP TABLE dbo.TutorialCategories;
IF OBJECT_ID('dbo.TutorialSectionProgress', 'U') IS NOT NULL DROP TABLE dbo.TutorialSectionProgress;
IF OBJECT_ID('dbo.TutorialSections', 'U') IS NOT NULL DROP TABLE dbo.TutorialSections;

-- 1. Create Tutorial Series/Course Table
CREATE TABLE dbo.Tutorials (
    TutorialId INT IDENTITY(1,1) NOT NULL,
    Title NVARCHAR(255) NOT NULL,
    Description NVARCHAR(1000) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Tutorials_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT PK_Tutorials PRIMARY KEY CLUSTERED (TutorialId)
);

-- 2. Create Tutorial Sections Table (each representing a video step/topic)
CREATE TABLE dbo.TutorialSections (
    SectionId INT IDENTITY(1,1) NOT NULL,
    TutorialId INT NOT NULL,
    Title NVARCHAR(255) NOT NULL,
    Content NVARCHAR(MAX) NULL, -- Markdown text instructions/details
    ThumbnailUrl NVARCHAR(2048) NULL, -- Public link for thumbnail image
    ThumbnailStorageKey NVARCHAR(500) NULL, -- Cloud key for thumbnail file deletion
    VideoUrl NVARCHAR(2048) NULL, -- Streaming video URL
    VideoStorageKey NVARCHAR(500) NULL, -- Cloud key for video file deletion
    SequenceOrder INT NOT NULL CONSTRAINT DF_TutorialSections_Order DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_TutorialSections_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT PK_TutorialSections PRIMARY KEY CLUSTERED (SectionId),
    CONSTRAINT FK_TutorialSections_Tutorials FOREIGN KEY (TutorialId) REFERENCES dbo.Tutorials (TutorialId) ON DELETE CASCADE
);

CREATE NONCLUSTERED INDEX IX_TutorialSections_TutorialId ON dbo.TutorialSections (TutorialId);

-- 3. Create Tutorial Section Progress Table (tracks progress per section)
CREATE TABLE dbo.TutorialSectionProgress (
    ProgressId INT IDENTITY(1,1) NOT NULL,
    SectionId INT NOT NULL,
    UserId NVARCHAR(450) NOT NULL,
    IsCompleted BIT NOT NULL CONSTRAINT DF_TutorialSectionProgress_IsCompleted DEFAULT 0,
    LastWatchedPositionSeconds INT NOT NULL CONSTRAINT DF_TutorialSectionProgress_LastWatchedPosition DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_TutorialSectionProgress_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT PK_TutorialSectionProgress PRIMARY KEY CLUSTERED (ProgressId),
    CONSTRAINT FK_TutorialSectionProgress_Sections FOREIGN KEY (SectionId) REFERENCES dbo.TutorialSections (SectionId) ON DELETE CASCADE
);

CREATE UNIQUE NONCLUSTERED INDEX UX_TutorialSectionProgress_User_Section ON dbo.TutorialSectionProgress (UserId, SectionId);

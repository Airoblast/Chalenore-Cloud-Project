-- 1. Create MenuItems Table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[MenuItems]') AND type = 'U')
BEGIN
    CREATE TABLE [dbo].[MenuItems](
        [MenuItemID] [bigint] IDENTITY(1,1) NOT NULL,
        [Title] [varchar](100) NOT NULL,
        [Route] [varchar](255) NULL,
        [Icon] [varchar](100) NULL,
        [ParentID] [bigint] NULL,
        [DisplayOrder] [int] NOT NULL DEFAULT 0,
        CONSTRAINT [PK_MenuItems] PRIMARY KEY CLUSTERED ([MenuItemID] ASC)
    );

    ALTER TABLE [dbo].[MenuItems] ADD CONSTRAINT [FK_MenuItems_Parent] FOREIGN KEY([ParentID])
    REFERENCES [dbo].[MenuItems] ([MenuItemID]);
END;
GO

-- 2. Create MenuRoles Mapping Table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[MenuRoles]') AND type = 'U')
BEGIN
    CREATE TABLE [dbo].[MenuRoles](
        [MenuRoleID] [bigint] IDENTITY(1,1) NOT NULL,
        [MenuItemID] [bigint] NOT NULL,
        [Role] [varchar](50) NOT NULL,
        CONSTRAINT [PK_MenuRoles] PRIMARY KEY CLUSTERED ([MenuRoleID] ASC)
    );

    ALTER TABLE [dbo].[MenuRoles] ADD CONSTRAINT [FK_MenuRoles_MenuItems] FOREIGN KEY([MenuItemID])
    REFERENCES [dbo].[MenuItems] ([MenuItemID]) ON DELETE CASCADE;
    
    CREATE UNIQUE INDEX IX_MenuRoles_Role_Menu ON [dbo].[MenuRoles] ([Role], [MenuItemID]);
END;
GO

-- 3. Create ReportRoles Mapping Table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ReportRoles]') AND type = 'U')
BEGIN
    CREATE TABLE [dbo].[ReportRoles](
        [ReportRoleID] [bigint] IDENTITY(1,1) NOT NULL,
        [ReportID] [bigint] NOT NULL,
        [Role] [varchar](50) NOT NULL,
        CONSTRAINT [PK_ReportRoles] PRIMARY KEY CLUSTERED ([ReportRoleID] ASC)
    );

    ALTER TABLE [dbo].[ReportRoles] ADD CONSTRAINT [FK_ReportRoles_Reports] FOREIGN KEY([ReportID])
    REFERENCES [dbo].[Reports] ([ReportID]) ON DELETE CASCADE;
    
    CREATE UNIQUE INDEX IX_ReportRoles_Role_Report ON [dbo].[ReportRoles] ([Role], [ReportID]);
END;
GO

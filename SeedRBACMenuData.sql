-- RBAC Data Seeding Script
-- This seeds default Menu Items, Menu Roles, and Report Roles.

-- Disable Foreign Key Constraints temporarily to allow truncate/clean delete
ALTER TABLE [dbo].[MenuRoles] DROP CONSTRAINT [FK_MenuRoles_MenuItems];
ALTER TABLE [dbo].[MenuItems] DROP CONSTRAINT [FK_MenuItems_Parent];

TRUNCATE TABLE [dbo].[MenuRoles];
TRUNCATE TABLE [dbo].[MenuItems];
TRUNCATE TABLE [dbo].[ReportRoles];

-- Re-enable constraints
ALTER TABLE [dbo].[MenuItems] ADD CONSTRAINT [FK_MenuItems_Parent] FOREIGN KEY([ParentID]) REFERENCES [dbo].[MenuItems] ([MenuItemID]);
ALTER TABLE [dbo].[MenuRoles] ADD CONSTRAINT [FK_MenuRoles_MenuItems] FOREIGN KEY([MenuItemID]) REFERENCES [dbo].[MenuItems] ([MenuItemID]) ON DELETE CASCADE;

-- Insert Menu Items (and track identities using a temp table or variable lookup)
-- We will insert them with explicit identity insert or map them carefully.
SET IDENTITY_INSERT [dbo].[MenuItems] ON;

-- 1. Root Menus
INSERT INTO [dbo].[MenuItems] (MenuItemID, Title, Route, Icon, ParentID, DisplayOrder) VALUES
(1, 'Home', '/', 'home', NULL, 1),
(2, 'Previous Month', '/PreviousMonth', 'first_page', NULL, 2),
(3, 'Admin', NULL, 'admin_panel_settings', NULL, 3),
(4, 'Application', NULL, 'folder', NULL, 4),
(5, 'Reports', NULL, 'analytics', NULL, 5),
(6, 'Tutorials', '/tutorials', 'help_center', NULL, 6);

-- 2. Admin Sub-menus
INSERT INTO [dbo].[MenuItems] (MenuItemID, Title, Route, Icon, ParentID, DisplayOrder) VALUES
(10, 'View Users', '/Admin/Users', 'verified_user', 3, 1),
(11, 'Create User', '/Admin/CreateUser', 'person_add', 3, 2),
(12, 'View Rules', '/rules-engine', 'rule', 3, 3),
(13, 'Commissions', '/Admin/Commissions', 'paid', 3, 4),
(14, 'Manage Tutorials', '/admin/tutorials', 'school', 3, 5),
(15, 'RBAC Management', '/Admin/RBAC', 'security', 3, 6),
(16, 'Manage Menus', '/Admin/MenuItems', 'menu_open', 3, 7);

-- 3. Application Sub-menus
INSERT INTO [dbo].[MenuItems] (MenuItemID, Title, Route, Icon, ParentID, DisplayOrder) VALUES
(20, 'Create New Application', '/new-application', 'add_circle_outline', 4, 1),
(21, 'View Inprogress', '/applications/inprogress', 'hourglass_empty', 4, 2),
(22, 'Applications History', '/applications/history', 'history', 4, 3),
(23, 'Reassign Deals', '/reassign-applications', 'swap_horiz', 4, 4),
(24, 'Dealer Monitoring', '/Rep/Monitoring', 'monitor', 4, 5);

-- 4. Reports Sub-menus
INSERT INTO [dbo].[MenuItems] (MenuItemID, Title, Route, Icon, ParentID, DisplayOrder) VALUES
(30, 'Dynamic Reports', '/DynamicReports', 'assessment', 5, 1);

SET IDENTITY_INSERT [dbo].[MenuItems] OFF;

-- Seed MenuRoles Mappings
-- Admin Role gets everything
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role)
SELECT MenuItemID, 'Admin' FROM [dbo].[MenuItems];

-- Support Role gets everything EXCEPT Create User, View Rules, Commissions, Manage Tutorials, Manage Menus
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role)
SELECT MenuItemID, 'Support' FROM [dbo].[MenuItems]
WHERE MenuItemID NOT IN (11, 12, 13, 14, 16);

-- Rep Role gets Home, Previous Month, Application Group + Children (including Applications History), Reports Group + Dynamic Reports, Tutorials
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role) VALUES
(1, 'Rep'), (2, 'Rep'), (4, 'Rep'), (5, 'Rep'), (6, 'Rep'),
(20, 'Rep'), (21, 'Rep'), (22, 'Rep'), (23, 'Rep'), (24, 'Rep'),
(30, 'Rep');

-- Referrer Role gets Home, Previous Month, Tutorials
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role) VALUES
(1, 'Referrer'), (2, 'Referrer'), (6, 'Referrer');

-- Dealer Role gets Home, Previous Month, Application Group + Create New Application & View Inprogress, Tutorials
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role) VALUES
(1, 'Dealer'), (2, 'Dealer'), (4, 'Dealer'), (6, 'Dealer'),
(20, 'Dealer'), (21, 'Dealer');

-- Consultant Role gets same as Dealer
INSERT INTO [dbo].[MenuRoles] (MenuItemID, Role) VALUES
(1, 'Consultant'), (2, 'Consultant'), (4, 'Consultant'), (6, 'Consultant'),
(20, 'Consultant'), (21, 'Consultant');


-- Seed ReportRoles Mappings (Associate existing dynamic reports to Admin and Rep)
INSERT INTO [dbo].[ReportRoles] (ReportID, Role)
SELECT ReportID, 'Admin' FROM [dbo].[Reports] WHERE isHeroHub = 1;

INSERT INTO [dbo].[ReportRoles] (ReportID, Role)
SELECT ReportID, 'Rep' FROM [dbo].[Reports] WHERE isHeroHub = 1;

PRINT 'RBAC Data Seeding Completed Successfully!';

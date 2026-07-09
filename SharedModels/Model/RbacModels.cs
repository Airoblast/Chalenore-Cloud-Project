using System.Collections.Generic;

namespace SharedModels.Model
{
    public class MenuItemDto
    {
        public long MenuItemID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Route { get; set; }
        public string? Icon { get; set; }
        public long? ParentID { get; set; }
        public int DisplayOrder { get; set; }
        public List<MenuItemDto> Children { get; set; } = new();
    }

    public class RbacPermissionsDto
    {
        public string Role { get; set; } = string.Empty;
        public List<long> AssignedMenuItemIDs { get; set; } = new();
        public List<long> AssignedReportIDs { get; set; } = new();
    }

    public class RbacSavePermissionsDto
    {
        public string Role { get; set; } = string.Empty;
        public List<long> MenuItemIDs { get; set; } = new();
        public List<long> ReportIDs { get; set; } = new();
    }

    public class ReportAdminListDto
    {
        public long ReportID { get; set; }
        public string ReportName { get; set; } = string.Empty;
        public bool IsExcel { get; set; }
    }
}

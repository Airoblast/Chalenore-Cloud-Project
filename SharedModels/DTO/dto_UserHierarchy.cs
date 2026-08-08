using System;

namespace SharedModels.DTO
{
    public class UserHierarchyDto
    {
        public int HierarchyID { get; set; }
        public string ParentID { get; set; } = string.Empty;
        public string ChildID { get; set; } = string.Empty;
        public string? RelationType { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsActive { get; set; }
    }

    public class HierarchyNodeDto
    {
        public string UserID { get; set; } = string.Empty;
        public string PName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CellNo { get; set; } = string.Empty;
        public string RelationType { get; set; } = string.Empty;
        public string CodeID { get; set; } = string.Empty;
    }

    public class UserHierarchyRequestDto
    {
        public string ParentID { get; set; } = string.Empty;
        public string ChildID { get; set; } = string.Empty;
        public string? RelationType { get; set; }
    }
}

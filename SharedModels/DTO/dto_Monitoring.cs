using System;

namespace SharedModels.DTO
{
    public class RepMonitoringAccountDto
    {
        public string UserID { get; set; } = string.Empty;
        public string PName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CellNo { get; set; } = string.Empty;
        public string? Contact { get; set; }
        public string? ContactNo { get; set; }
        public string? DealerCode { get; set; }
        public string? ParentName { get; set; }
        public string? RepName { get; set; }
        public string? DealerName { get; set; }
        public bool HasActiveComment { get; set; }
    }

    public class RepCommentDto
    {
        public int Id { get; set; }
        public string RepUserId { get; set; } = string.Empty;
        public string RepName { get; set; } = string.Empty;
        public string AccountUserId { get; set; } = string.Empty;
        public string CommentText { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public string? MonthEndValue { get; set; }
    }
}

using System;

namespace SharedModels.DTO
{
    public class dto_ApplicationReason
    {
        public int ReasonID { get; set; }
        public string ReasonType { get; set; } = string.Empty; // 'C' for Cancel, 'D' for Decline
        public string? Category { get; set; }
        public string ReasonText { get; set; } = string.Empty;
        public bool RequiresComments { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
